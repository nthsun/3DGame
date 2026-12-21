using ShadowArena.Presentation;
using System;
using ShadowArena.Combat;
using UnityEngine;

namespace ShadowArena.Enemy
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyMovement), typeof(EnemyDetection), typeof(EnemyCombat))]
    [RequireComponent(typeof(EnemyAnimator), typeof(EnemyHealth))]
    public sealed class EnemyController : MonoBehaviour
    {
        [SerializeField] private EnemyProfile profile;
        private readonly EnemyStateMachine machine = new();
        private EnemyMovement movement;
        private EnemyDetection detection;
        private EnemyCombat combat;
        private EnemyAnimator animationDriver;
        private EnemyHealth health;
        private Vector3 home;
        private Vector3 patrol;
        private Vector3 lastSeen;
        private Vector3 retreat;
        private Vector3 impulse;
        private float lastSeenTime;
        private float lastAttackSample;
        private float nextGuard;
        private float idleUntil;
        private int patrolSide = 1;
        private bool noticed;
        private bool circleDone;
        private bool counterRequested;
        private bool artifactPursuit;
        private Boss.AmbushClearance huntClearance;
        private UnityEngine.AI.NavMeshPath huntPath;
        private float nextHuntPath;

        internal void BeginArtifactPursuit()
        {
            artifactPursuit = true;
            var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
            var capsule = GetComponent<CapsuleCollider>();
            huntClearance = new Boss.AmbushClearance(Mathf.Max(agent.radius, capsule.radius),
                Mathf.Max(agent.height, capsule.center.y +
                    (capsule.direction == 1 ? capsule.height * .5f : capsule.radius)));
            huntPath = new UnityEngine.AI.NavMeshPath();
        }

        public EnemyState State => machine.State;
        internal EnemyTactic AudioTactic => profile.Tactic;
        public event Action<EnemyState> StateChanged;

        private void Awake()
        {
            movement = GetComponent<EnemyMovement>();
            detection = GetComponent<EnemyDetection>();
            combat = GetComponent<EnemyCombat>();
            animationDriver = GetComponent<EnemyAnimator>();
            health = GetComponent<EnemyHealth>();
            home = transform.position;
            idleUntil = Time.time + 0.7f;
        }

        private void OnEnable()
        {
            health.Impact += OnImpact;
            health.Died += Die;
        }

        private void OnDisable()
        {
            health.Impact -= OnImpact;
            health.Died -= Die;
        }

        private void Die() => Enter(EnemyState.Dead);

        private void Update()
        {
            if (LegendaryArtifactCinematic.Locks(gameObject.scene) || State == EnemyState.Dead) return;
            if (health.Dead)
            {
                Die();
                return;
            }
            if (!movement.OnSurface) return;
            float now = Time.time;
            float elapsed = machine.Elapsed(now);
            Vector3 target = detection.HasLivingTarget ? detection.Target.transform.position : lastSeen;
            bool insideLeash = artifactPursuit || (target - home).sqrMagnitude <= profile.ChaseRange * profile.ChaseRange;
            bool visible = artifactPursuit ? detection.ClearLine() :
                insideLeash && detection.CanSee(noticed ? profile.ChaseRange : profile.DetectionRange);
            if (artifactPursuit && detection.HasLivingTarget &&
                State is EnemyState.Idle or EnemyState.Patrol or EnemyState.Return or EnemyState.Search)
                Enter(EnemyState.Chase);
            if (visible)
            {
                lastSeen = target;
                lastSeenTime = now;
            }

            StepImpulse();
            switch (State)
            {
                case EnemyState.Idle:
                case EnemyState.Patrol:
                case EnemyState.Return:
                    Roam(visible, now, elapsed);
                    break;
                case EnemyState.Alert:
                    movement.Face(target, profile.TurnSpeed);
                    if (elapsed >= profile.AlertTime) Enter(visible ? EnemyState.Chase : EnemyState.Search);
                    break;
                case EnemyState.Chase:
                    Chase(target, visible, now);
                    break;
                case EnemyState.Circle:
                    Circle(target, visible, elapsed);
                    break;
                case EnemyState.Attack:
                    Attack(target, elapsed);
                    break;
                case EnemyState.Defend:
                    movement.Face(target, profile.TurnSpeed);
                    if (!visible) Enter(EnemyState.Search);
                    else if (elapsed >= profile.GuardTime || (counterRequested && elapsed >= 0.22f))
                        Enter(combat.InRange(profile.Attack) ? EnemyState.Attack : EnemyState.Chase);
                    break;
                case EnemyState.Hit:
                case EnemyState.Stagger:
                    if (elapsed >= (State == EnemyState.Hit ? profile.HitStun : profile.ParryStun))
                        Enter(visible ? EnemyState.Chase : EnemyState.Search);
                    break;
                case EnemyState.Retreat:
                    movement.Navigate(retreat, 0.16f, profile.ChaseSpeed);
                    movement.Face(target, profile.TurnSpeed);
                    if (elapsed >= profile.RetreatTime) Enter(visible ? EnemyState.Chase : EnemyState.Search);
                    break;
                case EnemyState.Search:
                    if (visible) Enter(EnemyState.Chase);
                    else if (!insideLeash || !detection.HasLivingTarget || now - lastSeenTime >= profile.Memory)
                        Enter(EnemyState.Return);
                    else MoveTo(lastSeen, 0.2f, profile.WalkSpeed);
                    break;
            }
            animationDriver.SetSpeed(Mathf.Clamp01(movement.Speed / profile.ChaseSpeed));
        }

        private void Roam(bool visible, float now, float elapsed)
        {
            if (visible)
            {
                Enter(EnemyState.Alert);
                return;
            }
            if (State == EnemyState.Return)
            {
                MoveTo(home, 0.15f, profile.WalkSpeed);
                if (Near(home, 0.32f) || elapsed > 10f) Enter(EnemyState.Idle);
            }
            else if (State == EnemyState.Patrol)
            {
                MoveTo(patrol, 0.15f, profile.WalkSpeed);
                if (Near(patrol, 0.3f) || elapsed > 3.5f) Enter(EnemyState.Idle);
            }
            else if (now >= idleUntil)
            {
                patrol = home + new Vector3(patrolSide * profile.PatrolRadius * 0.65f, 0f, profile.PatrolRadius);
                patrolSide *= -1;
                Enter(EnemyState.Patrol);
            }
        }

        private void Chase(Vector3 target, bool visible, float now)
        {
            if (!visible)
            {
                if (artifactPursuit && detection.HasLivingTarget) Hunt(target);
                else Enter(EnemyState.Search);
                return;
            }
            float extra = profile.Attack.LungeSpeed > 0f ? 0.55f : 0f;
            if (profile.Tactic == EnemyTactic.Flanker && !circleDone && Near(target, profile.CircleRadius + 0.4f))
            {
                Enter(EnemyState.Circle);
            }
            else if (profile.Tactic == EnemyTactic.Guard && now >= nextGuard && Near(target, profile.Attack.Range + 0.55f))
            {
                Enter(EnemyState.Defend);
            }
            else if (combat.InRange(profile.Attack, extra))
            {
                Enter(EnemyState.Attack);
            }
            else
            {
                if (artifactPursuit) Hunt(target);
                else MoveTo(target, profile.Attack.Range * 0.82f, profile.ChaseSpeed);
            }
        }

        private void Hunt(Vector3 target)
        {
            if (Time.time < nextHuntPath) return;
            nextHuntPath = Time.time + .4f;
            var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
            var filter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!UnityEngine.AI.NavMesh.SamplePosition(target, out var goal, .9f, filter)) return;
            if (huntClearance.CanFollow(transform.position, goal.position, filter, huntPath))
            {
                MoveTo(goal.position, profile.Attack.Range * .82f, profile.ChaseSpeed);
                return;
            }

            Vector3 side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(goal.position - transform.position, Vector3.up).normalized);
            for (int direction = -1; direction <= 1; direction += 2)
            {
                if (!UnityEngine.AI.NavMesh.SamplePosition(goal.position + side * (1.5f * direction),
                    out var flank, .65f, filter) || !huntClearance.CanFollow(transform.position, flank.position, filter, huntPath))
                    continue;
                MoveTo(flank.position, .25f, profile.ChaseSpeed);
                return;
            }

            movement.Stop();
        }

        private void Circle(Vector3 target, bool visible, float elapsed)
        {
            if (!visible)
            {
                Enter(EnemyState.Search);
                return;
            }
            Vector3 radial = Vector3.ProjectOnPlane(transform.position - target, Vector3.up).normalized;
            Vector3 tangent = Quaternion.AngleAxis(53f * patrolSide, Vector3.up) * radial;
            movement.Navigate(target + tangent * profile.CircleRadius, 0.15f, profile.ChaseSpeed);
            movement.Face(target, profile.TurnSpeed);
            if (elapsed >= profile.CircleTime)
            {
                circleDone = true;
                Enter(EnemyState.Chase);
            }
        }

        private void Attack(Vector3 target, float elapsed)
        {
            EnemyAttackDefinition definition = profile.Attack;
            if (elapsed <= definition.Windup)
            {
                movement.Face(target, profile.TurnSpeed);
                if (definition.LungeSpeed > 0f && elapsed >= definition.Windup * 0.65f && detection.ClearLine())
                    movement.Lunge(target, definition.LungeSpeed);
            }
            health.SetWarning(elapsed < definition.Windup);
            DamageOutcome result = combat.TryStrike(lastAttackSample, elapsed);
            lastAttackSample = elapsed;
            if (result == DamageOutcome.Parried)
            {
                impulse = Vector3.ProjectOnPlane(transform.position - target, Vector3.up).normalized * 2.7f;
                Enter(EnemyState.Stagger);
                return;
            }
            if (elapsed < definition.Duration) return;

            if (profile.Tactic == EnemyTactic.Skirmisher && detection.HasLivingTarget)
            {
                Vector3 away = Vector3.ProjectOnPlane(transform.position - target, Vector3.up).normalized;
                retreat = transform.position + away * profile.RetreatDistance;
                Enter(EnemyState.Retreat);
            }
            else
            {
                circleDone = false;
                Enter(detection.HasLivingTarget ? EnemyState.Chase : EnemyState.Return);
            }
        }

        private void MoveTo(Vector3 destination, float stop, float speed)
        {
            if (movement.Navigate(destination, stop, speed)) movement.FaceTravel(profile.TurnSpeed);
        }

        private bool Near(Vector3 point, float radius) =>
            Vector3.ProjectOnPlane(point - transform.position, Vector3.up).sqrMagnitude <= radius * radius;

        private void Enter(EnemyState state)
        {
            if (!machine.Enter(state, Time.time)) return;
            combat.SetGuard(state == EnemyState.Defend, profile.GuardReduction);
            health.SetWarning(state == EnemyState.Attack);
            if (state is EnemyState.Idle or EnemyState.Alert or EnemyState.Attack or EnemyState.Defend or EnemyState.Hit or EnemyState.Stagger)
                movement.Stop();
            if (state == EnemyState.Idle) idleUntil = Time.time + 0.85f;
            if (state == EnemyState.Alert) noticed = true;
            if (state == EnemyState.Return) { noticed = false; circleDone = false; }
            if (state == EnemyState.Defend)
            {
                counterRequested = false;
                nextGuard = Time.time + profile.GuardCooldown;
            }
            if (state == EnemyState.Attack)
            {
                combat.BeginAttack(profile.Attack);
                lastAttackSample = 0f;
            }
            if (state == EnemyState.Dead) movement.DisableAgent();
            animationDriver.Enter(state, profile.Attack.Duration);
            StateChanged?.Invoke(state);
        }

        private void StepImpulse()
        {
            Vector3 previous = impulse;
            impulse = Vector3.MoveTowards(impulse, Vector3.zero, 12f * Time.deltaTime);
            movement.Push((previous + impulse) * (0.5f * Time.deltaTime));
        }

        private void OnImpact(DamageResult result)
        {
            if (State == EnemyState.Dead) return;
            if (result.Outcome == DamageOutcome.Blocked)
            {
                counterRequested = true;
            }
            else if (result.Outcome == DamageOutcome.Hit)
            {
                if (result.Request.Source != null)
                {
                    noticed = true;
                    lastSeen = result.Request.Source.transform.position;
                    lastSeenTime = Time.time;
                }
                impulse = result.Request.Impulse;
                Enter(EnemyState.Hit);
            }
        }
    }
}
