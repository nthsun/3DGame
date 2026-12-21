using UnityEngine.InputSystem;

namespace ShadowArena.Input
{
    internal sealed class SceneNavigationInput
    {
        private readonly InputAction submit;
        private readonly InputAction cancel;

        public SceneNavigationInput()
        {
            InputActionMap ui = InputSystem.actions?.FindActionMap("UI");
            submit = ui?.FindAction("Submit");
            cancel = ui?.FindAction("Cancel");
        }

        public bool SubmitPressed => submit?.WasPressedThisFrame() == true;
        public bool CancelPressed => cancel?.WasPressedThisFrame() == true;
    }
}
