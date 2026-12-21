using System.Collections.Generic;
using UnityEngine;

namespace ShadowArena.Combat
{
    public enum ShadowSkill { None, Slash, Step, Burst }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerCombatController))]
    public sealed class KaelShadowSkills : MonoBehaviour
    {
        [SerializeField] private Material effectMaterial;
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
        private readonly float[] available = new float[4];
        private Damageable owner;
        private CombatFeedback feedback;
        private LineRenderer wave;
        private LineRenderer sparks;
        private Vector3 stepDirection;
        private float stepRemaining;
        private float waveUntil;
        private float sparksUntil;
        private float resolveAt;
        private ShadowSkill pending;
        private int charge;

        public float CastRecovery { get; private set; }
        public int ChargeCount => charge;
        public int RequiredHits => requiredHits;
        public float Remaining(ShadowSkill skill) => Mathf.Max(0f, available[(int)skill] - Time.time);

        private void Awake()
        {
            owner = GetComponent<Damageable>();
            feedback = GetComponent<CombatFeedback>();
            wave = CreateEffect("Shadow arc", 0.10f);
            sparks = CreateEffect("Sword contact", 0.035f);
        }

        public bool TryCast(ShadowSkill skill)
        {
            if (skill == ShadowSkill.None || Remaining(skill) > 0f ||
                (skill == ShadowSkill.Burst && charge < requiredHits)) return false;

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
                    DrawArc(wave, transform.position + Vector3.up * 0.22f, stepDistance, 24f, color);
                    waveUntil = Time.time + 0.25f;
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
            return true;
        }

        public void Charge() => charge = Mathf.Min(requiredHits, charge + 1);

        public void Interrupt()
        {
            stepRemaining = 0f;
            pending = ShadowSkill.None;
        }

        public Vector3 StepMotion(float dt)
        {
            float slice = Mathf.Min(dt, stepRemaining);
            stepRemaining -= slice;
            return stepDirection * (stepDistance * slice / 0.22f);
        }

        public void Contact(Vector3 point, bool heavy)
        {
            var tint = heavy ? new Color(1f, 0.60f, 0.22f) : new Color(0.92f, 0.84f, 0.59f);
            sparks.startWidth = heavy ? 0.065f : 0.035f;
            sparks.endWidth = 0f;
            DrawArc(sparks, point, heavy ? .70f : .35f, 180f, tint);
            sparksUntil = Time.time + (heavy ? 0.24f : 0.15f);
        }

        private void Update()
        {
            if (wave.enabled && Time.time >= waveUntil) wave.enabled = false;
            if (sparks.enabled && Time.time >= sparksUntil) sparks.enabled = false;
            if (pending == ShadowSkill.None || Time.time < resolveAt) return;

            bool burst = pending == ShadowSkill.Burst;
            pending = ShadowSkill.None;
            float radius = burst ? burstRange : slashRange;
            DrawArc(wave, transform.position + Vector3.up * .6f, radius, burst ? 180f : 42f,
                burst ? new Color(0.84f, 0.32f, 1f) : new Color(0.52f, 0.37f, 1f));
            waveUntil = Time.time + 0.35f;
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

            for (int i = 0; i < count; i++)
            {
                if (!candidates[i].TryGetComponent(out Hurtbox box)) continue;
                var target = box.Target;
                if (target == null || hit.Contains(target) || !target.CanBeHitBy(owner)) continue;

                Vector3 direction = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up).normalized;
                Vector3 point = candidates[i].bounds.center;
                if ((!burst && Vector3.Dot(transform.forward, direction) < 0.74f) || Blocked(origin, point, target)) continue;
                hit.Add(target);
                feedback.ShowOutgoing(target, target.Receive(new DamageRequest(owner, damage, point, direction * (burst ? 3.1f : 1.5f))));
            }
        }

        private bool Blocked(Vector3 origin, Vector3 point, Damageable target)
        {
            Vector3 delta = point - origin;
            foreach (var item in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, obstructionLayers, QueryTriggerInteraction.Ignore))
                if (!item.collider.transform.IsChildOf(transform) && !item.collider.transform.IsChildOf(target.transform)) return true;
            return false;
        }

        private LineRenderer CreateEffect(string label, float width)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = effectMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = 25;
            line.widthMultiplier = width;
            line.enabled = false;
            return line;
        }

        private void DrawArc(LineRenderer line, Vector3 center, float range, float halfAngle, Color color)
        {
            line.startColor = line.endColor = color;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, i / (line.positionCount - 1f));
                line.SetPosition(i, center + Quaternion.AngleAxis(angle, Vector3.up) * transform.forward * range);
            }
            line.enabled = true;
        }
    }
}
