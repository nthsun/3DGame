using ShadowArena.Combat;
using ShadowArena.Enemy;
using UnityEngine;

namespace ShadowArena.Boss
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Damageable), typeof(EnemyDetection))]
    public sealed class BossStrike : MonoBehaviour
    {
        private Damageable owner;
        private EnemyDetection detection;
        private BossAttackDefinition attack;
        private bool attempted;

        private void Awake()
        {
            owner = GetComponent<Damageable>();
            detection = GetComponent<EnemyDetection>();
        }

        public void StartAttack(BossAttackDefinition definition)
        {
            attack = definition;
            attempted = false;
        }

        internal DamageOutcome ResolveFinale(Vector3? circle, float radius)
        {
            if (attack == null || attempted) return DamageOutcome.Ignored;
            attempted = true;
            if (!detection.HasLivingTarget) return DamageOutcome.Ignored;
            Damageable target = detection.Target;
            Vector3 delta = target.transform.position - transform.position;
            Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
            if (!target.CanBeHitBy(owner) || !detection.ClearLine()) return DamageOutcome.Ignored;

            if (circle is Vector3 center)
            {
                Vector3 offset = target.transform.position - center;
                if (Mathf.Abs(offset.y) > attack.VerticalReach ||
                    Vector3.ProjectOnPlane(offset, Vector3.up).sqrMagnitude > radius * radius ||
                    !FinaleClear(center + Vector3.up * .25f, target.transform.position + Vector3.up * .7f))
                    return DamageOutcome.Ignored;
            }
            else if (Mathf.Abs(delta.y) > attack.VerticalReach || flat.sqrMagnitude > attack.Range * attack.Range ||
                Vector3.Angle(transform.forward, flat) > attack.HalfAngle) return DamageOutcome.Ignored;

            return target.Receive(new DamageRequest(owner, attack.Damage,
                target.transform.position + Vector3.up * .85f, flat.normalized * attack.Knockback)).Outcome;
        }

        internal static bool FinaleClear(Vector3 from, Vector3 to)
        {
            foreach (var hit in Physics.RaycastAll(from, (to - from).normalized, Vector3.Distance(from, to),
                ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Damageable>() == null) return false;
            return true;
        }

        public void Cancel() => attack = null;

        public DamageOutcome Sample(float previous, float elapsed)
        {
            if (attack == null || attempted || elapsed <= previous || elapsed < attack.Windup ||
                previous >= attack.HitEnd || !detection.HasLivingTarget) return DamageOutcome.Ignored;

            Damageable target = detection.Target;
            Vector3 delta = target.transform.position - transform.position;
            Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
            if (Mathf.Abs(delta.y) > attack.VerticalReach || flat.sqrMagnitude > attack.Range * attack.Range ||
                (flat.sqrMagnitude > 0.0001f && Vector3.Angle(transform.forward, flat) > attack.HalfAngle) ||
                !target.CanBeHitBy(owner) || !detection.ClearLine()) return DamageOutcome.Ignored;

            attempted = true;
            return target.Receive(new DamageRequest(owner, attack.Damage,
                target.transform.position + Vector3.up * 0.85f, flat.normalized * attack.Knockback)).Outcome;
        }
    }
}
