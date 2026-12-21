using System.Collections.Generic;
using System.Linq;
using ShadowArena.Combat;
using ShadowArena.Diagnostics;
using ShadowArena.Presentation;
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
        private const string NoCameraOption = "Không tìm thấy camera";
        private Label diagnosticsReadout;
        private Button diagnosticsToggle;
        private Damageable diagnosticsOwner;

        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            monitor = Box();
            monitor.style.left = 22;
            monitor.style.top = 22;
            bool lastOath = TryGetComponent<ShadowArena.Presentation.LastOathIntro>(out _);
            monitor.style.width = lastOath ? 250 : 298;
            if (lastOath)
            {
                monitor.AddToClassList("oath-webcam");
                monitor.style.backgroundColor = StyleKeyword.Null;
            }
            monitor.pickingMode = PickingMode.Ignore;
            quickWebcam = ActionButton(control.ToggleCamera, "WEBCAM ĐANG TẮT");
            quickWebcam.name = "webcam-hud-toggle";
            quickWebcam.style.minHeight = lastOath ? 32 : 38;
            quickWebcam.style.fontSize = 16;
            quickWebcam.style.unityFontStyleAndWeight = FontStyle.Bold;
            monitor.Add(quickWebcam);
            shortcutHint = HudLabel("webcam-shortcut");
            monitor.Add(shortcutHint);

            var actions = new VisualElement { pickingMode = PickingMode.Ignore };
            actions.style.flexDirection = FlexDirection.Row;
            var openSettings = ActionButton(() => control.SetSettings(!control.SettingsOpen), "Điều khiển");
            openSettings.name = "webcam-hud-controls";
            openSettings.style.flexGrow = 1;
            actions.Add(openSettings);
            previewToggle = ActionButton(() => previewHidden = !previewHidden, "Ẩn hình xem trước");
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
            landmarks = ActionButton(() => showLandmarks = !showLandmarks, "Hiện các khớp tay");
            landmarks.name = "webcam-landmarks-toggle";
            monitor.Add(landmarks);
            landmarkStats = HudLabel("webcam-landmark-stats");
            monitor.Add(landmarkStats);
            if (lastOath)
                foreach (Button button in monitor.Query<Button>().ToList())
                    button.style.backgroundColor = StyleKeyword.Null;
            root.Add(monitor);

            settings = Box();
            settings.name = "combat-control-settings";
            settings.style.width = 398;
            settings.style.maxWidth = Length.Percent(91);
            settings.style.alignSelf = Align.Center;
            settings.style.top = Length.Percent(8);
            settings.style.maxHeight = Length.Percent(84);
            settings.style.display = DisplayStyle.None;
            var title = new Label("Cài đặt điều khiển");
            title.style.fontSize = 23;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            settings.Add(title);
            var options = new ScrollView(ScrollViewMode.Vertical);
            options.style.flexShrink = 1;
            settings.Add(options);
            keyboardMode = ActionButton(() => control.SetMode(HandControlMode.KeyboardMouse), "Bàn phím và chuột");
            keyboardMode.name = "webcam-mode-keyboard";
            options.Add(keyboardMode);
            handMode = ActionButton(() => control.SetMode(HandControlMode.HandControl), "Điều khiển bằng tay");
            handMode.name = "webcam-mode-hand";
            options.Add(handMode);
            debugMode = ActionButton(() =>
            {
                previewHidden = false;
                control.SetMode(HandControlMode.Debug);
            }, "Kiểm tra Webcam");
            debugMode.name = "webcam-mode-debug";
            options.Add(debugMode);
            webcam = ActionButton(control.ToggleCamera, "Bật điều khiển qua Webcam");
            webcam.name = "webcam-camera-toggle";
            options.Add(webcam);
            devices = new DropdownField("Camera", new List<string>{ NoCameraOption }, 0);
            devices.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue != NoCameraOption) control.SelectCamera(evt.newValue);
            });
            devices.labelElement.style.minWidth = devices.labelElement.style.width = 86;
            devices.labelElement.style.flexBasis = 86;
            StyleField(devices);
            options.Add(devices);
            var levels = new List<string> { "Thấp", "Vừa", "Cao" };
            var sensitivity = new DropdownField("Độ nhạy", levels, (int)control.Sensitivity);
            sensitivity.RegisterValueChangedCallback(evt => control.SetSensitivity((HandSensitivity)levels.IndexOf(evt.newValue)));
            sensitivity.labelElement.style.minWidth = sensitivity.labelElement.style.width = 86;
            sensitivity.labelElement.style.flexBasis = 86;
            StyleField(sensitivity);
            options.Add(sensitivity);
            calibrateLeft = ActionButton(() => control.Calibrate(HandSide.Left), "Hiệu chỉnh tay trái · di chuyển");
            calibrateRight = ActionButton(() => control.Calibrate(HandSide.Right), "Hiệu chỉnh tay phải · chiến đấu");
            options.Add(calibrateLeft);
            options.Add(calibrateRight);
            detail = new Label();
            detail.style.whiteSpace = WhiteSpace.Normal;
            options.Add(detail);
            var guide = new Label("Mở bàn tay ở giữa khung hình rồi đưa sang trái, phải, lên và xuống để hiệu chỉnh.\n" +
                "Mở tay trái để đi hoặc chạy. Chỉ duỗi ngón trỏ trái để chọn mục tiêu.\n" +
                "Vung tay phải để đánh. Vung nhanh để đánh mạnh. Nắm tay để đỡ đòn.\n" +
                "Đẩy tay phải để Chém bóng. Giữ tay cao để Bùng nổ bóng tối. Chế độ kiểm tra vẫn dùng bàn phím và chuột.");
            guide.style.whiteSpace = WhiteSpace.Normal;
            guide.style.marginTop = 9;
            options.Add(guide);
            if (RuntimeDiagnostics.Supports(control))
            {
                diagnosticsOwner = combat.GetComponent<Damageable>();
                diagnosticsToggle = ActionButton(ToggleDiagnostics, "Bật chẩn đoán [F7]");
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
            settings.Add(ActionButton(() => control.SetSettings(false), "Trở lại trò chơi"));
            root.Add(settings);
        }

        private void ToggleDiagnostics()
        {
            bool show = !RuntimeDiagnostics.IsEnabled(diagnosticsOwner);
            RuntimeDiagnostics.SetEnabled(diagnosticsOwner, show);
            diagnosticsReadout.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            diagnosticsToggle.text = show ? "Tắt chẩn đoán [F7]" : "Bật chẩn đoán [F7]";
        }

        private void OnDisable()
        {
            if (RuntimeDiagnostics.IsEnabled(diagnosticsOwner)) RuntimeDiagnostics.SetEnabled(diagnosticsOwner, false);
            if (diagnosticsReadout != null) diagnosticsReadout.style.display = DisplayStyle.None;
            if (diagnosticsToggle != null) diagnosticsToggle.text = "Bật chẩn đoán [F7]";
        }

        private void Update()
        {
            if (diagnosticsReadout != null && Application.isFocused && Keyboard.current?.f7Key.wasPressedThisFrame == true)
                ToggleDiagnostics();

            string mode = control.Mode switch
            {
                HandControlMode.HandControl => "Điều khiển bằng tay",
                HandControlMode.Debug => "Kiểm tra Webcam",
                _ => "Bàn phím và chuột"
            };
            shortcutHint.text = control.PointerLocked ? "C: bật/tắt · chuột giữa hoặc T: mở con trỏ" : "Nhấp hoặc C: bật/tắt · T: xoay camera";
            overview.text = $"{mode}\n{VietnameseHudText.Combat(combat.State)} · {VietnameseHudText.Target(control.LockStatus)}";
            string state = control.ButtonStatus;
            quickWebcam.text = VietnameseHudText.Camera(state);
            quickWebcam.style.backgroundColor = state switch
            {
                "CAMERA ERROR" => new Color(.37f, .12f, .13f),
                "CAMERA INITIALIZING" or "TRACKING LOST" => new Color(.31f, .23f, .12f),
                "WEBCAM ON" or "HAND DETECTED" => new Color(.10f, .31f, .25f),
                _ => new Color(.12f, .21f, .24f)
            };
            cameraDetail.style.display = state == "WEBCAM OFF" ? DisplayStyle.None : DisplayStyle.Flex;
            cameraDetail.text = VietnameseHudText.Camera(control.CameraStatus);
            if (!string.IsNullOrEmpty(control.ActiveDevice))
                cameraDetail.text += $"\n{control.ActiveDevice}";
            if (control.Connected)
                cameraDetail.text += $"\n{VietnameseHudText.Camera(control.TrackingStatus)}\n{VietnameseHudText.Gesture(control.GestureStatus)} · {VietnameseHudText.Calibration(control.CalibrationStatus)}";

            var texture = control.Preview;
            bool hasVideo = control.Connected && texture != null;
            previewToggle.style.display = hasVideo ? DisplayStyle.Flex : DisplayStyle.None;
            previewToggle.text = previewHidden ? "Hiện hình xem trước" : "Ẩn hình xem trước";
            bool visible = hasVideo && !previewHidden;
            bool debugVisible = hasVideo && (showLandmarks || control.Mode == HandControlMode.Debug);
            previewFrame.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            preview.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            preview.image = visible ? texture : null;
            landmarks.style.display = hasVideo && control.Mode != HandControlMode.Debug ? DisplayStyle.Flex : DisplayStyle.None;
            landmarks.text = showLandmarks ? "Ẩn các khớp tay" : "Hiện các khớp tay";
            skeleton.style.display = debugVisible && visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible) LayoutPreview(texture);
            if (debugVisible && visible) skeleton.MarkDirtyRepaint();

            landmarkStats.style.display = debugVisible ? DisplayStyle.Flex : DisplayStyle.None;
            if (debugVisible)
            {
                landmarkStats.text = $"{HandStats("Tay trái", control.LeftHand)}\n{HandStats("Tay phải", control.RightHand)}\n" +
                    $"{control.TrackingFps:F1} FPS nhận diện · {control.TrackingLatencyMs:F0} ms\n" +
                    $"{VietnameseHudText.Gesture(control.GestureStatus)} · {VietnameseHudText.Command(control.CommandStatus)}";
                if (!control.LeftHand.HasTracking && !control.RightHand.HasTracking)
                    landmarkStats.text += $"\n{VietnameseHudText.Camera(control.TrackingHint)}";
            }

            settings.style.display = control.SettingsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            if (!control.SettingsOpen) return;
            webcam.text = control.Requested ? "Tắt webcam · Bàn phím và chuột" : "Bật điều khiển qua Webcam";
            keyboardMode.SetEnabled(control.Mode != HandControlMode.KeyboardMouse);
            handMode.SetEnabled(control.Connected && control.Mode != HandControlMode.HandControl);
            debugMode.SetEnabled(control.Connected && control.Mode != HandControlMode.Debug);
            calibrateLeft.SetEnabled(control.Connected);
            calibrateRight.SetEnabled(control.Connected);
            detail.text = $"{VietnameseHudText.Camera(control.CameraStatus)}\n{VietnameseHudText.Camera(control.TrackingStatus)}\n{VietnameseHudText.Calibration(control.CalibrationStatus)}";
            if (!WebcamCombatControl.Supported) detail.text += "\nTính năng nhận diện tay có trên macOS.";
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .9f;
            var choices = WebcamCombatControl.Supported ? WebCamTexture.devices.Select(x=>x.name).ToList() : new List<string>();
            devices.SetEnabled(choices.Count > 0);
            if (choices.Count == 0) choices.Add(NoCameraOption);
            devices.choices = choices;
            devices.SetValueWithoutNotify(choices.Contains(control.Device) ? control.Device : choices[0]);
        }

        private void LateUpdate()
        {
            if (diagnosticsReadout == null || !RuntimeDiagnostics.IsEnabled(diagnosticsOwner)) return;
            diagnosticsReadout.text = $"Chẩn đoán [F7]\n{RuntimeDiagnostics.ReadMovement(control)}\n" +
                $"{RuntimeDiagnostics.LatestAttack} · chi tiết trong Console";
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
            $"{name} · {hand.ReliableJoints(.35f)}/21 · {hand.Confidence:P0}" : $"{name} · 0/21";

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
