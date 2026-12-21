using ShadowArena.Presentation;
using System;
using UnityEngine;

namespace ShadowArena.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HealthSystem))]
    public sealed class Damageable : MonoBehaviour
    {
        [SerializeField] private CombatFaction faction;
        private IDamageDefense defense;

        public HealthSystem Health { get; private set; }
        public CombatFaction Faction => faction;
        public event Action<DamageResult> Resolved;

        private void Awake()
        {
            Health = GetComponent<HealthSystem>();
            defense = GetComponent<IDamageDefense>();
        }

        public bool CanBeHitBy(Damageable source) =>
            source != null && source != this && faction != CombatFaction.Neutral &&
            source.faction != CombatFaction.Neutral && source.faction != faction && Health != null && Health.IsAlive;

        public DamageResult Receive(DamageRequest request)
        {
            if (LegendaryArtifactCinematic.Locks(gameObject.scene) || !CanBeHitBy(request.Source) || request.Damage <= 0)
            {
                return new DamageResult(request, DamageOutcome.Ignored, 0);
            }

            int damage = request.Damage;
            DamageOutcome outcome = defense != null ? defense.Defend(request, ref damage) : DamageOutcome.Hit;
            int applied = Health.ApplyDamage(damage);
            if (!Health.IsAlive)
            {
                outcome = DamageOutcome.Killed;
            }

            var result = new DamageResult(request, outcome, applied);
            Resolved?.Invoke(result);
            return result;
        }
    }
}
