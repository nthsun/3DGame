using ShadowArena.PSGameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowArena.Input
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class KaelInput : MonoBehaviour
    {
        private InputAction move;
        private InputAction sprint;
        private InputAction jump;
        private InputAction look;
        private WebcamCombatControl webcam;
        private PsArsenal ps;
        private bool PsMode => ps != null && ps.OwnsGameplayInput;
        private bool HandMode => PsMode || (webcam != null && webcam.OwnsGameplayInput);

        public bool CursorCaptured { get; private set; }
        internal bool PointerGameplay { get; set; }
        private bool GameplayActive => CursorCaptured || PointerGameplay;
        public Vector2 Move => PsMode ? ps.Move : HandMode ? webcam.HandMove :
            GameplayActive ? move.ReadValue<Vector2>() : Vector2.zero;
        public bool Sprint => PsMode ? ps.Move.sqrMagnitude >= .82f * .82f :
            HandMode ? webcam.HandSprint : GameplayActive && sprint.IsPressed();
        public bool JumpPressed => !HandMode && GameplayActive && jump.WasPressedThisFrame();
        public bool DodgePressed => !HandMode && GameplayActive && Keyboard.current?.leftAltKey.wasPressedThisFrame == true;
        public Vector2 Look => CursorCaptured && look.activeControl?.device is Mouse
            ? look.ReadValue<Vector2>()
            : Vector2.zero;

        private void OnEnable()
        {
            webcam = GetComponent<WebcamCombatControl>();
            ps = GetComponent<PsArsenal>();
            InputActionMap map = InputSystem.actions?.FindActionMap("Player");
            move = map?.FindAction("Move");
            sprint = map?.FindAction("Sprint");
            jump = map?.FindAction("Jump");
            look = map?.FindAction("Look");

            if (move == null || sprint == null || jump == null || look == null)
            {
                Debug.LogError("Kael needs the project-wide Player input map with Move, Sprint, Jump and Look.", this);
                enabled = false;
                return;
            }

            SetCursorCaptured(Application.isFocused);
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                SetCursorCaptured(!CursorCaptured);
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                PointerGameplay = false;
                SetCursorCaptured(false);
            }
        }

        private void OnDisable()
        {
            PointerGameplay = false;
            SetCursorCaptured(false);
        }

        public void SetCursorCaptured(bool captured)
        {
            CursorCaptured = captured && isActiveAndEnabled;
            Cursor.lockState = CursorCaptured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !CursorCaptured;
        }
    }
}
