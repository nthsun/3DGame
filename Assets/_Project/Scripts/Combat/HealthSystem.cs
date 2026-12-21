using System;
using UnityEngine;
using ShadowArena.Diagnostics;

namespace ShadowArena.Combat
{
    [DisallowMultipleComponent]
    public sealed class HealthSystem : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximum = 100;

        public int Maximum => maximum;
        public int Current { get; private set; }
        public bool IsAlive => Current > 0;
        public event Action Changed;

        private void Awake() => ResetHealth();

        public int ApplyDamage(int damage)
        {
            int applied = Mathf.Clamp(damage, 0, Current);
            if (applied > 0)
            {
                Current -= applied;
                RuntimeDiagnostics.HealthChanged(this, Changed != null);
                Changed?.Invoke();
            }
            return applied;
        }

        public int Heal(int amount)
        {
            if (!IsAlive || amount <= 0) return 0;

            int restored = Mathf.Min(amount, Maximum - Current);
            if (restored <= 0) return 0;

            Current += restored;
            Changed?.Invoke();
            return restored;
        }

        public void ResetHealth()
        {
            Current = maximum;
            Changed?.Invoke();
        }
    }
}
