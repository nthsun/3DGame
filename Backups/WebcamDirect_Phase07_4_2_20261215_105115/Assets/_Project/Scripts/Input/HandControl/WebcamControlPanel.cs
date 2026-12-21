using System.Collections.Generic;
using System.Linq;
using ShadowArena.Combat;
using UnityEngine;
using UnityEngine.UIElements;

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
        private Label overview;
        private Label detail;
        private Button webcam;
        private Button quickWebcam;
        private Button calibrate;
        private DropdownField devices;
        private float nextRefresh;

        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            monitor = Box();
            monitor.style.left = 22;
            monitor.style.top = 22;
            monitor.style.width = 246;
            monitor.pickingMode = PickingMode.Ignore;
            overview = new Label { name = "webcam-control-status", pickingMode = PickingMode.Ignore };
            overview.style.whiteSpace = WhiteSpace.Normal;
            monitor.Add(overview);
            quickWebcam = ActionButton(control.ToggleCamera, "Enable webcam · F9");
            quickWebcam.name = "webcam-hud-toggle";
            monitor.Add(quickWebcam);
            preview = new Image { name = "webcam-preview", pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit };
            preview.style.height = 122;
            preview.style.overflow = Overflow.Hidden;
            monitor.Add(preview);
            root.Add(monitor);

            settings = Box();
            settings.name = "combat-control-settings";
            settings.style.width = 398;
            settings.style.maxWidth = Length.Percent(91);
            settings.style.alignSelf = Align.Center;
            settings.style.top = Length.Percent(12);
            settings.style.display = DisplayStyle.None;
            var title = new Label("Combat controls");
            title.style.fontSize = 23;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            settings.Add(title);
            settings.Add(new Label("Keyboard & Mouse is ready by default"));
            webcam = ActionButton(control.ToggleCamera, "Enable Webcam Hand Control");
            webcam.name = "webcam-camera-toggle";
            settings.Add(webcam);
            devices = new DropdownField("Camera", new List<string>{ "No camera detected" }, 0);
            devices.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue != "No camera detected") control.SelectCamera(evt.newValue);
            });
            StyleField(devices);
            settings.Add(devices);
            var sensitivity = new EnumField("Sensitivity", control.Sensitivity);
            sensitivity.RegisterValueChangedCallback(evt => control.SetSensitivity((HandSensitivity)evt.newValue));
            StyleField(sensitivity);
            settings.Add(sensitivity);
            calibrate = ActionButton(control.Calibrate, "Calibrate center, reach and speed");
            settings.Add(calibrate);
            detail = new Label();
            detail.style.whiteSpace = WhiteSpace.Normal;
            settings.Add(detail);
            var guide = new Label("Swipe sideways for Light · swing faster for Heavy\nFist holds Block · open hand releases it\nPush palm toward lens for Q · hold palm high for R\nT switches pointer/orbit · click enemy to select · Tab toggles lock.");
            guide.style.whiteSpace = WhiteSpace.Normal;
            guide.style.marginTop = 9;
            settings.Add(guide);
            settings.Add(ActionButton(() => control.SetSettings(false), "Back to game · F8"));
            root.Add(settings);
        }

        private void Update()
        {
            string mode = control.GestureInputActive ? "Webcam Hand Control" : "Keyboard & Mouse";
            overview.text = $"{mode} · F8 Settings\n{combat.State} · {control.LockStatus} · T\n{control.CameraStatus}";
            if (control.Requested || control.SettingsOpen)
                overview.text += $"\n{control.TrackingStatus}\n{control.GestureStatus}\n{control.CalibrationStatus}";
            quickWebcam.text = control.Requested ? "Turn webcam off · F9" : "Enable webcam · F9";

            var texture = control.Preview;
            bool visible = control.Connected && texture != null;
            preview.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (preview.image != texture) preview.image = texture;
            if (visible)
            {
                preview.style.rotate = new Rotate(new Angle(texture.videoRotationAngle));
                preview.style.scale = new Scale(new Vector3(1,texture.videoVerticallyMirrored ? -1 : 1,1));
            }

            settings.style.display = control.SettingsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            if (!control.SettingsOpen) return;
            webcam.text = control.Requested ? "Turn webcam off · Keyboard & Mouse" : "Enable Webcam Hand Control";
            calibrate.SetEnabled(control.Connected);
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
