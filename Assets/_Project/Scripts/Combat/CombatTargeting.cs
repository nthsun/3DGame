using ShadowArena.CameraSystem;
using ShadowArena.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ShadowArena.Combat
{
    [DefaultExecutionOrder(-70)]
    [DisallowMultipleComponent]
    public sealed class CombatTargeting : MonoBehaviour
    {
        [SerializeField] private KaelOrbitCamera orbit;
        [SerializeField] private UIDocument hud;
        [SerializeField, Min(0.5f)] private float selectionRange = 11f;
        [SerializeField, Min(1f)] private float attackTurnSpeed = 660f;

        private readonly RaycastHit[] hits = new RaycastHit[32];
        private KaelInput input;
        private WebcamCombatControl webcam;
        private Camera view;
        private Damageable hovered;
        private Damageable selected;
        private Damageable aimedTarget;
        private Vector3 gestureDirection;
        private Label marker;
        private Label reticle;
        private bool pointerMode;
        private bool handLock;
        private PlayerCombatController combat;

        internal bool PointerAllowsCombat { get; private set; }
        internal string Status => Valid(selected)
            ? $"{selected.name.Replace('_', ' ')} · {selected.Health.Current}/{selected.Health.Maximum} HP"
            : pointerMode ? "Pointer" : "Reticle";

        private void Awake()
        {
            input = GetComponent<KaelInput>();
            combat = GetComponent<PlayerCombatController>();
            webcam = GetComponent<WebcamCombatControl>();
            view = orbit.GetComponent<Camera>();
        }

        private void Start()
        {
            var root = hud.rootVisualElement;
            marker = MakeIndicator("combat-target-marker", "▼", 24);
            reticle = MakeIndicator("combat-target-reticle", "+", 19);
            root.Add(marker);
            root.Add(reticle);
        }

        private void Update()
        {
            PointerAllowsCombat = false;
            input.PointerGameplay = false;
            hovered = null;
            if (!Valid(selected)) selected = null;
            if (webcam == null || !webcam.OwnsGameplayInput) handLock = false;
            if (!Application.isFocused || (webcam != null && webcam.SettingsOpen)) return;
            if (Keyboard.current?.tKey.wasPressedThisFrame == true)
            {
                pointerMode = input.CursorCaptured;
                input.SetCursorCaptured(!pointerMode);
            }
            if (input.CursorCaptured) pointerMode = false;

            if (webcam != null && webcam.OwnsGameplayInput)
            {
                if (webcam.Pointing)
                {
                    Vector2 cursor = webcam.HandPointer;
                    hovered = Pick(view.ViewportPointToRay(cursor));
                    if (webcam.TargetPressed)
                    {
                        selected = hovered;
                        handLock = selected != null;
                    }
                }
                if (handLock && webcam.HandInputAllowed && webcam.LeftHand.HasTracking &&
                    combat.CanTurn && input.Move.sqrMagnitude < .001f &&
                    Valid(selected) && ClearAttackLine(selected))
                {
                    BeginAim(HandGesture.None);
                    StepAim(Time.deltaTime);
                }
                return;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 screen = input.CursorCaptured ? view.pixelRect.center : mouse.position.ReadValue();
                if (view.pixelRect.Contains(screen) && (input.CursorCaptured || !OverControl(screen)))
                {
                    // Escape and loss of focus leave orbit unlocked. The next deliberate click can still attack.
                    PointerAllowsCombat = !input.CursorCaptured;
                    if (PointerAllowsCombat && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                        pointerMode = true;
                    hovered = Pick(view.ScreenPointToRay(screen));
                    if ((mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) &&
                        (hovered != null || !input.CursorCaptured))
                        selected = hovered;
                }
            }
            input.PointerGameplay = pointerMode;
            if (Keyboard.current?.tabKey.wasPressedThisFrame == true)
                selected = selected != null ? null : hovered != null ? hovered : FindVisibleTarget();
        }

        internal void BeginAim(HandGesture gesture)
        {
            aimedTarget = Valid(selected) && ClearAttackLine(selected) ? selected : null;
            gestureDirection = Vector3.zero;
            if (gesture is HandGesture.SwipeLeft or HandGesture.SwipeRight or HandGesture.FastSwing or HandGesture.Push)
            {
                float angle = gesture == HandGesture.SwipeRight ? 16f : gesture == HandGesture.SwipeLeft ? -16f : 0f;
                gestureDirection = Quaternion.AngleAxis(angle, Vector3.up) * orbit.PlanarForward;
            }
        }

        internal void StepAim(float deltaTime)
        {
            Vector3 direction = gestureDirection;
            if (Valid(aimedTarget) && ClearAttackLine(aimedTarget)) direction = aimedTarget.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= .001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
                attackTurnSpeed * deltaTime);
        }

        private bool OverControl(Vector2 screen)
        {
            var panel = hud.rootVisualElement.panel;
            if (panel == null) return false;
            Vector2 point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            for (var element = panel.Pick(point); element != null; element = element.parent)
                if (element is Button || element.name == "scene-audio-controls") return true;
            return false;
        }

        private Damageable Pick(Ray ray)
        {
            int count = Physics.RaycastNonAlloc(ray, hits, view.farClipPlane, ~0, QueryTriggerInteraction.Collide);
            if (count == hits.Length) return null;
            Damageable best = null;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                var collider = hit.collider;
                if (hit.distance >= nearest || collider.transform.IsChildOf(transform)) continue;
                Damageable target = collider.TryGetComponent(out Hurtbox hurtbox)
                    ? hurtbox.Target : collider.GetComponentInParent<Damageable>();
                if (collider.isTrigger && !Valid(target)) continue;
                nearest = hit.distance;
                best = Valid(target) ? target : null;
            }
            return best;
        }

        private Damageable FindVisibleTarget()
        {
            Damageable best = null;
            float score = float.PositiveInfinity;
            foreach (var target in FindObjectsByType<Damageable>(FindObjectsInactive.Exclude))
            {
                if (!Valid(target)) continue;
                Vector3 viewport = view.WorldToViewportPoint(TargetPoint(target));
                if (viewport.z <= 0f || viewport.x < .05f || viewport.x > .95f ||
                    viewport.y < .05f || viewport.y > .95f || !ClearAttackLine(target)) continue;
                float candidate = (target.transform.position - transform.position).magnitude / selectionRange
                    + 2f * new Vector2(viewport.x - .5f, viewport.y - .5f).sqrMagnitude;
                if (candidate >= score) continue;
                best = target;
                score = candidate;
            }
            return best;
        }

        private bool ClearAttackLine(Damageable target)
        {
            Vector3 origin = transform.position + Vector3.up;
            Vector3 delta = TargetPoint(target) - origin;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, hits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var obstruction = hits[i].transform;
                if (!obstruction.IsChildOf(transform) && !obstruction.IsChildOf(target.transform)) return false;
            }
            return true;
        }

        private bool Valid(Damageable target) => target != null && target.isActiveAndEnabled &&
            target.Faction == CombatFaction.Enemy && target.Health != null && target.Health.IsAlive &&
            (target.transform.position - transform.position).sqrMagnitude <= selectionRange * selectionRange;

        private static Vector3 TargetPoint(Damageable target) => target.transform.position + Vector3.up;

        private void LateUpdate()
        {
            if (marker?.panel == null) return;
            bool show = Application.isFocused && (webcam == null || !webcam.SettingsOpen);
            bool handAim = webcam != null && webcam.Pointing;
            reticle.style.display = show && (input.CursorCaptured || handAim) ? DisplayStyle.Flex : DisplayStyle.None;
            Vector2 screen = handAim ? (Vector2)view.ViewportToScreenPoint(webcam.HandPointer) : view.pixelRect.center;
            var center = RuntimePanelUtils.ScreenToPanel(marker.panel, new Vector2(screen.x, Screen.height - screen.y));
            Position(reticle, center, 20);
            var target = hovered != null ? hovered : selected;
            if (!show || !Valid(target) || !ClearAttackLine(target))
            {
                marker.style.display = DisplayStyle.None;
                return;
            }
            Vector3 point = TargetPoint(target) + Vector3.up * .7f;
            Vector3 projected = view.WorldToScreenPoint(point);
            bool visible = projected.z > 0f && view.pixelRect.Contains(projected);
            marker.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;
            marker.style.color = target == selected ? new Color(1f, .69f, .28f) : new Color(.66f, .89f, 1f);
            Position(marker, RuntimePanelUtils.CameraTransformWorldToPanel(marker.panel, point, view), 28);
        }

        private static Label MakeIndicator(string name, string text, int fontSize)
        {
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.style.position = UnityEngine.UIElements.Position.Absolute;
            label.style.display = DisplayStyle.None;
            label.style.fontSize = fontSize;
            label.style.color = Color.white;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            return label;
        }

        private static void Position(Label label, Vector2 point, float size)
        {
            label.style.width = label.style.height = size;
            label.style.left = point.x - size * .5f;
            label.style.top = point.y - size * .5f;
        }

        private void OnDisable()
        {
            PointerAllowsCombat = false;
            if (input != null) input.PointerGameplay = false;
            if (marker != null) marker.style.display = DisplayStyle.None;
            if (reticle != null) reticle.style.display = DisplayStyle.None;
        }

        private void OnDestroy()
        {
            marker?.RemoveFromHierarchy();
            reticle?.RemoveFromHierarchy();
        }
    }
}
