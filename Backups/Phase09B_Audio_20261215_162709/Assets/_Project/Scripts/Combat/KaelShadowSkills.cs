using System.Collections.Generic;
using UnityEngine;
using ShadowArena.Diagnostics;

namespace ShadowArena.Combat
{
    public enum ShadowSkill { None, Slash, Step, Burst }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerCombatController))]
    public sealed class KaelShadowSkills : MonoBehaviour
    {
        [SerializeField, Min(1)] private int slashDamage = 35;
        [SerializeField, Min(1)] private int burstDamage = 68;
        [SerializeField, Min(1)] private int requiredHits = 3;
        [SerializeField, Min(0.1f)] private float slashRange = 5.1f;
        [SerializeField, Min(0.1f)] private float burstRange = 4.6f;
        [SerializeField, Min(0.1f)] private float stepDistance = 3.1f;
        [SerializeField, Min(0.1f)] private float slashCooldown = 5f;
        [SerializeField, Min(0.1f)] private float stepCooldown = 4f;
        [SerializeField, Min(0.1f)] private float burstCooldown = 12f;
        [SerializeField, Min(0.1f)] private float slashWindup = 0.18f;
        [SerializeField, Min(0.1f)] private float burstWindup = 0.32f;
        [SerializeField] private LayerMask obstructionLayers = ~0;
        private readonly HashSet<Damageable> hit = new();
        private readonly Collider[] overlaps = new Collider[40];
        private readonly RaycastHit[] groundHits = new RaycastHit[12];
        private readonly float[] available = new float[4];
        private Damageable owner;
        private CombatFeedback feedback;
        private CharacterController body;
        private KaelCombatEffects effects;
        private Vector3 stepDirection;
        private float stepRemaining;
        private float resolveAt;
        private ShadowSkill pending;
        private int charge;
        private RuntimeDiagnostics.AttackTrace diagnostic;

        public float CastRecovery { get; private set; }
        public int ChargeCount => charge;
        public int RequiredHits => requiredHits;
        internal bool HasPendingStrike => pending != ShadowSkill.None;
        public float Remaining(ShadowSkill skill) => Mathf.Max(0f, available[(int)skill] - Time.time);

        private void Awake()
        {
            owner = GetComponent<Damageable>();
            feedback = GetComponent<CombatFeedback>();
            body = GetComponent<CharacterController>();
            effects = GetComponent<KaelCombatEffects>();
        }

        public bool TryCast(ShadowSkill skill)
        {
            if (skill == ShadowSkill.None || Remaining(skill) > 0f ||
                (skill == ShadowSkill.Burst && charge < requiredHits)) return false;

            if (RuntimeDiagnostics.IsEnabled(owner))
            {
                diagnostic?.Finish("Replaced by another skill");
                diagnostic = RuntimeDiagnostics.Begin(owner, "Skill", $"Shadow {skill}");
                if (skill == ShadowSkill.Step)
                {
                    diagnostic?.Finish("Movement skill; no damage hitbox");
                    diagnostic = null;
                }
            }
            var color = new Color(0.71f, 0.45f, 1f);
            switch (skill)
            {
                case ShadowSkill.Slash:
                    available[(int)skill] = Time.time + slashCooldown;
                    CastRecovery = slashWindup + 0.39f;
                    resolveAt = Time.time + slashWindup;
                    pending = skill;
                    feedback.Show("Shadow Slash", color);
                    break;
                case ShadowSkill.Step:
                    available[(int)skill] = Time.time + stepCooldown;
                    CastRecovery = 0.28f;
                    stepRemaining = 0.22f;
                    stepDirection = transform.forward;
                    feedback.Show("Shadow Step", color);
                    break;
                case ShadowSkill.Burst:
                    available[(int)skill] = Time.time + burstCooldown;
                    CastRecovery = burstWindup + 0.51f;
                    resolveAt = Time.time + burstWindup;
                    pending = skill;
                    charge = 0;
                    feedback.Show("Shadow Burst", color);
                    break;
            }
            effects?.SkillStarted(skill, skill == ShadowSkill.Burst ? burstWindup : slashWindup);
            return true;
        }

        public void Charge() => charge = Mathf.Min(requiredHits, charge + 1);

        public void Interrupt()
        {
            diagnostic?.Finish("Skill interrupted");
            diagnostic = null;
            if (stepRemaining > 0f) effects?.FinishStep();
            stepRemaining = 0f;
            pending = ShadowSkill.None;
            effects?.InterruptSkill();
        }

        public Vector3 StepMotion(float dt)
        {
            if (stepRemaining <= 0f) return Vector3.zero;
            float slice = Mathf.Min(dt, stepRemaining);
            Vector3 movement = stepDirection * (stepDistance * slice / 0.22f);
            int probes = Mathf.Max(1, Mathf.CeilToInt(movement.magnitude / .18f));
            for (int i = 1; i <= probes; i++)
            {
                if (ValidStepFloor(transform.position + movement * ((float)i / probes))) continue;
                stepRemaining = 0f;
                effects?.FinishStep();
                return movement * ((float)(i - 1) / probes);
            }
            stepRemaining -= slice;
            if (stepRemaining <= 0f) effects?.FinishStep();
            return movement;
        }

        private bool ValidStepFloor(Vector3 next)
        {
            Vector3 probe = next + Vector3.up * (body.stepOffset + .14f);
            int count = Physics.RaycastNonAlloc(probe, Vector3.down, groundHits, body.stepOffset + .71f,
                obstructionLayers, QueryTriggerInteraction.Ignore);
            float closest = float.PositiveInfinity;
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (hit.distance >= closest || hit.collider.transform.IsChildOf(transform)) continue;
                closest = hit.distance;
                normal = hit.normal;
            }
            return Vector3.Dot(normal, Vector3.up) >= Mathf.Cos(body.slopeLimit * Mathf.Deg2Rad);
        }

        private void Update()
        {
            if (pending == ShadowSkill.None || Time.time < resolveAt) return;
            bool burst = pending == ShadowSkill.Burst;
            pending = ShadowSkill.None;
            float radius = burst ? burstRange : slashRange;
            effects?.SkillReleased(burst, radius);
            Strike(radius, burst ? burstDamage : slashDamage, burst);
        }

        private void Strike(float range, int damage, bool burst)
        {
            hit.Clear();
            Vector3 origin = transform.position + Vector3.up * 0.95f;
            int count = Physics.OverlapSphereNonAlloc(origin, range, overlaps, ~0, QueryTriggerInteraction.Collide);
            var candidates = overlaps;
            if (count == overlaps.Length)
            {
                candidates = Physics.OverlapSphere(origin, range, ~0, QueryTriggerInteraction.Collide);
                count = candidates.Length;
            }

            diagnostic?.ShapeQuery(count);
            for (int i = 0; i < count; i++)
            {
                var candidate = candidates[i];
                if (!candidate.TryGetComponent(out Hurtbox box))
                {
                    diagnostic?.Reject(candidate, false, null, "Ignored", "collider has no Hurtbox", -1f);
                    continue;
                }
                var target = box.Target;
                if (target == null || hit.Contains(target) || !target.CanBeHitBy(owner))
                {
                    diagnostic?.RejectInvalid(candidate, target, target != null && hit.Contains(target));
                    continue;
                }

                Vector3 direction = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up).normalized;
                Vector3 point = candidate.bounds.center;
                bool outsideCone = !burst && Vector3.Dot(transform.forward, direction) < 0.74f;
                if (outsideCone || Blocked(origin, point, target))
                {
                    diagnostic?.Reject(candidate, true, target, outsideCone ? "Missed" : "Blocked",
                        outsideCone ? "outside skill cone" : "obstructed by geometry", Vector3.Distance(origin, point));
                    continue;
                }
                hit.Add(target);
                var observation = diagnostic?.BeginContact(target, Vector3.Distance(origin, point));
                DamageResult result = target.Receive(new DamageRequest(owner, damage, point, direction * (burst ? 3.1f : 1.5f)));
                observation?.Complete(result);
                feedback.ShowOutgoing(target, result);
                effects?.SkillHit(result);
            }
            diagnostic?.Finish("Skill resolved");
            diagnostic = null;
        }

        private bool Blocked(Vector3 origin, Vector3 point, Damageable target)
        {
            Vector3 delta = point - origin;
            foreach (var item in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, obstructionLayers, QueryTriggerInteraction.Ignore))
                if (!item.collider.transform.IsChildOf(transform) && !item.collider.transform.IsChildOf(target.transform)) return true;
            return false;
        }
    }
}
