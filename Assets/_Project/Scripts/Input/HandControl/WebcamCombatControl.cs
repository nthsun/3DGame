using ShadowArena.Presentation;
using System;
using System.Linq;
using System.Threading.Tasks;
using ShadowArena.Combat;
using ShadowArena.PSGameplay;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ShadowArena.Input
{
    internal enum HandControlMode { KeyboardMouse, HandControl, Debug }

    [DefaultExecutionOrder(-80)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(KaelInput))]
    public sealed class WebcamCombatControl : MonoBehaviour
    {
        [SerializeField, Range(.25f, .95f)] private float confidenceThreshold = .52f;
        [SerializeField, Min(.1f)] private float lostTimeout = .30f;
        [SerializeField, Min(.1f)] private float gestureCooldown = .38f;

        private static bool resumeWebcam;
        private static string preferredDevice;
        private static HandSensitivity sensitivity;
        private static HandGestureRecognizer.Calibration savedCalibration;
        private static HandGestureRecognizer.Calibration savedMovementCalibration;
        private readonly HandGestureRecognizer gestures = new();
        private readonly HandGestureRecognizer movement = new();
        [SerializeField, Range(.05f, .65f)] private float movementDeadZone = .23f;
        [SerializeField, Range(.5f, 1f)] private float sprintThreshold = .82f;
        private int detectedHands;
        private float previousInference;
        private float inferenceInterval;
        private float inferenceLatency;
        private string noHandsReason = "Waiting for a camera sample";
        private KaelInput input;
        private CombatTargeting targeting;
        private PsArsenal ps;
        private System.IO.FileStream cameraLease;
        private float nextDevicePoll;
        private float nextInference;
        private float lastFrame;
        private float startedAt;
        private bool waitingForPermission;
        private bool restoreCursor;
        private bool trackingWasActive;
        private bool requested;
        private bool cameraError;
        private Task<HandPose[]> inference;
        private Color32[] pixels;
        private float sampleTime;
        private bool seenHand;
        private float lastGestureUntil;
        private string previousGesture = "—";

        internal HandGesture Pulse { get; private set; }
        internal int SourceVersion { get; private set; }
        internal bool UseWebcam => requested && Connected;
        internal HandControlMode Mode { get; private set; }
        internal bool OwnsGameplayInput => Mode == HandControlMode.HandControl;
        private bool cinematicHandNeutral;
        private int cinematicNeutralFrames;
        internal bool HandInputAllowed => OwnsGameplayInput && UseWebcam && Application.isFocused && !SettingsOpen &&
            !LegendaryArtifactCinematic.Locks(gameObject.scene);

        internal void PrepareArtifactPresentation()
        {
            if (!OwnsGameplayInput) return;
            cinematicHandNeutral = true;
            cinematicNeutralFrames = 0;
            ResetTracking();
            Pulse = HandGesture.None;
            SourceVersion++;
        }
        internal bool GestureInputActive => HandInputAllowed && !cinematicHandNeutral && gestures.HasTracking && gestures.Profile != null;
        internal Vector2 HandMove => HandInputAllowed ? movement.Movement(sensitivity, movementDeadZone) : Vector2.zero;
        internal string DiagnosticCameraState => Connected ? "Connected" : requested ? "Connecting" : "Disconnected";
        internal int DiagnosticDetectedHands => detectedHands;
        internal string DiagnosticLeftGate => movement.MovementDiagnosticReason(sensitivity, movementDeadZone);
        internal string MovementDiagnosticReason => !UseWebcam ? CameraStatus :
            !OwnsGameplayInput ? "mode does not route hand input" :
            !Application.isFocused ? "Game View lacks focus" :
            SettingsOpen ? "Controls open" : DiagnosticLeftGate;
        internal bool HandSprint => HandMove.sqrMagnitude >= sprintThreshold * sprintThreshold;
        internal bool TargetPressed { get; private set; }
        internal bool Pointing => HandInputAllowed && movement.HasTracking && movement.Pointing;
        internal Vector2 HandPointer => movement.Pointer;
        internal HandGestureRecognizer LeftHand => movement;
        internal HandGestureRecognizer RightHand => gestures;
        internal float TrackingFps => inferenceInterval > 0f ? 1f / inferenceInterval : 0f;
        internal float TrackingLatencyMs => inferenceLatency * 1000f;
        internal string TrackingHint => noHandsReason;
        internal bool Guard => GestureInputActive && gestures.Block;
        internal bool SettingsOpen { get; private set; }
        internal bool Connected { get; private set; }
        internal WebCamTexture Preview { get; private set; }
        internal string CameraStatus { get; private set; } = "Camera Off";
        internal string TrackingStatus => !UseWebcam ? "Hand tracking off" :
            movement.HasTracking || gestures.HasTracking ? $"Hand Detected · {detectedHands} observed" :
            seenHand ? "Tracking Lost" : "Waiting for hand";
        internal string CalibrationStatus => $"Left · {movement.CalibrationStatus}\nRight · {gestures.CalibrationStatus}";
        internal string CommandStatus
        {
            get
            {
                if (!OwnsGameplayInput) return "Input · Keyboard & Mouse";
                if (!HandInputAllowed) return "Input · Paused";
                if (Guard) return "Input · Block";
                if (TargetPressed || Pointing) return "Input · Target";
                if (Pulse != HandGesture.None) return $"Input · {LabelFor(Pulse)}";
                Vector2 move = HandMove;
                if (move.sqrMagnitude < .001f) return "Input · Stop";
                return $"Input · {(HandSprint ? "Run" : "Walk")} {move.x:+0.0;-0.0;0.0}, {move.y:+0.0;-0.0;0.0}";
            }
        }
        internal string GestureStatus => Time.unscaledTime < lastGestureUntil ? previousGesture : gestures.Block ? "Fist · Block" : "—";
        internal string LockStatus => targeting != null ? targeting.Status : "off";
        internal HandSensitivity Sensitivity => sensitivity;
        internal string Device => preferredDevice ?? "";
        internal bool Requested => requested;
        internal bool PointerLocked => input.CursorCaptured;
        internal string ActiveDevice => Preview != null ? Preview.deviceName : "";
        internal string ButtonStatus
        {
            get
            {
                if (cameraError) return "CAMERA ERROR";
                if (!requested) return "WEBCAM OFF";
                if (!Connected) return "CAMERA INITIALIZING";
                if (gestures.HasTracking || movement.HasTracking) return "HAND DETECTED";
                return seenHand ? "TRACKING LOST" : "WEBCAM ON";
            }
        }
        internal static bool Supported => HandVision.Supported;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            resumeWebcam = false;
            preferredDevice = null;
            sensitivity = HandSensitivity.Medium;
            savedCalibration = savedMovementCalibration = null;
            SceneManager.activeSceneChanged -= OnSceneChanged;
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        private static void OnSceneChanged(Scene previous, Scene next)
        {
            if (next.path == FoundationScenes.FallenVillage || next.path == FoundationScenes.WhisperingForest) return;
            resumeWebcam = false;
            savedCalibration = savedMovementCalibration = null;
        }

        private void Awake()
        {
            input = GetComponent<KaelInput>();
            targeting = GetComponent<CombatTargeting>();
            ps = GetComponent<PsArsenal>();
        }

        private void Start()
        {
            gestures.Profile = savedCalibration;
            movement.Profile = savedMovementCalibration;
            if (resumeWebcam) EnableCamera();
        }

        private void Update()
        {
            bool wasGestureInputActive = GestureInputActive;
            Pulse = HandGesture.None;
            TargetPressed = false;
            if (Application.isFocused && !LegendaryArtifactCinematic.Locks(gameObject.scene))
            {
                var keyboard = Keyboard.current;
                if (keyboard?.f8Key.wasPressedThisFrame == true) SetSettings(!SettingsOpen);
                if (keyboard?.cKey.wasPressedThisFrame == true || keyboard?.f9Key.wasPressedThisFrame == true)
                    ToggleCamera();
                if (input.CursorCaptured && Mouse.current?.middleButton.wasPressedThisFrame == true)
                    input.SetCursorCaptured(false);
            }
            if (SettingsOpen && input.CursorCaptured) input.SetCursorCaptured(false);

            if (!requested) return;
            try
            {
                UpdateCamera(Time.unscaledTime);
                if (wasGestureInputActive != GestureInputActive) SourceVersion++;
            }
            catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException
                or UnityException or PlatformNotSupportedException)
            {
                FailCamera("Hand tracking unavailable.");
                Debug.LogWarning($"Webcam control fell back to Keyboard & Mouse. {error.Message}", this);
            }
        }

        internal void SetSettings(bool open)
        {
            if (SettingsOpen == open) return;
            if (open)
            {
                restoreCursor = input.CursorCaptured;
                input.SetCursorCaptured(false);
            }
            else if (restoreCursor && Application.isFocused) input.SetCursorCaptured(true);
            SettingsOpen = open;
            SourceVersion++;
            Pulse = HandGesture.None;
            ResetTracking();
            trackingWasActive = false;
            if (open) lastGestureUntil = 0f;
        }

        internal void SetSensitivity(HandSensitivity value) => sensitivity = value;

        internal void SelectCamera(string name)
        {
            if (name == preferredDevice) return;
            preferredDevice = name;
            savedCalibration = savedMovementCalibration = null;
            gestures.Profile = movement.Profile = null;
            if (!requested) return;
            StopCamera("Initializing · Switching camera", false);
            EnableCamera();
        }

        internal void Calibrate(HandSide hand)
        {
            if (!Connected) return;
            if (hand == HandSide.Left)
            {
                savedMovementCalibration = null;
                movement.BeginCalibration(Time.unscaledTime);
            }
            else
            {
                savedCalibration = null;
                gestures.BeginCalibration(Time.unscaledTime);
            }
            SourceVersion++;
        }

        internal void SetMode(HandControlMode mode)
        {
            if (Mode == mode || (mode != HandControlMode.KeyboardMouse && !Connected)) return;
            Mode = mode;
            ResetTracking();
            SourceVersion++;
        }

        private void ResetTracking()
        {
            Pulse = HandGesture.None;
            TargetPressed = false;
            gestures.ResetTracking();
            movement.ResetTracking();
        }

        internal void ToggleCamera()
        {
            if (ps != null && ps.Selected)
            {
                CameraStatus = "Turn off PS input (F6) and close its Terminal camera before using Unity Webcam.";
                cameraError = true;
                return;
            }
            if (requested) StopCamera("Camera Off", true);
            else EnableCamera();
        }

        internal void SuspendForPs() => StopCamera("Camera Off", true);

        private void EnableCamera()
        {
            if (!Supported)
            {
                FailCamera("Hand tracking requires macOS 12 or later.");
                return;
            }
            if (ps != null && !HandCameraLease.TryAcquire(out cameraLease))
            {
                FailCamera("Camera reserved by PS Hand Tracking, or camera lock unavailable. Close the Terminal tracker and retry.");
                return;
            }
            cameraError = false;
            requested = true;
            resumeWebcam = true;
            waitingForPermission = false;
            nextDevicePoll = 0f;
            startedAt = Time.unscaledTime;
            CameraStatus = "Initializing";
        }

        private void UpdateCamera(float now)
        {
            if (Preview == null)
            {
                int status = HandVision.Permission();
                if (status == 0)
                {
                    if (!waitingForPermission)
                    {
                        waitingForPermission = true;
                        HandVision.Request();
                    }
                    CameraStatus = "Allow camera access in the macOS prompt. Check System Settings → Privacy & Security → Camera.";
                    return;
                }
                if (status != 3)
                {
                    ReportPermissionDenied();
                    return;
                }
                var devices = WebCamTexture.devices;
                if (devices.Length == 0)
                {
                    FailCamera("No camera detected. Connect a webcam and try again.");
                    return;
                }
                string name = devices.Any(device => device.name == preferredDevice) ? preferredDevice : devices[0].name;
                if (string.IsNullOrEmpty(name) || !devices.Any(device => device.name == name))
                {
                    FailCamera("Camera disconnected. Reconnect it and try again.");
                    return;
                }
                Preview = new WebCamTexture(name, 640, 480, 24);
                Preview.Play();
                startedAt = now;
                lastFrame = now;
                preferredDevice = name;
            }

            if (now >= nextDevicePoll)
            {
                nextDevicePoll = now + 1f;
                if (HandVision.Permission() != 3)
                {
                    ReportPermissionDenied();
                    return;
                }
                if (!WebCamTexture.devices.Any(device => device.name == preferredDevice))
                {
                    FailCamera("Camera disconnected. Reconnect it and try again.");
                    return;
                }
            }

            bool frame = Preview.isPlaying && Preview.didUpdateThisFrame && Preview.width > 16 && Preview.height > 16;
            if (frame)
            {
                lastFrame = now;
                if (!Connected)
                {
                    Connected = true;
                    SourceVersion++;
                }
                CameraStatus = "Camera Ready";
            }
            else if (now - Mathf.Max(startedAt, lastFrame) > (Connected ? 2.0f : 5.0f))
            {
                FailCamera("No frames received. Check the connection or close other apps using the camera.");
                return;
            }

            movement.Expire(now, lostTimeout);
            if (gestures.Expire(now, lostTimeout) && trackingWasActive)
            {
                trackingWasActive = false;
                lastGestureUntil = 0f;
            }
            if (!movement.HasTracking && !gestures.HasTracking && seenHand) noHandsReason = "Hand left frame or landmarks lost confidence";

            if (inference != null && inference.IsCompleted)
            {
                var task = inference;
                inference = null;
                HandPose[] result = task.GetAwaiter().GetResult();
                if (now - sampleTime < lostTimeout)
                {
                    AcceptFrame(result, sampleTime, now);
                }
            }

            if (!frame || now < nextInference || inference != null) return;
            nextInference = now + .045f;
            sampleTime = now;
            var texture = Preview;
            int w = texture.width, h = texture.height, rotation = texture.videoRotationAngle;
            if (pixels == null || pixels.Length != w * h) pixels = new Color32[w * h];
            pixels = texture.GetPixels32(pixels);
            Color32[] framePixels = pixels;
            bool mirrored = texture.videoVerticallyMirrored;
            inference = Task.Run(() => HandVision.Track(framePixels, w, h, rotation, mirrored));
        }

        private void AcceptFrame(HandPose[] result, float capturedAt, float now)
        {
            if (previousInference > 0f)
            {
                float elapsed = now - previousInference;
                inferenceInterval = inferenceInterval > 0f ? Mathf.Lerp(inferenceInterval, elapsed, .2f) : elapsed;
            }
            previousInference = now;
            inferenceLatency = Mathf.Lerp(inferenceLatency, Mathf.Max(0f, now - capturedAt), .25f);
            detectedHands = result.Length;
            bool classifyCombat = HandInputAllowed && !cinematicHandNeutral;
            var rightGesture = gestures.Process(result, capturedAt, confidenceThreshold, sensitivity, gestureCooldown,
                HandSide.Right, classifyCombat);
            movement.Process(result, capturedAt, confidenceThreshold, sensitivity, gestureCooldown, HandSide.Left, false);
            if (cinematicHandNeutral && !LegendaryArtifactCinematic.Locks(gameObject.scene))
            {
                var profile = gestures.Profile;
                Vector2 center = (gestures.Joint(0) + gestures.Joint(9)) * .5f;
                bool neutral = gestures.DiagnosticPose == "open palm" && profile != null &&
                    Vector2.Distance(center, profile.Center) <= Mathf.Max(.045f, profile.Reach * .24f) &&
                    Vector2.Distance(gestures.Joint(0), gestures.Joint(9)) < profile.Palm * 1.13f;
                cinematicNeutralFrames = neutral ? cinematicNeutralFrames + 1 : 0;
                if (cinematicNeutralFrames >= 2)
                {
                    cinematicHandNeutral = false;
                    gestures.ResetTracking();
                }
            }
            trackingWasActive = gestures.HasTracking;
            seenHand |= gestures.HasTracking || movement.HasTracking;
            if (gestures.Profile != null) savedCalibration = gestures.Profile;
            if (movement.Profile != null) savedMovementCalibration = movement.Profile;
            if (HandInputAllowed)
            {
                Pulse = rightGesture;
                TargetPressed = movement.SelectTarget;
            }
            if (Pulse != HandGesture.None)
            {
                previousGesture = LabelFor(Pulse);
                lastGestureUntil = now + .82f;
            }
            noHandsReason = result.Length == 0 ? "No hand in view. Light your palm and keep the wrist in frame." :
                "Hand visible. Keep wrist and fingertips in frame for reliable landmarks.";
        }

        private void ReportPermissionDenied() => FailCamera(
            "Camera access denied or restricted. Allow Unity in macOS System Settings → Privacy & Security → Camera, then try again.");

        private void FailCamera(string message)
        {
            StopCamera($"Camera Error · {message}", true);
            cameraError = true;
        }

        private void StopCamera(string status, bool clearPreference)
        {
            cameraError = false;
            cinematicHandNeutral = false;
            Mode = HandControlMode.KeyboardMouse;
            previousInference = inferenceInterval = inferenceLatency = 0f;
            detectedHands = 0;
            noHandsReason = "Waiting for a camera sample";
            requested = Connected = trackingWasActive = seenHand = false;
            if (clearPreference) resumeWebcam = false;
            CameraStatus = status;
            if (Preview != null)
            {
                Preview.Stop();
                Destroy(Preview);
                Preview = null;
            }
            cameraLease?.Dispose();
            cameraLease = null;
            if (inference != null)
            {
                // Observe failures even when changing devices or unloading the owner of the frame.
                _ = inference.ContinueWith(task => { _ = task.Exception; },
                    TaskContinuationOptions.OnlyOnFaulted);
                inference = null;
            }
            pixels = null;
            lastGestureUntil = 0f;
            gestures.CancelCalibration();
            movement.CancelCalibration();
            ResetTracking();
            SourceVersion++;
        }

        private static string LabelFor(HandGesture gesture) => gesture switch
        {
            HandGesture.SwipeRight => "Swipe right · Light",
            HandGesture.SwipeLeft => "Swipe left · Light",
            HandGesture.FastSwing => "Fast swing · Heavy",
            HandGesture.Push => "Palm push · Shadow Slash",
            HandGesture.Raised => "Raised palm · Shadow Burst",
            _ => "—"
        };

        private void OnDisable() => StopCamera("Camera Off", false);
    }
}
