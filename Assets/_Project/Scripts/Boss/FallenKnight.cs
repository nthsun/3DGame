using System;
using ShadowArena.Combat;
using ShadowArena.Enemy;
using UnityEngine;

namespace ShadowArena.Boss
{
    public enum FallenKnightState
    {
        Idle, Patrol, Alert, Chase, Guard, Attack, Recovery, Transition, Stagger, DefeatedKael, Dead
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(BossStrike), typeof(EnemyHealth), typeof(EnemyMovement))]
    [RequireComponent(typeof(BossPresentation))]
    public sealed class FallenKnight : MonoBehaviour, IDamageDefense
    {
        [Header("Attacks")]
        [SerializeField] private BossAttackDefinition sweep;
        [SerializeField] private BossAttackDefinition cleave;
        [SerializeField] private BossAttackDefinition rush;
        [SerializeField] private BossAttackDefinition shadowPulse;
        [Header("Encounter")]
        [SerializeField] private Transform lockOnFocus;
        [SerializeField, Min(0.1f)] private float detectionRange = 10f;
        [SerializeField, Min(0f)] private float patrolRadius = 2.4f;
        [SerializeField, Min(0.1f)] private float introDuration = 1.15f;
        [SerializeField, Min(0.1f)] private float patrolSpeed = 1.25f;
        [SerializeField, Min(0.1f)] private float guardianSpeed = 2.7f;
        [SerializeField, Min(0.1f)] private float corruptedSpeed = 4.35f;
        [SerializeField, Min(0.1f)] private float turnSpeed = 480f;
        [Header("Defense and phases")]
        [SerializeField, Range(0f, 1f)] private float guardReduction = 0.55f;
        [SerializeField, Min(0.1f)] private float guardDuration = 0.8f;
        [SerializeField, Min(0.1f)] private float parryStagger = 1.35f;
        [SerializeField, Min(0f)] private float hitKnockbackScale = 0.22f;
        [SerializeField, Range(0.05f, 0.95f)] private float corruptionThreshold = 0.5f;
        [SerializeField, Min(0.2f)] private float transitionDuration = 1.6f;
        [SerializeField, Min(0.25f)] private float pulsePreparationRange = 4.5f;

        private EnemyHealth healthFeedback;
        private EnemyDetection detection;
        private EnemyMovement movement;
        private BossStrike strike;
        private BossPresentation presentation;
        private BossAttackDefinition attack;
        private BossAttackDefinition followUp;
        private BossAttackDefinition next;
        private Vector3 home;
        private Vector3 patrolPoint;
        private Vector3 impulse;
        private float enteredAt;
        private float lastSample;
        private float recovery;
        private int pattern;
        private int patrolSide = 1;
        private bool counter;
        private bool guardAfterSequence;

        public FallenKnightState State { get; private set; }
        public int Phase { get; private set; } = 1;
        public BossAttackDefinition CurrentAttack => attack;
        public HealthSystem Health { get; private set; }
        public Transform LockOnFocus => lockOnFocus != null ? lockOnFocus : transform;
        public event Action<FallenKnightState> StateChanged;
        public event Action<int> PhaseChanged;

        private void Awake()
        {
            movement = GetComponent<EnemyMovement>();
            detection = GetComponent<EnemyDetection>();
            healthFeedback = GetComponent<EnemyHealth>();
            presentation = GetComponent<BossPresentation>();
            strike = GetComponent<BossStrike>();
            Health = GetComponent<HealthSystem>();
            home = transform.position;
            enteredAt = Time.time;
        }

        private void OnEnable() => healthFeedback.Impact += OnImpact;
        private void OnDisable() => healthFeedback.Impact -= OnImpact;

        private void Update()
        {
            if (!movement.OnSurface || State is FallenKnightState.Dead or FallenKnightState.DefeatedKael) return;
            float elapsed = Time.time - enteredAt;
            bool livingTarget = detection.HasLivingTarget;
            Vector3 target = livingTarget ? detection.Target.transform.position : home;
            if (!livingTarget && State is not (FallenKnightState.Idle or FallenKnightState.Patrol))
            {
                Halt();
                return;
            }

            StepImpulse();
            switch (State)
            {
                case FallenKnightState.Idle:
                case FallenKnightState.Patrol:
                    Roam(elapsed);
                    break;
                case FallenKnightState.Alert:
                    movement.Face(target, turnSpeed);
                    if (elapsed >= introDuration) Enter(FallenKnightState.Chase);
                    break;
                case FallenKnightState.Chase:
                    Chase(target);
                    break;
                case FallenKnightState.Guard:
                    movement.Face(target, turnSpeed);
                    if (elapsed >= guardDuration || (counter && elapsed >= 0.23f))
                    {
                        next = sweep;
                        Enter(FallenKnightState.Chase);
                    }
                    break;
                case FallenKnightState.Attack:
                    ExecuteAttack(elapsed, target);
                    break;
                case FallenKnightState.Recovery:
                    if (elapsed >= recovery)
                    {
                        attack = null;
                        if (followUp != null)
                        {
                            next = followUp;
                            followUp = null;
                            Enter(FallenKnightState.Chase);
                        }
                        else if (guardAfterSequence) Enter(FallenKnightState.Guard);
                        else Enter(FallenKnightState.Chase);
                    }
                    break;
                case FallenKnightState.Transition:
                    if (elapsed >= transitionDuration) Enter(FallenKnightState.Chase);
                    break;
                case FallenKnightState.Stagger:
                    if (elapsed >= parryStagger) Enter(FallenKnightState.Chase);
                    break;
            }

            presentation.SetSpeed(Mathf.Clamp01(movement.Speed / (Phase == 1 ? guardianSpeed : corruptedSpeed)));
        }

        private void Roam(float elapsed)
        {
            if (detection.CanSee(detectionRange))
            {
                Enter(FallenKnightState.Alert);
                return;
            }
            if (State == FallenKnightState.Idle && elapsed >= 1f)
            {
                patrolPoint = home + new Vector3(patrolRadius * patrolSide, 0f, 0.6f);
                patrolSide *= -1;
                Enter(FallenKnightState.Patrol);
            }
            else if (State == FallenKnightState.Patrol)
            {
                if (Near(patrolPoint, 0.28f) || elapsed >= 4f) Enter(FallenKnightState.Idle);
                else Navigate(patrolPoint, 0.16f, patrolSpeed);
            }
        }

        private void Chase(Vector3 target)
        {
            if (next == null)
            {
                bool opener = pattern++ % 2 == 0;
                if (Phase == 1)
                {
                    next = opener ? sweep : cleave;
                    followUp = opener ? cleave : null;
                    guardAfterSequence = opener;
                }
                else
                {
                    next = opener ? shadowPulse : rush;
                    followUp = opener ? null : shadowPulse;
                }
            }

            float engage = next == shadowPulse
                ? Mathf.Min(pulsePreparationRange, next.EngageRange)
                : next.EngageRange;
            if (Near(target, engage) && detection.ClearLine())
            {
                movement.Face(target, turnSpeed);
                if (Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(target - transform.position, Vector3.up)) <= 18f)
                    BeginAttack(next);
                else movement.Stop();
            }
            else Navigate(target, Mathf.Max(0.9f, engage * 0.76f), Phase == 1 ? guardianSpeed : corruptedSpeed);
        }

        private void BeginAttack(BossAttackDefinition definition)
        {
            attack = definition;
            next = null;
            lastSample = 0f;
            strike.StartAttack(definition);
            Enter(FallenKnightState.Attack);
        }

        private void ExecuteAttack(float elapsed, Vector3 target)
        {
            if (elapsed < attack.Windup * 0.62f) movement.Face(target, turnSpeed);
            Vector3 direction = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            if (attack.LungeSpeed > 0f && elapsed >= attack.Windup * 0.62f && elapsed <= attack.Windup &&
                Vector3.Angle(transform.forward, direction) < 30f && detection.ClearLine())
                movement.Lunge(target, attack.LungeSpeed);

            healthFeedback.SetWarning(elapsed < attack.Windup);
            if (lastSample < attack.Windup && elapsed >= attack.Windup) presentation.FlashImpact(attack.WarningColor);
            if (elapsed >= attack.HitEnd) presentation.HideTell();
            var result = strike.Sample(lastSample, elapsed);
            if (State != FallenKnightState.Attack) return;
            lastSample = elapsed;
            if (result == DamageOutcome.Parried)
            {
                impulse = -transform.forward * 2.4f;
                Enter(FallenKnightState.Stagger);
            }
            else if (elapsed >= attack.HitEnd)
            {
                recovery = attack.Recovery * (Phase == 2 ? 0.72f : 1f);
                Enter(FallenKnightState.Recovery);
            }
        }

        private void Navigate(Vector3 target, float stop, float speed)
        {
            if (movement.Navigate(target, stop, speed)) movement.FaceTravel(turnSpeed);
        }

        private bool Near(Vector3 point, float radius) =>
            Vector3.ProjectOnPlane(point - transform.position, Vector3.up).sqrMagnitude <= radius * radius;

        private void StepImpulse()
        {
            Vector3 before = impulse;
            impulse = Vector3.MoveTowards(impulse, Vector3.zero, 15f * Time.deltaTime);
            movement.Push((before + impulse) * (0.5f * Time.deltaTime));
        }

        public DamageOutcome Defend(DamageRequest request, ref int damage)
        {
            if (State == FallenKnightState.Transition)
            {
                damage = 0;
                return DamageOutcome.Blocked;
            }
            Vector3 direction = Vector3.ProjectOnPlane(request.Source.transform.position - transform.position, Vector3.up);
            if (State != FallenKnightState.Guard || Vector3.Angle(transform.forward, direction) > 66f) return DamageOutcome.Hit;
            damage = Mathf.Max(1, Mathf.RoundToInt(damage * (1f - guardReduction)));
            counter = true;
            return DamageOutcome.Blocked;
        }

        private void OnImpact(DamageResult result)
        {
            if (result.Outcome == DamageOutcome.Killed)
            {
                Enter(FallenKnightState.Dead);
                return;
            }
            if (State is FallenKnightState.Dead or FallenKnightState.DefeatedKael) return;
            if (Phase == 1 && Health.Current <= Health.Maximum * corruptionThreshold)
            {
                Phase = 2;
                pattern = 0;
                Enter(FallenKnightState.Transition);
                PhaseChanged?.Invoke(Phase);
            }
            else if (result.Outcome == DamageOutcome.Hit && State is not (FallenKnightState.Attack or FallenKnightState.Transition))
            {
                impulse = result.Request.Impulse * hitKnockbackScale;
                if (State is FallenKnightState.Idle or FallenKnightState.Patrol) Enter(FallenKnightState.Alert);
            }
        }

        public void Halt()
        {
            if (State != FallenKnightState.Dead) Enter(FallenKnightState.DefeatedKael);
        }

        private void Enter(FallenKnightState state)
        {
            if (State == state) return;
            State = state;
            enteredAt = Time.time;
            if (state is not (FallenKnightState.Patrol or FallenKnightState.Chase)) movement.Stop();
            if (state != FallenKnightState.Attack)
            {
                strike.Cancel();
                healthFeedback.SetWarning(false);
            }
            if (state is FallenKnightState.Stagger or FallenKnightState.Transition or FallenKnightState.Dead or FallenKnightState.DefeatedKael)
            {
                attack = followUp = next = null;
                guardAfterSequence = false;
            }
            if (state == FallenKnightState.Guard)
            {
                counter = false;
                guardAfterSequence = false;
            }
            if (state == FallenKnightState.Dead) movement.DisableAgent();

            if (state == FallenKnightState.Attack)
            {
                presentation.BeginAttack(attack);
                healthFeedback.SetWarning(true);
            }
            else if (state != FallenKnightState.Recovery)
            {
                presentation.ShowState(state);
                if (state == FallenKnightState.Transition) presentation.Corrupt(shadowPulse.Range);
            }
            StateChanged?.Invoke(state);
        }
    }
}
