using System;
using System.Linq;
using System.Threading.Tasks;
using ShadowArena.Combat;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ShadowArena.Input
{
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
        private readonly HandGestureRecognizer gestures = new();
        private KaelInput input;
        private CombatTargeting targeting;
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
        internal bool GestureInputActive => UseWebcam && gestures.HasTracking && gestures.Profile != null;
        internal bool Guard => GestureInputActive && gestures.Block;
        internal bool SettingsOpen { get; private set; }
        internal bool Connected { get; private set; }
        internal WebCamTexture Preview { get; private set; }
        internal string CameraStatus { get; private set; } = "Camera Off";
        internal string TrackingStatus => !UseWebcam ? "Hand tracking off" : gestures.HasTracking ?
            $"Hand Detected · {gestures.Hand} · {gestures.Confidence:P0}" :
            seenHand ? "Tracking Lost" : "Waiting for hand";
        internal string CalibrationStatus => gestures.CalibrationStatus;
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
                if (gestures.HasTracking) return "HAND DETECTED";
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
            savedCalibration = null;
            SceneManager.activeSceneChanged -= OnSceneChanged;
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        private static void OnSceneChanged(Scene previous, Scene next)
        {
            if (next.path == FoundationScenes.FallenVillage || next.path == FoundationScenes.WhisperingForest) return;
            resumeWebcam = false;
            savedCalibration = null;
        }

        private void Awake()
        {
            input = GetComponent<KaelInput>();
            targeting = GetComponent<CombatTargeting>();
        }

        private void Start()
        {
            gestures.Profile = savedCalibration;
            if (resumeWebcam) EnableCamera();
        }

        private void Update()
        {
            bool wasGestureInputActive = GestureInputActive;
            Pulse = HandGesture.None;
            if (Application.isFocused)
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
            gestures.ResetTracking();
            trackingWasActive = false;
            if (open) lastGestureUntil = 0f;
        }

        internal void SetSensitivity(HandSensitivity value) => sensitivity = value;

        internal void SelectCamera(string name)
        {
            if (name == preferredDevice) return;
            preferredDevice = name;
            savedCalibration = null;
            gestures.Profile = null;
            if (!requested) return;
            StopCamera("Initializing · Switching camera", false);
            EnableCamera();
        }

        internal void Calibrate()
        {
            if (!Connected) return;
            savedCalibration = null;
            gestures.BeginCalibration(Time.unscaledTime);
        }

        internal void ToggleCamera()
        {
            if (requested) StopCamera("Camera Off", true);
            else EnableCamera();
        }

        private void EnableCamera()
        {
            if (!Supported)
            {
                FailCamera("Hand tracking requires macOS 12 or later.");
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

            if (gestures.Expire(now, lostTimeout) && trackingWasActive)
            {
                trackingWasActive = false;
                Pulse = HandGesture.None;
                lastGestureUntil = 0f;
            }

            if (inference != null && inference.IsCompleted)
            {
                var task = inference;
                inference = null;
                HandPose[] result = task.GetAwaiter().GetResult();
                if (now - sampleTime < lostTimeout)
                {
                    Pulse = gestures.Process(result, sampleTime, confidenceThreshold, sensitivity, gestureCooldown);
                    trackingWasActive = gestures.HasTracking;
                    seenHand |= trackingWasActive;
                    if (gestures.Profile != null) savedCalibration = gestures.Profile;
                    if (Pulse != HandGesture.None)
                    {
                        previousGesture = LabelFor(Pulse);
                        lastGestureUntil = now + .82f;
                    }
                }
            }

            if (!frame || now < nextInference || inference != null) return;
            nextInference = now + .075f;
            sampleTime = now;
            var texture = Preview;
            int w = texture.width, h = texture.height, rotation = texture.videoRotationAngle;
            if (pixels == null || pixels.Length != w * h) pixels = new Color32[w * h];
            pixels = texture.GetPixels32(pixels);
            Color32[] framePixels = pixels;
            bool mirrored = texture.videoVerticallyMirrored;
            inference = Task.Run(() => HandVision.Track(framePixels, w, h, rotation, mirrored));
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
            requested = Connected = trackingWasActive = seenHand = false;
            if (clearPreference) resumeWebcam = false;
            CameraStatus = status;
            if (Preview != null)
            {
                Preview.Stop();
                Destroy(Preview);
                Preview = null;
            }
            if (inference != null)
            {
                // Observe failures even when changing devices or unloading the owner of the frame.
                _ = inference.ContinueWith(task => { _ = task.Exception; },
                    TaskContinuationOptions.OnlyOnFaulted);
                inference = null;
            }
            pixels = null;
            lastGestureUntil = 0f;
            gestures.ResetTracking();
            Pulse = HandGesture.None;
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
