using ShadowArena.Combat;
using ShadowArena.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ShadowArena.SceneManagement
{
    [DefaultExecutionOrder(-60)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class WorldArea : MonoBehaviour
    {
        [SerializeField] private HealthSystem player;
        [SerializeField] private Transform arrival;
        [SerializeField] private Transform gate;
        [SerializeField] private string destination;
        [SerializeField] private string gateName;
        [SerializeField] private string directions;
        [SerializeField] private Transform checkpoint;
        [SerializeField] private Transform checkpointArrival;
        [SerializeField, Min(0.5f)] private float interactionRadius = 2.5f;

        private InputAction interact;
        private Label prompt;
        private string travelError;
        private float restedUntil;
        private SceneNavigator navigator;
        private string scenePath;

        private void Start()
        {
            scenePath = gameObject.scene.path;
            navigator = GameBootstrap.SceneNavigator;
            interact = InputSystem.actions?.FindAction("Player/Interact");
            if (navigator.WorldTravel.TryTakeArrival(scenePath, out int health, out bool atCheckpoint))
            {
                MovePlayer(atCheckpoint && checkpointArrival != null ? checkpointArrival : arrival);
                player.ApplyDamage(player.Maximum - health);
            }

            prompt = new Label { name = "world-area-prompt", pickingMode = PickingMode.Ignore };
            prompt.style.position = Position.Absolute;
            prompt.style.top = 24f;
            prompt.style.right = 24f;
            prompt.style.maxWidth = Length.Percent(45f);
            prompt.style.whiteSpace = WhiteSpace.Normal;
            prompt.style.paddingLeft = 12f;
            prompt.style.paddingRight = 12f;
            prompt.style.paddingTop = 8f;
            prompt.style.paddingBottom = 8f;
            prompt.style.backgroundColor = new Color(0.04f, 0.08f, 0.10f, 0.94f);
            prompt.style.color = new Color(0.87f, 0.95f, 0.89f);
            GetComponent<UIDocument>().rootVisualElement.Add(prompt);
        }

        private void Update()
        {
            if (navigator.IsLoading)
            {
                prompt.text = "Travelling…";
                return;
            }

            bool pressed = interact?.WasPressedThisFrame() == true;
            if (!player.IsAlive && checkpoint != null)
            {
                bool useCheckpoint = navigator.WorldTravel.HasCheckpoint(scenePath);
                prompt.text = travelError ?? (useCheckpoint ? "[E / Y] Return to the ward" : "[E / Y] Return to the forest entrance");
                if (pressed)
                {
                    SceneLoadResult result = navigator.ReloadActive();
                    if (result == SceneLoadResult.Started)
                        navigator.WorldTravel.SetArrival(scenePath, player.Maximum, useCheckpoint);
                    else
                        travelError = "Unable to reload this area.";
                }
                return;
            }

            bool nearGate = player.IsAlive && WithinReach(gate);
            bool nearWard = player.IsAlive && checkpoint != null && WithinReach(checkpoint);
            prompt.text = (nearGate, nearWard) switch
            {
                (true, _) => travelError ?? $"[E / Y] {gateName}",
                (_, true) => Time.unscaledTime < restedUntil ? "Wayfarer's Ward lit. Checkpoint set." : "[E / Y] Rest at the Wayfarer's Ward",
                _ => directions
            };

            if (!nearGate) travelError = null;
            if (!pressed) return;
            if (nearGate)
            {
                SceneLoadResult result = navigator.Load(destination);
                if (result == SceneLoadResult.Started)
                    navigator.WorldTravel.SetArrival(destination, player.Current);
                else
                    travelError = "This route is currently unavailable.";
            }
            else if (nearWard)
            {
                navigator.WorldTravel.ActivateCheckpoint(scenePath);
                player.ResetHealth();
                restedUntil = Time.unscaledTime + 2f;
            }
        }

        private bool WithinReach(Transform marker) =>
            (marker.position - player.transform.position).sqrMagnitude <= interactionRadius * interactionRadius;

        private void MovePlayer(Transform marker)
        {
            CharacterController controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(marker.position, marker.rotation);
            controller.enabled = true;
        }
    }
}
