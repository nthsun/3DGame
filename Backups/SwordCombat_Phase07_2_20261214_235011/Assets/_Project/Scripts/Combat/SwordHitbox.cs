using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowArena.Combat
{
    [DisallowMultipleComponent]
    public sealed class SwordHitbox : MonoBehaviour
    {
        [SerializeField] private Transform bladeBase;
        [SerializeField] private Transform bladeTip;
        [SerializeField] private LayerMask hitLayers = ~0;
        [SerializeField] private LayerMask obstructionLayers = ~0;
        [SerializeField, Min(0f)] private float originHeight = 0.95f;

        private readonly HashSet<Damageable> targets = new();
        private readonly Collider[] overlaps = new Collider[24];
        private readonly RaycastHit[] obstructions = new RaycastHit[16];
        private Vector3 previousBase;
        private Vector3 previousTip;

        public void BeginSwing()
        {
            targets.Clear();
            previousBase = bladeBase.position;
            previousTip = bladeTip.position;
        }

        public void Sample(Damageable owner, AttackDefinition attack, float from, float to, Action<Damageable, DamageResult> onHit)
        {
            Vector3 currentBase = bladeBase.position;
            Vector3 currentTip = bladeTip.position;
            if (to >= from)
            {
                Vector3 startBase = Vector3.Lerp(previousBase, currentBase, from);
                Vector3 startTip = Vector3.Lerp(previousTip, currentTip, from);
                Vector3 endBase = Vector3.Lerp(previousBase, currentBase, to);
                Vector3 endTip = Vector3.Lerp(previousTip, currentTip, to);
                float travel = Mathf.Max(Vector3.Distance(startBase, endBase), Vector3.Distance(startTip, endTip));
                int sampleCount = Mathf.Clamp(Mathf.CeilToInt(travel / (attack.HitRadius * 0.75f)), 1, 16);
                for (int index = 0; index <= sampleCount; index++)
                {
                    float fraction = (float)index / sampleCount;
                    ResolveCapsule(owner, attack,
                        Vector3.Lerp(startBase, endBase, fraction), Vector3.Lerp(startTip, endTip, fraction), onHit);
                }
            }

            previousBase = currentBase;
            previousTip = currentTip;
        }

        private void ResolveCapsule(Damageable owner, AttackDefinition attack, Vector3 start, Vector3 end,
            Action<Damageable, DamageResult> onHit)
        {
            int count = Physics.OverlapCapsuleNonAlloc(start, end, attack.HitRadius, overlaps, hitLayers, QueryTriggerInteraction.Collide);
            Collider[] candidates = overlaps;
            if (count == overlaps.Length)
            {
                candidates = Physics.OverlapCapsule(start, end, attack.HitRadius, hitLayers, QueryTriggerInteraction.Collide);
                count = candidates.Length;
            }

            Vector3 source = owner.transform.position + Vector3.up * originHeight;
            for (int index = 0; index < count; index++)
            {
                Collider candidate = candidates[index];
                if (candidate == null || !candidate.TryGetComponent(out Hurtbox hurtbox))
                {
                    continue;
                }

                Damageable target = hurtbox.Target;
                if (target == null || targets.Contains(target) || !target.CanBeHitBy(owner))
                {
                    continue;
                }

                Vector3 point = candidate.bounds.ClosestPoint(Vector3.Lerp(start, end, 0.5f));
                if ((point - source).sqrMagnitude > attack.Reach * attack.Reach || IsObstructed(source, point, owner, target))
                {
                    continue;
                }

                Vector3 offset = Vector3.ProjectOnPlane(target.transform.position - owner.transform.position, Vector3.up);
                targets.Add(target);
                DamageResult result = target.Receive(new DamageRequest(owner, attack.Damage, point, offset.normalized * attack.Knockback));
                onHit(target, result);
            }
        }

        private bool IsObstructed(Vector3 origin, Vector3 point, Damageable owner, Damageable target)
        {
            Vector3 delta = point - origin;
            if (delta.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            int count = Physics.RaycastNonAlloc(origin, delta.normalized, obstructions, delta.magnitude,
                obstructionLayers, QueryTriggerInteraction.Ignore);
            RaycastHit[] hits = obstructions;
            if (count == obstructions.Length)
            {
                hits = Physics.RaycastAll(origin, delta.normalized, delta.magnitude,
                    obstructionLayers, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }
            for (int index = 0; index < count; index++)
            {
                Transform item = hits[index].collider.transform;
                if (!item.IsChildOf(owner.transform) && !item.IsChildOf(target.transform) &&
                    !hits[index].collider.TryGetComponent<Hurtbox>(out _))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
