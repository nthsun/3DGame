using ShadowArena.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShadowArena.Combat
{
    [DisallowMultipleComponent]
    internal sealed class CombatImpactNumbers : MonoBehaviour
    {
        private const int Capacity = 24;
        private const float Lifetime = .78f;
        private readonly Entry[] entries = new Entry[Capacity];
        private int next;
        private VisualElement layer;
        private UIDocument document;
        private HealthSystem health;
        private Camera view;

        private struct Entry
        {
            internal Label Label;
            internal Vector3 Point;
            internal float Started;
            internal bool Active;
        }

        private void Awake() => health = GetComponent<HealthSystem>();

        internal void Show(DamageResult hit, Color tint, bool heavy, bool periodic)
        {
            bool blocked = hit.Outcome == DamageOutcome.Blocked;
            if ((!blocked && (hit.Damage <= 0 || hit.Outcome is not (DamageOutcome.Hit or DamageOutcome.Killed))) ||
                Suppressed() || !EnsureLayer()) return;

            ref Entry entry = ref entries[next];
            next = (next + 1) % Capacity;
            bool strong = heavy || (!periodic && hit.Damage >= 240);
            entry.Label.text = blocked
                ? (hit.Damage > 0 ? $"BLOCK −{hit.Damage}" : "BLOCK")
                : hit.Damage.ToString();
            entry.Label.style.fontSize = periodic ? 16 : strong ? 29 : 22;
            entry.Label.style.color = blocked ? new Color(1f, .78f, .42f) : Color.Lerp(tint, Color.white, .34f);
            entry.Point = hit.Request.Point + Vector3.up * .40f;
            entry.Started = Time.unscaledTime;
            entry.Active = true;
            Place(ref entry, 0f);
        }

        private bool Suppressed() => !isActiveAndEnabled || health == null || !health.IsAlive ||
            Time.timeScale <= 0f || LegendaryArtifactCinematic.Locks(gameObject.scene);

        private bool EnsureLayer()
        {
            if (layer?.panel != null) return true;
            if (document == null)
            {
                foreach (var hud in FindObjectsByType<CombatHud>(FindObjectsSortMode.None))
                {
                    if (hud.gameObject.scene != gameObject.scene) continue;
                    document = hud.GetComponent<UIDocument>();
                    break;
                }
            }

            var root = document != null ? document.rootVisualElement : null;
            if (root?.panel == null) return false;
            layer?.RemoveFromHierarchy();
            layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.top = layer.style.right = layer.style.bottom = 0f;
            root.Add(layer);
            for (int i = 0; i < entries.Length; i++)
            {
                var label = new Label { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
                label.style.position = Position.Absolute;
                label.style.width = 120f;
                label.style.height = 38f;
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
                label.style.unityTextOutlineWidth = 1.35f;
                label.style.unityTextOutlineColor = new Color(.035f, .025f, .065f);
                label.style.display = DisplayStyle.None;
                layer.Add(label);
                entries[i] = new Entry { Label = label };
            }
            return true;
        }

        private void LateUpdate()
        {
            if (layer == null) return;
            if (Suppressed() || layer.panel == null)
            {
                Clear();
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                ref Entry entry = ref entries[i];
                if (!entry.Active) continue;
                float progress = (Time.unscaledTime - entry.Started) / Lifetime;
                if (progress >= 1f) Hide(ref entry);
                else Place(ref entry, progress);
            }
        }

        private void Place(ref Entry entry, float progress)
        {
            if (view == null || !view.isActiveAndEnabled) view = Camera.main;
            if (view == null || view.WorldToViewportPoint(entry.Point).z <= 0f)
            {
                entry.Label.style.display = DisplayStyle.None;
                return;
            }

            Vector2 point = RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel,
                entry.Point + Vector3.up * (progress * .48f), view);
            point = layer.WorldToLocal(point);
            entry.Label.style.translate = new Translate(point.x - 60f, point.y - 19f);
            entry.Label.style.opacity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.32f, 1f, progress));
            entry.Label.style.display = DisplayStyle.Flex;
        }

        private static void Hide(ref Entry entry)
        {
            entry.Active = false;
            if (entry.Label != null) entry.Label.style.display = DisplayStyle.None;
        }

        internal void Clear()
        {
            for (int i = 0; i < entries.Length; i++) Hide(ref entries[i]);
        }

        private void OnDisable() => Clear();

        private void OnDestroy() => layer?.RemoveFromHierarchy();
    }
}
