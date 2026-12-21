using System;
using System.Linq;
using System.Threading.Tasks;
using ShadowArena.CameraSystem;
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
        [SerializeField] private KaelOrbitCamera orbit;
        [SerializeField, Range(.25f, .95f)] private float confidenceThreshold = .52f;
        [SerializeField, Min(.1f)] private float lostTimeout = .30f;
        [SerializeField, Min(.1f)] private float gestureCooldown = .38f;
        [SerializeField, Min(.5f)] private float lockRange = 11f;

        private static bool resumeWebcam;
        private static string preferredDevice;
        private static HandSensitivity sensitivity;
        private static HandGestureRecognizer.Calibration savedCalibration;
        private readonly HandGestureRecognizer gestures = new();
        private readonly RaycastHit[] lockHits = new RaycastHit[12];
        private KaelInput input;
        private Camera view;
        private float nextDevicePoll;
        private float nextInference;
        private float lastFrame;
        private float startedAt;
        private bool waitingForPermission;
        private bool restoreCursor;
        private bool trackingWasActive;
        private bool requested;
        private Task<HandPose[]> inference;
        private Color32[] pixels;
        private float sampleTime;
        private Damageable lockedTarget;
        private float lastGestureUntil;
        private string previousGesture = "—";

        internal HandGesture Pulse { get; private set; }
        internal int SourceVersion { get; private set; }
        internal bool UseWebcam => requested && Connected;
        internal bool Guard => UseWebcam && gestures.Block;
        internal bool SettingsOpen { get; private set; }
        internal bool Connected { get; private set; }
        internal WebCamTexture Preview { get; private set; }
        internal string CameraStatus { get; private set; } = "Camera off";
        internal string TrackingStatus => !UseWebcam ? "Hand tracking off" : gestures.HasTracking ?
            $"{gestures.Hand} hand · {gestures.Confidence:P0}" : "Hand not detected";
        internal string CalibrationStatus => gestures.CalibrationStatus;
        internal string GestureStatus => Time.unscaledTime < lastGestureUntil ? previousGesture : gestures.Block ? "Fist · Block" : "—";
        internal string LockStatus => lockedTarget != null ? lockedTarget.name.Replace('_', ' ') : "off";
        internal HandSensitivity Sensitivity => sensitivity;
        internal string Device => preferredDevice ?? "";
        internal bool Requested => requested;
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
            view = orbit.GetComponent<Camera>();
        }

        private void Start()
        {
            gestures.Profile = savedCalibration;
            if (resumeWebcam) EnableCamera();
        }

        private void Update()
        {
            Pulse = HandGesture.None;
            if (Keyboard.current?.f8Key.wasPressedThisFrame == true) SetSettings(!SettingsOpen);
            if (SettingsOpen && input.CursorCaptured) input.SetCursorCaptured(false);
            if (!SettingsOpen && input.CursorCaptured && Keyboard.current?.tabKey.wasPressedThisFrame == true)
                lockedTarget = IsTargetValid() ? null : SelectTarget();
            if (lockedTarget != null && !IsTargetValid()) lockedTarget = null;

            if (!requested) return;
            try
            {
                UpdateCamera(Time.unscaledTime);
            }
            catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException
                or UnityException or PlatformNotSupportedException)
            {
                StopCamera("Hand tracking unavailable · Keyboard & Mouse", true);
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
            StopCamera("Camera switching", false);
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
            if (requested) StopCamera("Camera off", true);
            else EnableCamera();
        }

        private void EnableCamera()
        {
            if (!Supported)
            {
                CameraStatus = "Webcam hand tracking requires macOS 12+";
                return;
            }
            requested = true;
            resumeWebcam = true;
            waitingForPermission = false;
            nextDevicePoll = 0f;
            startedAt = Time.unscaledTime;
            CameraStatus = "Starting camera…";
        }

        private void UpdateCamera(float now)
        {
            if (Preview == null)
            {
                var devices = WebCamTexture.devices;
                if (devices.Length == 0)
                {
                    StopCamera("Camera disconnected · Keyboard & Mouse", true);
                    return;
                }
                int status = HandVision.Permission();
                if (status == 0)
                {
                    if (!waitingForPermission)
                    {
                        waitingForPermission = true;
                        HandVision.Request();
                    }
                    CameraStatus = "Camera permission required";
                    return;
                }
                if (status != 3)
                {
                    StopCamera("Camera denied · check macOS Privacy & Security", true);
                    return;
                }
                string name = string.IsNullOrEmpty(preferredDevice) ? devices.FirstOrDefault().name : preferredDevice;
                if (string.IsNullOrEmpty(name) || !devices.Any(device => device.name == name))
                {
                    StopCamera("Camera disconnected · Keyboard & Mouse", true);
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
                if (!WebCamTexture.devices.Any(device => device.name == preferredDevice))
                {
                    StopCamera("Camera disconnected · Keyboard & Mouse", true);
                    return;
                }
            }

            bool frame = Preview.didUpdateThisFrame && Preview.width > 16 && Preview.height > 16;
            if (frame)
            {
                lastFrame = now;
                if (!Connected)
                {
                    Connected = true;
                    SourceVersion++;
                }
                CameraStatus = "Camera connected";
            }
            else if (now - Mathf.Max(startedAt,lastFrame) > (Connected ? 2.0f : 5.0f))
            {
                StopCamera("Camera disconnected or busy · Keyboard & Mouse", true);
                return;
            }

            if (gestures.Expire(now, lostTimeout) && trackingWasActive)
            {
                trackingWasActive = false;
                Pulse = HandGesture.None;
                SourceVersion++;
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

        private void StopCamera(string status, bool clearPreference)
        {
            requested = Connected = trackingWasActive = false;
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

        internal void Aim(HandGesture swing)
        {
            Vector3 forward;
            if (IsTargetValid()) forward = lockedTarget.transform.position - transform.position;
            else
            {
                if (swing is not (HandGesture.SwipeRight or HandGesture.SwipeLeft or HandGesture.FastSwing or HandGesture.Push)) return;
                float angle = swing == HandGesture.SwipeRight ? 16f : swing == HandGesture.SwipeLeft ? -16f : 0f;
                forward = Quaternion.AngleAxis(angle, Vector3.up) * orbit.PlanarForward;
            }
            forward.y = 0f;
            if (forward.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(forward);
        }

        private bool IsTargetValid() => lockedTarget != null && lockedTarget.isActiveAndEnabled &&
            lockedTarget.Health != null && lockedTarget.Health.IsAlive &&
            (lockedTarget.transform.position - transform.position).sqrMagnitude <= lockRange * lockRange;

        private Damageable SelectTarget()
        {
            Damageable best = null;
            float bestScore = float.PositiveInfinity;
            foreach (var enemy in FindObjectsByType<Damageable>(FindObjectsInactive.Exclude))
            {
                if (enemy.Faction != CombatFaction.Enemy || enemy.Health == null || !enemy.Health.IsAlive) continue;
                Vector3 aim = enemy.transform.position + Vector3.up;
                float distance = Vector3.Distance(enemy.transform.position, transform.position);
                if (distance > lockRange) continue;
                Vector3 projected = view.WorldToViewportPoint(aim);
                if (projected.z <= 0 || projected.x < .05f || projected.x > .95f || projected.y < .05f || projected.y > .95f)
                    continue;
                if (!ClearLockLine(aim, enemy.transform)) continue;
                float score = distance / lockRange + new Vector2(projected.x - .5f, projected.y - .5f).sqrMagnitude * 2f;
                if (score >= bestScore) continue;
                best = enemy;
                bestScore = score;
            }
            return best;
        }

        private bool ClearLockLine(Vector3 point, Transform target)
        {
            Vector3 start = transform.position + Vector3.up;
            Vector3 delta = point - start;
            int count = Physics.RaycastNonAlloc(start, delta.normalized, lockHits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
            if (count == lockHits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                Transform obstruction = lockHits[i].transform;
                if (!obstruction.IsChildOf(target) && !obstruction.IsChildOf(transform)) return false;
            }
            return true;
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

        private void OnDisable() => StopCamera("Camera off", false);
    }
}
