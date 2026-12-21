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
        public bool LightPressed => IsCaptured && Mouse.current?.leftButton.wasPressedThisFrame == true;
        public bool HeavyPressed => IsCaptured && Mouse.current?.rightButton.wasPressedThisFrame == true;
        public bool BlockHeld => IsCaptured && Keyboard.current?.leftCtrlKey.isPressed == true;
        public ShadowSkill SkillPressed => !IsCaptured || Keyboard.current == null ? ShadowSkill.None :
            Keyboard.current.qKey.wasPressedThisFrame ? ShadowSkill.Slash :
            Keyboard.current.eKey.wasPressedThisFrame ? ShadowSkill.Step :
            Keyboard.current.rKey.wasPressedThisFrame ? ShadowSkill.Burst : ShadowSkill.None;
        public bool DodgePressed => input.DodgePressed;
        public bool JumpPressed => input.JumpPressed;
        public bool IsCaptured => input != null && input.CursorCaptured;

        private void Awake() => input = GetComponent<KaelInput>();
    }
}
