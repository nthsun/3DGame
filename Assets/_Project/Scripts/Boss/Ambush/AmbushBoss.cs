using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Enemy;
using ShadowArena.Input;
using ShadowArena.Presentation;
using UnityEngine;
using UnityEngine.AI;

namespace ShadowArena.Boss
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyMovement), typeof(BossStrike), typeof(HealthSystem))]
    public sealed class AmbushBoss : MonoBehaviour, IDamageDefense
    {
        private enum State { Pursue, Attack, Recover, Retreat, Guard, Hit, Dead }

        private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        private static readonly int Blocking = Animator.StringToHash("Blocking");
        private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
        private static readonly int RunState = Animator.StringToHash("Base Layer.Run");
        private static readonly int HitState = Animator.StringToHash("Base Layer.Hit");
        private static readonly int DeathState = Animator.StringToHash("Base Layer.Death");

        [SerializeField] private Animator animator;
        [SerializeField] private CapsuleCollider body;
        [SerializeField] private BossAttackDefinition attack;
        [SerializeField] private Vector3 visibilitySize = new(1.7f, 1.9f, 1.7f);
        [SerializeField, Min(.1f)] private float walkSpeed = 1.65f;
        [SerializeField, Min(.1f)] private float runSpeed = 3.67f;
        [SerializeField, Min(.1f)] private float repathInterval = .45f;
        [SerializeField] private bool canGuard;
        [SerializeField, Range(.35f, 1.5f)] private float attackPlaybackSpeed = 1f;
        [SerializeField, Min(0f)] private float retreatDistance;
        [SerializeField] private EnemyHealth windupPresentation;

        internal Vector3 VisibilitySize => visibilitySize;
        internal string DisplayName => attack.DisplayName;

        private Damageable damageable;
        private HealthSystem health;
        private EnemyDetection detection;
        private EnemyMovement movement;
        private BossStrike strike;
        private NavMeshAgent agent;
        private AmbushClearance clearance;
        private NavMeshPath route;
        private State state;
        private float nextRoute, expires, lostSince = -1f, previousSample, nextGuard, nextFlinch;
        private float lastProgress;
        private Vector3 progressPosition;
        private Transform player;
        private PlayerCombatController playerCombat;
        private WebcamCombatControl webcam;
        private bool swingStarted;
        private BossAmbush director;
        private AbyssalArchmageEncounter finale;
        internal BossAttackDefinition DefaultAttack => attack;
        internal Animator PresentationAnimator => animator;
        internal void BindFinale(AbyssalArchmageEncounter encounter) => finale = encounter;

        private Camera gameplayCamera;
        private int pursuitLane;
        private int approachSide;
        private float offMeshSince = -1f;
        private float trafficSince = -1f;

        internal void ConfigurePursuit(BossAmbush owner, int lane, Camera camera)
        {
            director = owner;
            gameplayCamera = camera;
            pursuitLane = lane;
            agent.avoidancePriority = 48 + lane * 3;
            nextRoute = Time.time + .11f * lane;
        }


        private void Awake()
        {
            route = new NavMeshPath();
            damageable = GetComponent<Damageable>();
            health = GetComponent<HealthSystem>();
            detection = GetComponent<EnemyDetection>();
            movement = GetComponent<EnemyMovement>();
            strike = GetComponent<BossStrike>();
            agent = GetComponent<NavMeshAgent>();
            agent.updatePosition = false;
            agent.updateRotation = false;
            animator.applyRootMotion = false;
            clearance = new AmbushClearance(agent.radius, agent.height);
            progressPosition = transform.position;
            lastProgress = Time.time;
        }

        private void OnEnable()
        {
            health.Changed += CheckDeath;
            damageable.Resolved += OnDamage;
        }

        private void OnDisable()
        {
            health.Changed -= CheckDeath;
            damageable.Resolved -= OnDamage;
        }

        private void Update()
        {
            if (state == State.Dead || Time.timeScale <= 0f || finale != null && !finale.Fighting) return;
            if (detection.Target != null && player != detection.Target.transform)
            {
                player = detection.Target.transform;
                playerCombat = player.GetComponent<PlayerCombatController>();
                webcam = player.GetComponent<WebcamCombatControl>();
            }

            if (!detection.HasLivingTarget || playerCombat == null || !playerCombat.isActiveAndEnabled ||
                webcam != null && webcam.SettingsOpen || GameBootstrap.SceneNavigator.IsLoading ||
                LegendaryArtifactCinematic.Locks(gameObject.scene))
            {
                if (state != State.Pursue || movement.OnSurface && !agent.isStopped) ReturnToPursuit();
                lostSince = offMeshSince = trafficSince = -1f;
                return;
            }

            if (!movement.OnSurface)
            {
                WaitForRoute();
                return;
            }

            switch (state)
            {
                case State.Pursue:
                    Pursue();
                    break;
                case State.Attack:
                    if (finale == null) UpdateAttack();
                    else if (finale.UpdateCast(strike, animator, out bool parried))
                    {
                        if (parried) ReactToHit(.8f);
                        else ReturnToPursuit();
                    }
                    break;
                case State.Guard:
                    movement.Face(player.position, 300f);
                    if (Time.time >= expires) ReturnToPursuit();
                    break;
                default:
                    if (Time.time >= expires) ReturnToPursuit();
                    break;
            }
        }

        private void LateUpdate()
        {
            if (state is not (State.Pursue or State.Retreat) || !movement.OnSurface || agent.isStopped || Time.deltaTime <= 0f) return;
            Vector3 before = transform.position;
            Vector3 next = agent.nextPosition;
            if (director != null && director.HasBossTraffic(before, next, .04f, true))
            {
                agent.nextPosition = before;
                WaitInTraffic();
                return;
            }
            if (!clearance.CanStep(before, next))
            {
                agent.nextPosition = before;
                WaitForRoute();
                return;
            }

            transform.position = next;
            Vector3 step = Vector3.ProjectOnPlane(next - before, Vector3.up);
            if (step.sqrMagnitude > .000001f) movement.Face(before + step * 10f, 340f);
            float speed = step.magnitude / Time.deltaTime;
            bool running = speed > (walkSpeed + runSpeed) * .5f;
            animator.SetFloat(MoveSpeed, running ? 1f : speed > .08f ? .4f : 0f);
            AnimatorStateInfo animation = animator.GetCurrentAnimatorStateInfo(0);
            float stride = animation.fullPathHash == RunState ? runSpeed : walkSpeed;
            animator.speed = speed > .08f ? Mathf.Clamp(speed / stride, .65f, 1.2f) : 1f;

            if ((next - progressPosition).sqrMagnitude > .06f)
            {
                progressPosition = next;
                lastProgress = Time.time;
                trafficSince = -1f;
            }
            else if (Time.time - lastProgress > 1.5f && !agent.pathPending &&
                agent.remainingDistance > agent.stoppingDistance + .15f)
            {
                if (director != null && director.HasBossTraffic(before, before, .8f, false))
                    WaitInTraffic();
                else
                    WaitForRoute();
            }
        }

        private void Pursue()
        {
            Vector3 offset = player.position - transform.position;
            float horizontal = Vector3.ProjectOnPlane(offset, Vector3.up).magnitude;
            if (finale != null && finale.TryChooseCast(player, horizontal, detection.ClearLine()))
            {
                movement.Face(player.position, 400f);
                StopMotion();
                if (Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(offset, Vector3.up)) > 12f) return;
                state = State.Attack;
                finale.BeginCast(strike, animator);
                return;
            }
            if (finale == null && horizontal <= attack.EngageRange * .88f && detection.ClearLine() && Mathf.Abs(offset.y) <= attack.VerticalReach)
            {
                movement.Face(player.position, 400f);
                StopMotion();
                if (Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(offset, Vector3.up)) > 12f) return;
                lostSince = offMeshSince = trafficSince = -1f;
                if (canGuard && swingStarted && Time.time >= nextGuard)
                {
                    state = State.Guard;
                    expires = Time.time + .7f;
                    nextGuard = Time.time + 5f;
                    animator.SetBool(Blocking, true);
                }
                else
                {
                    state = State.Attack;
                    swingStarted = true;
                    previousSample = 0f;
                    animator.speed = attackPlaybackSpeed;
                    expires = Time.time + attack.Clip.length / attackPlaybackSpeed + .25f;
                    animator.CrossFadeInFixedTime(attack.AnimationState, .09f, 0);
                    strike.StartAttack(attack);
                    windupPresentation?.SetWarning(true);
                }
                return;
            }

            if (Time.time < nextRoute) return;
            nextRoute = Time.time + repathInterval;
            var filter = NavigationFilter;
            if (!NavMesh.SamplePosition(player.position, out NavMeshHit goal, .9f, filter))
            {
                if (offMeshSince < 0f) offMeshSince = Time.time;
                // A jump or a brief missed projection leaves the last validated route intact.
                if (Time.time - offMeshSince >= .9f) StopMotion();
                lostSince = -1f;
                return;
            }

            offMeshSince = -1f;
            float speed = horizontal > 4f ? runSpeed : walkSpeed;
            float stop = detection.ClearLine() ? attack.Range * .7f : body.radius;

            bool useFlank = director != null && (trafficSince >= 0f || pursuitLane != 0 && horizontal < 8f &&
                director.HasBossTraffic(transform.position, goal.position, 3f, false));
            if ((useFlank && TryApproach(goal.position, filter, speed)) ||
                (clearance.CanFollow(transform.position, goal.position, filter, route) &&
                    Navigate(goal.position, stop, speed)) ||
                (!useFlank && (director != null || finale != null) && TryApproach(goal.position, filter, speed)))
            {
                if (lostSince >= 0f)
                {
                    lastProgress = Time.time;
                    lostSince = -1f;
                }
                if (trafficSince >= 0f && Time.time - lastProgress > 1.5f)
                {
                    progressPosition = transform.position;
                    lastProgress = Time.time;
                }
                return;
            }

            // Body traffic does not decide route validity. If even alternate paths
            // fail the environment capsule checks, the existing recovery can run.
            WaitForRoute();
        }

        private bool Navigate(Vector3 goal, float stop, float speed) =>
            movement.Navigate(goal, stop, speed) &&
            (agent.pathPending || agent.pathStatus == NavMeshPathStatus.PathComplete);

        private bool TryApproach(Vector3 goal, NavMeshQueryFilter filter, float speed)
        {
            Vector3 fromTarget = Vector3.ProjectOnPlane(transform.position - goal, Vector3.up).normalized;
            if (fromTarget.sqrMagnitude < .001f) fromTarget = -player.forward;
            float distance = Mathf.Clamp(attack.EngageRange * .62f, agent.radius + .35f, 2.8f);
            int side = approachSide != 0 ? approachSide : pursuitLane == 2 ? -1 : 1;
            for (int i = 0; i < 4; i++)
            {
                int direction = i % 2 == 0 ? side : -side;
                float angle = i < 2 ? 55f : 110f;
                Vector3 offset = Quaternion.AngleAxis(direction * angle, Vector3.up) * fromTarget * distance;
                if (!NavMesh.SamplePosition(goal + offset, out NavMeshHit flank, .65f, filter) ||
                    director != null && director.HasBossTraffic(transform.position, flank.position, .12f, false) ||
                    !clearance.CanFollow(transform.position, flank.position, filter, route) ||
                    !Navigate(flank.position, .12f, speed)) continue;
                approachSide = direction;
                return true;
            }

            return false;
        }

        private void WaitInTraffic()
        {
            if (trafficSince < 0f) trafficSince = Time.time;
            StopMotion();
            if (state == State.Retreat) ReturnToPursuit();
        }

        private void WaitForRoute()
        {
            StopMotion();
            if (lostSince < 0f) lostSince = Time.time;
            if (Time.time - lostSince < 8f ||
                AmbushClearance.CanBeSeen(gameplayCamera != null ? gameplayCamera : Camera.main, transform.position, visibilitySize))
                return;
            if (finale != null) finale.RecoverLiving();
            else if (director != null) director.RecoverLiving(this);
            else Destroy(gameObject);
        }

        private void UpdateAttack()
        {
            AnimatorStateInfo current = animator.IsInTransition(0)
                ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            if (current.fullPathHash == attack.AnimationState)
            {
                float sample = Mathf.Clamp01(current.normalizedTime) * attack.Clip.length;
                windupPresentation?.SetWarning(sample < attack.Windup);
                if (attack.LungeSpeed > 0f && sample >= attack.Windup * .62f && sample < attack.Windup && detection.ClearLine())
                    StepPounce();
                if (strike.Sample(previousSample, sample) == DamageOutcome.Parried)
                {
                    ReactToHit(.8f);
                    return;
                }
                previousSample = sample;
            }
            if (Time.time < expires && previousSample < attack.Clip.length * .98f) return;
            strike.Cancel();
            windupPresentation?.SetWarning(false);
            animator.speed = 1f;
            state = State.Recover;
            expires = Time.time + attack.Recovery;
            if (retreatDistance > 0f) TryRetreat();
        }

        private NavMeshQueryFilter NavigationFilter =>
            new() { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };

        private void StepPounce()
        {
            Vector3 displacement = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
            float advance = Mathf.Min(attack.LungeSpeed * Time.deltaTime,
                Mathf.Max(0f, displacement.magnitude - body.radius - .55f));
            if (advance <= 0f || !movement.OnSurface) return;
            Vector3 start = transform.position;
            Vector3 destination = start + displacement.normalized * advance;
            if (NavMesh.Raycast(start, destination, out _, NavigationFilter) ||
                !NavMesh.SamplePosition(destination, out NavMeshHit point, .18f, NavigationFilter) ||
                !clearance.CanStep(start, point.position) ||
                director != null && director.HasBossTraffic(start, point.position, .04f, true)) return;
            transform.position = point.position;
            agent.nextPosition = point.position;
        }

        private void TryRetreat()
        {
            Vector3 away = Vector3.ProjectOnPlane(transform.position - player.position, Vector3.up).normalized;
            if (away.sqrMagnitude < .001f || !movement.OnSurface) return;
            Vector3 desired = transform.position + away * retreatDistance;
            if (!NavMesh.SamplePosition(desired, out NavMeshHit point, .6f, NavigationFilter) ||
                !clearance.CanFollow(transform.position, point.position, NavigationFilter, route) ||
                !movement.Navigate(point.position, .2f, runSpeed)) return;
            state = State.Retreat;
            progressPosition = transform.position;
            lastProgress = Time.time;
        }

        private void StopMotion()
        {
            movement.Stop();
            animator.SetFloat(MoveSpeed, 0f);
            animator.speed = 1f;
        }

        private void ReturnToPursuit()
        {
            strike.Cancel();
            windupPresentation?.SetWarning(false);
            StopMotion();
            animator.SetBool(Blocking, false);
            animator.CrossFadeInFixedTime(IdleState, .1f, 0);
            state = State.Pursue;
            nextRoute = Time.time + .11f * pursuitLane;
            lostSince = offMeshSince = trafficSince = -1f;
            lastProgress = Time.time;
        }

        private void OnDamage(DamageResult hit)
        {
            if (hit.Outcome == DamageOutcome.Hit && Time.time >= nextFlinch && (finale == null || state != State.Attack)) ReactToHit(.43f);
        }

        private void ReactToHit(float duration)
        {
            strike.Cancel();
            windupPresentation?.SetWarning(false);
            StopMotion();
            animator.SetBool(Blocking, false);
            animator.CrossFadeInFixedTime(HitState, .07f, 0);
            state = State.Hit;
            expires = Time.time + duration;
            nextFlinch = Time.time + .85f;
        }

        private void CheckDeath()
        {
            if (health.IsAlive || state == State.Dead) return;
            state = State.Dead;
            strike.Cancel();
            finale?.CancelCast();
            windupPresentation?.SetWarning(false);
            movement.DisableAgent();
            body.enabled = false;
            animator.SetBool(Blocking, false);
            animator.SetFloat(MoveSpeed, 0f);
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(DeathState, .1f, 0);
            Destroy(gameObject, 2.5f);
        }

        public DamageOutcome Defend(DamageRequest request, ref int damage)
        {
            Vector3 direction = Vector3.ProjectOnPlane(request.Source.transform.position - transform.position, Vector3.up);
            if (state != State.Guard || Vector3.Dot(transform.forward, direction.normalized) < .35f)
                return DamageOutcome.Hit;
            damage = Mathf.Max(1, Mathf.RoundToInt(damage * .55f));
            return DamageOutcome.Blocked;
        }
    }
}
