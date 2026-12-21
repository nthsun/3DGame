using System.Collections.Generic;
using System.Linq;
using ShadowArena.Combat;
using ShadowArena.Diagnostics;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;

namespace ShadowArena.Input
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class WebcamControlPanel : MonoBehaviour
    {
        [SerializeField] private WebcamCombatControl control;
        [SerializeField] private PlayerCombatController combat;
        private VisualElement settings;
        private VisualElement monitor;
        private Image preview;
        private VisualElement previewFrame;
        private HandLandmarkOverlay skeleton;
        private Label landmarkStats;
        private Button landmarks;
        private Button keyboardMode;
        private Button handMode;
        private Button debugMode;
        private bool showLandmarks;
        private Label overview;
        private Label cameraDetail;
        private Label shortcutHint;
        private Label detail;
        private Button webcam;
        private Button quickWebcam;
        private Button calibrateLeft;
        private Button calibrateRight;
        private Button previewToggle;
        private DropdownField devices;
        private bool previewHidden;
        private float nextRefresh;
        private Label diagnosticsReadout;
        private Button diagnosticsToggle;
        private Damageable diagnosticsOwner;

        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            monitor = Box();
            monitor.style.left = 22;
            monitor.style.top = 22;
            monitor.style.width = 298;
            monitor.pickingMode = PickingMode.Ignore;
            quickWebcam = ActionButton(control.ToggleCamera, "WEBCAM OFF");
            quickWebcam.name = "webcam-hud-toggle";
            quickWebcam.style.minHeight = 38;
            quickWebcam.style.fontSize = 16;
            quickWebcam.style.unityFontStyleAndWeight = FontStyle.Bold;
            monitor.Add(quickWebcam);
            shortcutHint = HudLabel("webcam-shortcut");
            monitor.Add(shortcutHint);

            var actions = new VisualElement { pickingMode = PickingMode.Ignore };
            actions.style.flexDirection = FlexDirection.Row;
            var openSettings = ActionButton(() => control.SetSettings(!control.SettingsOpen), "Controls");
            openSettings.name = "webcam-hud-controls";
            openSettings.style.flexGrow = 1;
            actions.Add(openSettings);
            previewToggle = ActionButton(() => previewHidden = !previewHidden, "Hide preview");
            previewToggle.name = "webcam-preview-toggle";
            previewToggle.style.flexGrow = 1;
            actions.Add(previewToggle);
            monitor.Add(actions);

            overview = HudLabel("webcam-control-status");
            monitor.Add(overview);
            cameraDetail = HudLabel("webcam-camera-detail");
            monitor.Add(cameraDetail);
            previewFrame = new VisualElement { pickingMode = PickingMode.Ignore };
            previewFrame.style.height = 146;
            previewFrame.style.overflow = Overflow.Hidden;
            preview = new Image { name = "webcam-preview", pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill };
            preview.style.position = Position.Absolute;
            previewFrame.Add(preview);
            skeleton = new HandLandmarkOverlay(control);
            previewFrame.Add(skeleton);
            monitor.Add(previewFrame);
            landmarks = ActionButton(() => showLandmarks = !showLandmarks, "Show landmarks");
            landmarks.name = "webcam-landmarks-toggle";
            monitor.Add(landmarks);
            landmarkStats = HudLabel("webcam-landmark-stats");
            monitor.Add(landmarkStats);
            root.Add(monitor);

            settings = Box();
            settings.name = "combat-control-settings";
            settings.style.width = 398;
            settings.style.maxWidth = Length.Percent(91);
            settings.style.alignSelf = Align.Center;
            settings.style.top = Length.Percent(8);
            settings.style.maxHeight = Length.Percent(84);
            settings.style.display = DisplayStyle.None;
            var title = new Label("Combat controls");
            title.style.fontSize = 23;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            settings.Add(title);
            var options = new ScrollView(ScrollViewMode.Vertical);
            options.style.flexShrink = 1;
            settings.Add(options);
            keyboardMode = ActionButton(() => control.SetMode(HandControlMode.KeyboardMouse), "Keyboard & Mouse");
            keyboardMode.name = "webcam-mode-keyboard";
            options.Add(keyboardMode);
            handMode = ActionButton(() => control.SetMode(HandControlMode.HandControl), "Webcam Hand Control");
            handMode.name = "webcam-mode-hand";
            options.Add(handMode);
            debugMode = ActionButton(() =>
            {
                previewHidden = false;
                control.SetMode(HandControlMode.Debug);
            }, "Webcam Debug");
            debugMode.name = "webcam-mode-debug";
            options.Add(debugMode);
            webcam = ActionButton(control.ToggleCamera, "Enable Webcam Hand Control");
            webcam.name = "webcam-camera-toggle";
            options.Add(webcam);
            devices = new DropdownField("Camera", new List<string>{ "No camera detected" }, 0);
            devices.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue != "No camera detected") control.SelectCamera(evt.newValue);
            });
            StyleField(devices);
            options.Add(devices);
            var sensitivity = new EnumField("Sensitivity", control.Sensitivity);
            sensitivity.RegisterValueChangedCallback(evt => control.SetSensitivity((HandSensitivity)evt.newValue));
            StyleField(sensitivity);
            options.Add(sensitivity);
            calibrateLeft = ActionButton(() => control.Calibrate(HandSide.Left), "Calibrate left · movement");
            calibrateRight = ActionButton(() => control.Calibrate(HandSide.Right), "Calibrate right · combat");
            options.Add(calibrateLeft);
            options.Add(calibrateRight);
            detail = new Label();
            detail.style.whiteSpace = WhiteSpace.Normal;
            options.Add(detail);
            var guide = new Label("Calibrate each open palm at center, then move left, right, up and down.\n" +
                "Left open palm walks or runs · extend only the left index to target.\n" +
                "Right swipe attacks · fast swipe uses Heavy · fist blocks.\n" +
                "Right palm push uses Slash · hold palm high for Burst. Debug keeps keyboard gameplay.");
            guide.style.whiteSpace = WhiteSpace.Normal;
            guide.style.marginTop = 9;
            options.Add(guide);
            if (RuntimeDiagnostics.Supports(control))
            {
                diagnosticsOwner = combat.GetComponent<Damageable>();
                diagnosticsToggle = ActionButton(ToggleDiagnostics, "Enable runtime diagnostics [F7]");
                diagnosticsToggle.name = "runtime-debug-toggle";
                options.Add(diagnosticsToggle);

                var diagnosticCard = Box();
                diagnosticCard.style.right = 16;
                diagnosticCard.style.bottom = 16;
                diagnosticCard.style.maxWidth = Length.Percent(75);
                diagnosticCard.pickingMode = PickingMode.Ignore;
                diagnosticsReadout = HudLabel("runtime-debug-readout");
                diagnosticsReadout.style.display = DisplayStyle.None;
                diagnosticCard.style.paddingBottom = diagnosticCard.style.paddingTop = 0;
                diagnosticCard.Add(diagnosticsReadout);
                root.Add(diagnosticCard);
            }
            settings.Add(ActionButton(() => control.SetSettings(false), "Back to game"));
            root.Add(settings);
        }

        private void ToggleDiagnostics()
        {
            bool show = !RuntimeDiagnostics.IsEnabled(diagnosticsOwner);
            RuntimeDiagnostics.SetEnabled(diagnosticsOwner, show);
            diagnosticsReadout.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            diagnosticsToggle.text = show ? "Disable runtime diagnostics [F7]" : "Enable runtime diagnostics [F7]";
        }

        private void OnDisable()
        {
            if (RuntimeDiagnostics.IsEnabled(diagnosticsOwner)) RuntimeDiagnostics.SetEnabled(diagnosticsOwner, false);
            if (diagnosticsReadout != null) diagnosticsReadout.style.display = DisplayStyle.None;
            if (diagnosticsToggle != null) diagnosticsToggle.text = "Enable runtime diagnostics [F7]";
        }

        private void Update()
        {
            if (diagnosticsReadout != null && Application.isFocused && Keyboard.current?.f7Key.wasPressedThisFrame == true)
                ToggleDiagnostics();

            string mode = control.Mode switch
            {
                HandControlMode.HandControl => "Webcam Hand Control",
                HandControlMode.Debug => "Webcam Debug",
                _ => "Keyboard & Mouse"
            };
            shortcutHint.text = control.PointerLocked ? "C toggles · middle click or T unlocks pointer" : "Click to toggle · C · T restores orbit";
            overview.text = $"{mode}\n{combat.State} · {control.LockStatus}";
            string state = control.ButtonStatus;
            quickWebcam.text = state;
            quickWebcam.style.backgroundColor = state switch
            {
                "CAMERA ERROR" => new Color(.37f, .12f, .13f),
                "CAMERA INITIALIZING" or "TRACKING LOST" => new Color(.31f, .23f, .12f),
                "WEBCAM ON" or "HAND DETECTED" => new Color(.10f, .31f, .25f),
                _ => new Color(.12f, .21f, .24f)
            };
            cameraDetail.style.display = state == "WEBCAM OFF" ? DisplayStyle.None : DisplayStyle.Flex;
            cameraDetail.text = control.CameraStatus;
            if (!string.IsNullOrEmpty(control.ActiveDevice))
                cameraDetail.text += $"\n{control.ActiveDevice}";
            if (control.Connected)
                cameraDetail.text += $"\n{control.TrackingStatus}\n{control.GestureStatus} · {control.CalibrationStatus}";

            var texture = control.Preview;
            bool hasVideo = control.Connected && texture != null;
            previewToggle.style.display = hasVideo ? DisplayStyle.Flex : DisplayStyle.None;
            previewToggle.text = previewHidden ? "Show preview" : "Hide preview";
            bool visible = hasVideo && !previewHidden;
            bool debugVisible = hasVideo && (showLandmarks || control.Mode == HandControlMode.Debug);
            previewFrame.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            preview.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            preview.image = visible ? texture : null;
            landmarks.style.display = hasVideo && control.Mode != HandControlMode.Debug ? DisplayStyle.Flex : DisplayStyle.None;
            landmarks.text = showLandmarks ? "Hide landmarks" : "Show landmarks";
            skeleton.style.display = debugVisible && visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible) LayoutPreview(texture);
            if (debugVisible && visible) skeleton.MarkDirtyRepaint();

            landmarkStats.style.display = debugVisible ? DisplayStyle.Flex : DisplayStyle.None;
            if (debugVisible)
            {
                landmarkStats.text = $"{HandStats("Left", control.LeftHand)}\n{HandStats("Right", control.RightHand)}\n" +
                    $"{control.TrackingFps:F1} tracking FPS · {control.TrackingLatencyMs:F0} ms\n" +
                    $"{control.GestureStatus} · {control.CommandStatus}";
                if (!control.LeftHand.HasTracking && !control.RightHand.HasTracking)
                    landmarkStats.text += $"\n{control.TrackingHint}";
            }

            settings.style.display = control.SettingsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            if (!control.SettingsOpen) return;
            webcam.text = control.Requested ? "Turn webcam off · Keyboard & Mouse" : "Enable Webcam Hand Control";
            keyboardMode.SetEnabled(control.Mode != HandControlMode.KeyboardMouse);
            handMode.SetEnabled(control.Connected && control.Mode != HandControlMode.HandControl);
            debugMode.SetEnabled(control.Connected && control.Mode != HandControlMode.Debug);
            calibrateLeft.SetEnabled(control.Connected);
            calibrateRight.SetEnabled(control.Connected);
            detail.text = $"{control.CameraStatus}\n{control.TrackingStatus}\n{control.CalibrationStatus}";
            if (!WebcamCombatControl.Supported) detail.text += "\nHand tracking backend available on macOS.";
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .9f;
            var choices = WebcamCombatControl.Supported ? WebCamTexture.devices.Select(x=>x.name).ToList() : new List<string>();
            devices.SetEnabled(choices.Count > 0);
            if (choices.Count == 0) choices.Add("No camera detected");
            devices.choices = choices;
            devices.SetValueWithoutNotify(choices.Contains(control.Device) ? control.Device : choices[0]);
        }

        private void LateUpdate()
        {
            if (diagnosticsReadout == null || !RuntimeDiagnostics.IsEnabled(diagnosticsOwner)) return;
            diagnosticsReadout.text = $"Runtime diagnostics [F7]\n{RuntimeDiagnostics.ReadMovement(control)}\n" +
                $"{RuntimeDiagnostics.LatestAttack} · details in Console";
        }

        private void LayoutPreview(WebCamTexture texture)
        {
            Rect area = previewFrame.contentRect;
            if (area.width <= 0f || area.height <= 0f) return;
            int rotation = texture.videoRotationAngle;
            bool swapsAxes = rotation % 180 != 0;
            float uprightWidth = swapsAxes ? texture.height : texture.width;
            float uprightHeight = swapsAxes ? texture.width : texture.height;
            float scale = Mathf.Min(area.width / uprightWidth, area.height / uprightHeight);
            Vector2 image = new Vector2(texture.width, texture.height) * scale;
            preview.style.width = image.x;
            preview.style.height = image.y;
            preview.style.left = area.center.x - image.x * .5f;
            preview.style.top = area.center.y - image.y * .5f;
            preview.style.rotate = new Rotate(new Angle(rotation));
            preview.style.scale = new Scale(new Vector3(1, texture.videoVerticallyMirrored ? -1 : 1, 1));
            Vector2 upright = new Vector2(uprightWidth, uprightHeight) * scale;
            skeleton.VideoRect = new Rect(area.center - upright * .5f, upright);
        }

        private static string HandStats(string name, HandGestureRecognizer hand) => hand.HasTracking ?
            $"{name} Hand · {hand.ReliableJoints(.35f)}/21 · {hand.Confidence:P0}" : $"{name} Hand · 0/21";

        private static Label HudLabel(string name)
        {
            var label = new Label { name = name, pickingMode = PickingMode.Ignore };
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        private static Button ActionButton(System.Action action, string text)
        {
            var button = new Button(action) { text = text };
            button.style.backgroundColor = new Color(.12f,.21f,.24f);
            button.style.color = new Color(.91f,.95f,.91f);
            button.style.minHeight = 29;
            return button;
        }

        private static void StyleField(VisualElement field)
        {
            var value = field.Q(className: "unity-base-field__input");
            if (value == null) return;
            value.style.backgroundColor = new Color(.12f,.21f,.24f);
            value.style.color = new Color(.91f,.95f,.91f);
        }

        private static VisualElement Box()
        {
            var root = new VisualElement();
            root.style.position = Position.Absolute;
            root.style.backgroundColor = new Color(.035f,.060f,.081f,.94f);
            root.style.color = new Color(.91f,.95f,.91f);
            root.style.paddingBottom = root.style.paddingTop = 9;
            root.style.paddingLeft = root.style.paddingRight = 11;
            return root;
        }
    }
}
