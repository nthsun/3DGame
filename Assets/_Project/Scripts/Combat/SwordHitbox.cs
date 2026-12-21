using System;
using System.Collections.Generic;
using UnityEngine;
using ShadowArena.Diagnostics;
using ShadowArena.PSGameplay;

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
        private readonly RaycastHit[] bladeContacts = new RaycastHit[16];
        private bool reportedSurface;
        private Vector3 previousBase;
        private Vector3 previousTip;
        private Transform frostfireBase;
        private Transform frostfireTip;
        private bool frostfireSwing;
        private int swingDamage;
        private RuntimeDiagnostics.AttackTrace diagnostic;

        internal Vector3 BladeBase => bladeBase.position;
        internal Vector3 BladeTip => bladeTip.position;

        public void BeginSwing()
        {
            EndFrostfireSwing();
            ResetSweep(bladeBase, bladeTip);
        }

        internal void BeginFrostfireSwing(Transform bladeStart, Transform bladeEnd)
        {
            frostfireBase = bladeStart;
            frostfireTip = bladeEnd;
            frostfireSwing = true;
            ResetSweep(bladeStart, bladeEnd);
        }

        internal void EndFrostfireSwing()
        {
            frostfireSwing = false;
            frostfireBase = frostfireTip = null;
        }

        internal void SetSwingDamage(int damage) => swingDamage = damage;

        private void ResetSweep(Transform bladeStart, Transform bladeEnd)
        {
            swingDamage = 0;
            targets.Clear();
            reportedSurface = false;
            previousBase = bladeStart.position;
            previousTip = bladeEnd.position;
        }

        internal void StartDiagnostic(Damageable owner, AttackDefinition attack, int index)
        {
            EndDiagnostic("Next swing started");
            if (!RuntimeDiagnostics.IsEnabled(owner)) return;
            diagnostic = RuntimeDiagnostics.Begin(owner, index < 0 ? "Heavy" : "Light", attack.name);
        }

        internal void EndDiagnostic(string reason)
        {
            diagnostic?.Finish(reason);
            diagnostic = null;
        }

        public void Sample(Damageable owner, AttackDefinition attack, float from, float to, Action<Damageable, DamageResult> onHit,
            Action<RaycastHit> onSurface = null)
        {
            bool legendarySweep = frostfireSwing;
            if (legendarySweep && (frostfireBase == null || frostfireTip == null)) return;
            Vector3 currentBase = frostfireSwing ? frostfireBase.position : bladeBase.position;
            Vector3 currentTip = frostfireSwing ? frostfireTip.position : bladeTip.position;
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
                    Vector3 root = Vector3.Lerp(startBase, endBase, fraction);
                    Vector3 tip = Vector3.Lerp(startTip, endTip, fraction);
                    ResolveCapsule(owner, attack, root, tip, onHit, legendarySweep);
                    if (legendarySweep && !frostfireSwing) return;
                    if (onSurface != null && !reportedSurface)
                        ObserveSurface(owner, attack, root, tip, onSurface);
                }
            }

            previousBase = currentBase;
            previousTip = currentTip;
        }

        // Surface contact is presentation only. A blocked ray to an enemy does not imply blade contact.
        private void ObserveSurface(Damageable owner, AttackDefinition attack, Vector3 root, Vector3 tip,
            Action<RaycastHit> onSurface)
        {
            Vector3 blade = tip - root;
            float length = blade.magnitude;
            if (length < .001f) return;
            int count = Physics.RaycastNonAlloc(root, blade / length, bladeContacts, length,
                obstructionLayers, QueryTriggerInteraction.Ignore);
            Vector3 source = owner.transform.position + Vector3.up * originHeight;
            float nearest = float.PositiveInfinity;
            RaycastHit surface = default;
            for (int i = 0; i < count; i++)
            {
                var hit = bladeContacts[i];
                if (hit.distance >= nearest || (hit.point - source).sqrMagnitude > attack.Reach * attack.Reach ||
                    hit.transform.IsChildOf(owner.transform) || hit.collider.GetComponentInParent<Damageable>() != null ||
                    IsObstructed(source, hit.point + hit.normal * .015f, owner, owner)) continue;
                nearest = hit.distance;
                surface = hit;
            }

            if (surface.collider == null) return;
            reportedSurface = true;
            onSurface(surface);
        }

        private void ResolveCapsule(Damageable owner, AttackDefinition attack, Vector3 start, Vector3 end,
            Action<Damageable, DamageResult> onHit, bool legendarySweep)
        {
            int count = Physics.OverlapCapsuleNonAlloc(start, end, attack.HitRadius, overlaps, hitLayers, QueryTriggerInteraction.Collide);
            Collider[] candidates = overlaps;
            if (count == overlaps.Length)
            {
                candidates = Physics.OverlapCapsule(start, end, attack.HitRadius, hitLayers, QueryTriggerInteraction.Collide);
                count = candidates.Length;
            }

            diagnostic?.ShapeQuery(count);
            Vector3 source = owner.transform.position + Vector3.up * originHeight;
            for (int index = 0; index < count; index++)
            {
                if (legendarySweep && !frostfireSwing) return;
                Collider candidate = candidates[index];
                if (candidate == null || !candidate.TryGetComponent(out Hurtbox hurtbox))
                {
                    diagnostic?.Reject(candidate, false, null, "Ignored", "collider has no Hurtbox", -1f);
                    continue;
                }

                Damageable target = hurtbox.Target;
                if (target == null || targets.Contains(target) || !target.CanBeHitBy(owner))
                {
                    diagnostic?.RejectInvalid(candidate, target, target != null && targets.Contains(target));
                    continue;
                }

                Vector3 point = candidate.bounds.ClosestPoint(Vector3.Lerp(start, end, 0.5f));
                bool outOfReach = (point - source).sqrMagnitude > attack.Reach * attack.Reach;
                if (outOfReach || IsObstructed(source, point, owner, target))
                {
                    diagnostic?.Reject(candidate, true, target, outOfReach ? "Missed" : "Blocked",
                        outOfReach ? "out of weapon reach" : "obstructed by geometry", Vector3.Distance(source, point));
                    continue;
                }

                Vector3 offset = Vector3.ProjectOnPlane(target.transform.position - owner.transform.position, Vector3.up);
                Vector3 segment = end - start;
                float fraction = Mathf.Clamp01(Vector3.Dot(candidate.bounds.center - start, segment) /
                    Mathf.Max(0.00001f, segment.sqrMagnitude));
                Vector3 contact = candidate.ClosestPoint(start + segment * fraction);
                targets.Add(target);
                var observation = diagnostic?.BeginContact(target, Vector3.Distance(source, contact));
                int multiplier = 1;
                if (owner.Faction == CombatFaction.Player && PsArsenal.Supports(owner.gameObject.scene.path) &&
                    owner.TryGetComponent<PlayerCombatController>(out _))
                    multiplier = legendarySweep ? 9 : PsArsenal.WeaponDamageMultiplier;
                int damage = swingDamage > 0 ? swingDamage : attack.Damage * multiplier;
                DamageResult result = target.Receive(new DamageRequest(owner, damage, contact, offset.normalized * attack.Knockback));
                observation?.Complete(result);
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
