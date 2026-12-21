using ShadowArena.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowArena.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(KaelInput))]
    public sealed class CombatInputHandler : MonoBehaviour
    {
        private KaelInput input;
        private WebcamCombatControl control;
        private CombatTargeting targeting;

        private bool Webcam => control != null && control.GestureInputActive;
        public bool IsCaptured => input != null &&
            (input.CursorCaptured || (targeting != null && targeting.PointerAllowsCombat)) &&
            (control == null || !control.SettingsOpen);
        public bool LightPressed => IsCaptured && (Webcam
            ? control.Pulse is HandGesture.SwipeLeft or HandGesture.SwipeRight
            : Mouse.current?.leftButton.wasPressedThisFrame == true);
        public bool HeavyPressed => IsCaptured && (Webcam
            ? control.Pulse == HandGesture.FastSwing
            : Mouse.current?.rightButton.wasPressedThisFrame == true);
        internal bool LightHeld => IsCaptured && !Webcam && Mouse.current?.leftButton.isPressed == true;
        internal bool HeavyHeld => IsCaptured && !Webcam && Mouse.current?.rightButton.isPressed == true;
        public bool BlockHeld => IsCaptured && (Webcam ? control.Guard : Keyboard.current?.leftCtrlKey.isPressed == true);
        public ShadowSkill SkillPressed => !IsCaptured ? ShadowSkill.None : Webcam ? control.Pulse switch
        {
            HandGesture.Push => ShadowSkill.Slash,
            HandGesture.Raised => ShadowSkill.Burst,
            _ => Keyboard.current?.eKey.wasPressedThisFrame == true ? ShadowSkill.Step : ShadowSkill.None
        } : Keyboard.current == null ? ShadowSkill.None :
            Keyboard.current.qKey.wasPressedThisFrame ? ShadowSkill.Slash :
            Keyboard.current.eKey.wasPressedThisFrame ? ShadowSkill.Step :
            Keyboard.current.rKey.wasPressedThisFrame ? ShadowSkill.Burst : ShadowSkill.None;
        public bool DodgePressed => input.DodgePressed;
        public bool JumpPressed => input.JumpPressed;
        internal int SourceVersion => control != null ? control.SourceVersion : 0;
        internal HandGesture Gesture => Webcam ? control.Pulse : HandGesture.None;

        internal void Aim(HandGesture gesture) => targeting?.BeginAim(gesture);
        internal void StepAim(float deltaTime) => targeting?.StepAim(deltaTime);

        private void Awake()
        {
            input = GetComponent<KaelInput>();
            control = GetComponent<WebcamCombatControl>();
            targeting = GetComponent<CombatTargeting>();
        }
    }
}
