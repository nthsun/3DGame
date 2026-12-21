using System;
using ShadowArena.PSGameplay;
using UnityEngine;

namespace ShadowArena.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatFeedback : MonoBehaviour
    {
        [SerializeField] private string defeatMessage = "KAEL DEFEATED · press R to reset practice";
        public event Action<string, Color> Reported;
        private CombatImpactNumbers numbers;

        internal void ShowWeaponImpact(Damageable target, DamageResult hit, Color tint, bool heavy, bool periodic = false)
        {
            ShowOutgoing(target, hit);
            if (!isActiveAndEnabled || !PsArsenal.Supports(gameObject.scene.path) ||
                (hit.Damage <= 0 && hit.Outcome != DamageOutcome.Blocked)) return;
            if (numbers == null) numbers = gameObject.AddComponent<CombatImpactNumbers>();
            numbers.Show(hit, tint, heavy, periodic);
        }

        internal void ClearImpactNumbers()
        {
            if (numbers != null) numbers.Clear();
        }

        private void OnDisable() => ClearImpactNumbers();

        public void Show(string message, Color color) => Reported?.Invoke(message, color);

        public void ShowOutgoing(Damageable target, DamageResult hit)
        {
            if (hit.Damage > 0)
            {
                string suffix = hit.Outcome == DamageOutcome.Killed ? " · defeated" : "";
                Show($"{target.name}  −{hit.Damage} HP{suffix}", new Color(1f, 0.78f, 0.38f));
            }
        }

        public void ShowIncoming(DamageResult hit)
        {
            switch (hit.Outcome)
            {
                case DamageOutcome.Parried:
                    Show("PERFECT PARRY", new Color(0.48f, 1f, 0.82f));
                    break;
                case DamageOutcome.Blocked:
                    Show($"BLOCK  −{hit.Damage} HP", new Color(0.68f, 0.86f, 1f));
                    break;
                case DamageOutcome.Evaded:
                    Show("DODGE · no damage", new Color(0.68f, 0.86f, 1f));
                    break;
                case DamageOutcome.Hit:
                    Show($"HIT  −{hit.Damage} HP", new Color(1f, 0.59f, 0.51f));
                    break;
                case DamageOutcome.Killed:
                    Show(defeatMessage, new Color(1f, 0.47f, 0.41f));
                    break;
            }
        }
    }
}
