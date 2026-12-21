using ShadowArena.Combat;
using ShadowArena.Audio;
using UnityEngine;

namespace ShadowArena.Enemy
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Damageable), typeof(EnemyDetection))]
    public sealed class EnemyCombat : MonoBehaviour, IDamageDefense
    {
        private Damageable owner;
        private EnemyDetection detection;
        private EnemyAttackDefinition attack;
        private float guardReduction;
        private bool guarded;
        private bool attempted;

        private void Awake()
        {
            owner = GetComponent<Damageable>();
            detection = GetComponent<EnemyDetection>();
        }

        public void BeginAttack(EnemyAttackDefinition definition)
        {
            attack = definition;
            attempted = false;
            SceneAudio.EnemyAttack(this);
        }

        public bool InRange(EnemyAttackDefinition definition, float allowance = 0f)
        {
            if (!detection.HasLivingTarget) return false;
            Vector3 delta = detection.Target.transform.position - transform.position;
            float range = definition.Range + allowance;
            return Mathf.Abs(delta.y) <= definition.VerticalReach &&
                Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude <= range * range;
        }

        public DamageOutcome TryStrike(float previous, float elapsed)
        {
            if (attempted || elapsed <= previous || elapsed < attack.Windup || previous >= attack.HitEnd ||
                !InRange(attack) || !detection.ClearLine())
            {
                return DamageOutcome.Ignored;
            }

            Damageable target = detection.Target;
            Vector3 direction = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up).normalized;
            if (!target.CanBeHitBy(owner) || (direction.sqrMagnitude > 0f && Vector3.Dot(transform.forward, direction) < attack.FacingDot))
            {
                return DamageOutcome.Ignored;
            }

            attempted = true;
            var request = new DamageRequest(owner, attack.Damage, target.transform.position + Vector3.up * 0.9f,
                direction * attack.Knockback);
            return target.Receive(request).Outcome;
        }

        public void SetGuard(bool active, float reduction)
        {
            guarded = active;
            guardReduction = reduction;
        }

        public DamageOutcome Defend(DamageRequest request, ref int damage)
        {
            if (!guarded) return DamageOutcome.Hit;
            Vector3 direction = Vector3.ProjectOnPlane(request.Source.transform.position - transform.position, Vector3.up).normalized;
            if (Vector3.Dot(transform.forward, direction) < 0.25f) return DamageOutcome.Hit;
            damage = Mathf.RoundToInt(damage * (1f - guardReduction));
            return DamageOutcome.Blocked;
        }
    }
}
