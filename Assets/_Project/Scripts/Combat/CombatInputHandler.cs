using ShadowArena.Input;
using ShadowArena.PSGameplay;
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
        private PsArsenal ps;

        private bool PsMode => ps != null && ps.OwnsGameplayInput;
        private bool MouseAttackAllowed => ps == null || ps.MouseAttackAllowed;
        private bool Webcam => control != null && control.OwnsGameplayInput;
        public bool IsCaptured => input != null && (PsMode ? ps.ControlsActive : Webcam ? control.HandInputAllowed :
            (input.CursorCaptured || (targeting != null && targeting.PointerAllowsCombat)) &&
            (control == null || !control.SettingsOpen));
        public bool LightPressed => IsCaptured && !PsMode && (Webcam
            ? control.Pulse is HandGesture.SwipeLeft or HandGesture.SwipeRight
            : MouseAttackAllowed && Mouse.current?.leftButton.wasPressedThisFrame == true);
        internal bool BufferedCastMousePressed => !Webcam && LightPressed;
        public bool HeavyPressed => IsCaptured && !PsMode && (Webcam
            ? control.Pulse == HandGesture.FastSwing
            : MouseAttackAllowed && Mouse.current?.rightButton.wasPressedThisFrame == true);
        internal bool LightHeld => IsCaptured && (PsMode ? ps.Fire : !Webcam && MouseAttackAllowed && Mouse.current?.leftButton.isPressed == true);
        internal bool HeavyHeld => IsCaptured && !PsMode && !Webcam && MouseAttackAllowed && Mouse.current?.rightButton.isPressed == true;
        public bool BlockHeld => IsCaptured && !PsMode && (Webcam ? control.Guard : Keyboard.current?.leftCtrlKey.isPressed == true);
        public ShadowSkill SkillPressed => !IsCaptured || PsMode ? ShadowSkill.None : Webcam ? control.Pulse switch
        {
            HandGesture.Push => ShadowSkill.Slash,
            HandGesture.Raised => ShadowSkill.Burst,
            _ => ShadowSkill.None
        } : Keyboard.current == null ? ShadowSkill.None :
            Keyboard.current.qKey.wasPressedThisFrame ? ShadowSkill.Slash :
            Keyboard.current.eKey.wasPressedThisFrame ? ShadowSkill.Step :
            Keyboard.current.rKey.wasPressedThisFrame ? ShadowSkill.Burst : ShadowSkill.None;
        public bool DodgePressed => input.DodgePressed;
        public bool JumpPressed => input.JumpPressed;
        internal int SourceVersion => (control != null ? control.SourceVersion : 0) + (ps != null ? ps.Version : 0);
        internal HandGesture Gesture => Webcam ? control.Pulse : HandGesture.None;

        internal void Aim(HandGesture gesture) => targeting?.BeginAim(gesture);
        internal void StepAim(float deltaTime) => targeting?.StepAim(deltaTime);

        private void Awake()
        {
            input = GetComponent<KaelInput>();
            control = GetComponent<WebcamCombatControl>();
            targeting = GetComponent<CombatTargeting>();
            ps = GetComponent<PsArsenal>();
        }
    }
}
