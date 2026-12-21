using ShadowArena.Presentation;
using System;
using ShadowArena.Character;
using ShadowArena.Input;
using ShadowArena.PSGameplay;
using UnityEngine;

namespace ShadowArena.Combat
{
    [DefaultExecutionOrder(-25)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CombatInputHandler), typeof(Damageable), typeof(CombatFeedback))]
    [RequireComponent(typeof(KaelMotor))]
    public sealed class PlayerCombatController : MonoBehaviour, IDamageDefense
    {
        public const string AttackSpeedParameter = "AttackPlaybackSpeed";
        public const string GuardPoseParameter = "GuardPose";
        private static readonly int AttackSpeedId = Animator.StringToHash(AttackSpeedParameter);
        private static readonly int LocomotionSpeedId = Animator.StringToHash(KaelMotor.LocomotionParameter);
        private static readonly int GuardPoseId = Animator.StringToHash(GuardPoseParameter);
        private static readonly int LocomotionId = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int AirborneId = Animator.StringToHash("Base Layer.Airborne");
        private static readonly int BlockId = Animator.StringToHash("Base Layer.Block");
        private static readonly int HitId = Animator.StringToHash("Base Layer.Hit");
        private static readonly int DeathId = Animator.StringToHash("Base Layer.Death");
        private const float BlendTime = 0.07f;

        [SerializeField] private Animator animator;
        [SerializeField] private SwordHitbox sword;
        [SerializeField] private CombatTuning tuning;
        [SerializeField] private AttackDefinition[] lightCombo;
        [SerializeField] private AttackDefinition heavyAttack;
        [Header("Continuous attacks")]
        [SerializeField] private bool continuousAttacks;
        [SerializeField, Min(0f)] private float lightAttackInterval = .60f;
        [SerializeField, Range(0f, .25f)] private float comboBufferWindow = .12f;
        [SerializeField, Min(0f)] private float comboRecovery = .27f;
        [SerializeField, Min(0f)] private float heavyRepeatInterval = 1.55f;
        [SerializeField] private bool defensePreventsCombo = true;
        [SerializeField, Range(0f, .2f)] private float attackEntryBlend = .09f;
        [SerializeField, Range(0f, .2f)] private float comboLinkBlend = .10f;
        [SerializeField, Range(0f, .2f)] private float attackExitBlend = .11f;

        private CombatInputHandler input;
        private Damageable owner;
        private CombatFeedback feedback;
        private Action<Damageable, DamageResult> reportOutgoing;
        private KaelMotor motor;
        private KaelShadowSkills skills;
        private KaelCombatEffects effects;
        private System.Action<RaycastHit> reportSurface;
        private PsArsenal ps;
        private PsArsenal.Cast psPending;
        private PsArsenal.Cast recoveringCast;
        private float psRelease;
        private int psSourceVersion;
        private bool chargedThisSwing;
        private float skillRecoveryUntil;
        private AttackDefinition attack;
        private int comboIndex = -1;
        private bool comboQueued;
        private HandGesture queuedLightGesture;
        private HandGesture queuedHeavyGesture;
        private float heavyBufferedUntil;
        private int inputVersion;
        private float attackStart;
        private float lastSample;
        private float nextAttackTime;
        private float stunUntil;
        private float parryUntil;
        private float nextParryTime;
        private bool canParry;
        private float invulnerableFrom;
        private float invulnerableUntil;
        private Vector3 impulse;

        public CombatState State { get; private set; }
        public int ComboStep => comboIndex + 1;
        internal bool IsSwordSwing => attack != null;
        private bool EnhancedSwordPresentation => effects != null && effects.isActiveAndEnabled &&
            PsArsenal.Supports(gameObject.scene.path);
        public float ParryCooldownRemaining => Mathf.Max(0f, nextParryTime - Time.time);
        public bool CanDodge => State is CombatState.Ready or CombatState.Blocking;
        public bool CanJump => State == CombatState.Ready;
        public bool CanTurn => State is CombatState.Ready or CombatState.Blocking;
        public float MovementMultiplier => State switch
        {
            CombatState.Blocking => tuning.BlockMovement,
            CombatState.Attacking => attack?.MovementMultiplier ?? 0f,
            CombatState.HitStun or CombatState.Dead => 0f,
            _ => 1f
        };

        private void Awake()
        {
            input = GetComponent<CombatInputHandler>();
            owner = GetComponent<Damageable>();
            feedback = GetComponent<CombatFeedback>();
            reportOutgoing = OnSwordContact;
            skills = GetComponent<KaelShadowSkills>();
            effects = GetComponent<KaelCombatEffects>();
            if (effects != null) reportSurface = effects.SwordSurface;
            motor = GetComponent<KaelMotor>();
            ps = GetComponent<PsArsenal>();
        }

        private void OnEnable()
        {
            owner.Resolved += OnDamageResolved;
            if (motor != null) motor.DodgeStarted += OnDodgeStarted;
        }

        private void OnDisable()
        {
            owner.Resolved -= OnDamageResolved;
            if (motor != null) motor.DodgeStarted -= OnDodgeStarted;
            CancelAttack();
            if (ps != null && ps.EmeraldEquipped) ps.CancelGuardianBarrier();
            canParry = false;
        }

        private bool waitForCinematicRelease;
        internal bool IsFrostfireSwing { get; private set; }
        private bool shardpiercerHeavy;
        private bool emeraldHeavy;
        internal bool IsEmeraldHeavy => emeraldHeavy;
        internal bool IsEmeraldAction => emeraldHeavy || recoveringCast == PsArsenal.Cast.Emerald;

        internal void CancelEmeraldAction()
        {
            if (!IsEmeraldAction) return;
            CancelAttack();
            heavyBufferedUntil = 0f;
            if (State == CombatState.Attacking && owner.Health.IsAlive) ReturnToMovement(.13f);
        }
        internal bool IsShardpiercerAction => shardpiercerHeavy || recoveringCast == PsArsenal.Cast.Shardpiercer;

        internal bool IsRangedLegendaryConfigured(AttackDefinition pose) =>
            sword != null && animator != null && pose != null && pose.IsConfigured &&
            animator.HasState(0, pose.StateId);

        internal void CancelShardpiercerAction()
        {
            if (!IsShardpiercerAction) return;
            CancelAttack();
            heavyBufferedUntil = 0f;
            if (State == CombatState.Attacking && owner.Health.IsAlive) ReturnToMovement(.13f);
        }

        internal bool IsFrostfireConfigured(AttackDefinition heavy) =>
            sword != null && animator != null && heavy != null && heavy.IsConfigured &&
            animator.HasState(0, heavy.StateId) && lightCombo.Length == 3 &&
            lightCombo[0].Clip == heavy.Clip && lightCombo[0].StateId == heavy.StateId;

        internal void CancelFrostfireSwing()
        {
            if (!IsFrostfireSwing) return;
            CancelAttack();
            heavyBufferedUntil = 0f;
            if (State == CombatState.Attacking && owner.Health.IsAlive) ReturnToMovement(.13f);
        }

        internal void PrepareArtifactPresentation()
        {
            CancelFrostfireSwing();
            CancelShardpiercerAction();
            ps?.ClearShardpiercerPresentation();
            CancelEmeraldAction();
            ps?.CancelGuardianBarrier();
            effects?.ClearFrostfireEffects();
            waitForCinematicRelease = true;
            ps?.ClearBufferedTap();
            comboQueued = false;
            heavyBufferedUntil = 0f;
        }

        private void Update()
        {
            if (LegendaryArtifactCinematic.Locks(gameObject.scene)) return;
            if (waitForCinematicRelease)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                if (mouse?.leftButton.isPressed == true || mouse?.rightButton.isPressed == true ||
                    keyboard?.qKey.isPressed == true || keyboard?.eKey.isPressed == true ||
                    keyboard?.rKey.isPressed == true || keyboard?.gKey.isPressed == true ||
                    keyboard?.leftCtrlKey.isPressed == true) return;
                waitForCinematicRelease = false;
                return;
            }
            if (input.SourceVersion != inputVersion || !input.IsCaptured)
            {
                CancelFrostfireSwing();
                CancelShardpiercerAction();
                CancelEmeraldAction();
                inputVersion = input.SourceVersion;
                ps?.ClearBufferedTap();
                comboQueued = false;
                heavyBufferedUntil = 0f;
            }
            if (State == CombatState.Dead) return;
            if (skillRecoveryUntil > 0f)
            {
                if (psPending != PsArsenal.Cast.None)
                {
                    if (!input.IsCaptured || input.SourceVersion != psSourceVersion)
                    {
                        ps.EndChargePresentation();
                        psPending = PsArsenal.Cast.None;
                    }
                    else
                    {
                        input.StepAim(Time.deltaTime);
                        if (Time.time >= psRelease)
                        {
                            var cast = psPending;
                            psPending = PsArsenal.Cast.None;
                            ps.Release(cast);
                        }
                    }
                }
                if (Time.time < skillRecoveryUntil)
                {
                    if (PsArsenal.IsBufferedWeapon(recoveringCast) && input.BufferedCastMousePressed &&
                        !input.HeavyPressed && !input.HeavyHeld)
                        ps.BufferWeaponTap();
                    if (skills != null && skills.HasPendingStrike) input.StepAim(Time.deltaTime);
                    return;
                }
                skillRecoveryUntil = 0f;
                bool shardpiercerRecovery = recoveringCast == PsArsenal.Cast.Shardpiercer;
                if (shardpiercerRecovery) ps.EndShardpiercerCast(true);
                bool emeraldRecovery = recoveringCast == PsArsenal.Cast.Emerald;
                if (emeraldRecovery) ps.EndGuardianCast(true);
                bool smoothExit = shardpiercerRecovery || emeraldRecovery || PsArsenal.IsBufferedWeapon(recoveringCast);
                recoveringCast = PsArsenal.Cast.None;
                ReturnToMovement(smoothExit ? .16f : 0f);
            }
            if (attack != null)
            {
                float elapsed = Time.time - attackStart;
                if (elapsed < attack.HitStart) input.StepAim(Time.deltaTime);
                bool canQueueLight = comboIndex >= 0 && comboIndex + 1 < lightCombo.Length &&
                    (ps == null || ps.UsesSwordLight);
                float bufferStart = attack.ComboStart - (continuousAttacks ? comboBufferWindow : 0f);
                if (canQueueLight && input.LightPressed && elapsed >= bufferStart && elapsed <= attack.ComboEnd)
                {
                    comboQueued = true;
                    queuedLightGesture = input.Gesture;
                }
                if (continuousAttacks && input.HeavyPressed)
                {
                    float untilFinish = Mathf.Max(0f, attack.Duration - elapsed);
                    if (untilFinish <= comboBufferWindow)
                    {
                        float earliest = attackStart + Mathf.Max(attack.Duration + attack.Cooldown,
                            comboIndex < 0 ? heavyRepeatInterval : lightAttackInterval);
                        heavyBufferedUntil = earliest + comboBufferWindow;
                        queuedHeavyGesture = input.Gesture;
                    }
                }
                return;
            }

            if (State == CombatState.HitStun)
            {
                if (Time.time < stunUntil) return;
                ReturnToMovement();
            }
            if (motor.IsDodging) return;
            if (State == CombatState.Dodging) State = CombatState.Ready;
            if (!motor.Grounded || input.DodgePressed || (input.JumpPressed && State == CombatState.Ready))
            {
                if (State == CombatState.Blocking && !motor.Grounded) ReturnToMovement();
                return;
            }

            if (input.BlockHeld)
            {
                heavyBufferedUntil = 0f;
                if (State != CombatState.Blocking) BeginBlock();
                return;
            }
            if (State == CombatState.Blocking) ReturnToMovement();
            if (Time.time < nextAttackTime)
            {
                if (continuousAttacks && input.HeavyPressed && nextAttackTime - Time.time <= comboBufferWindow)
                {
                    heavyBufferedUntil = nextAttackTime + comboBufferWindow;
                    queuedHeavyGesture = input.Gesture;
                }
                return;
            }

            if (skills != null && input.SkillPressed != ShadowSkill.None)
            {
                ShadowSkill skill = input.SkillPressed;
                if (skills.TryCast(skill))
                {
                    if (skill != ShadowSkill.Step)
                    {
                        input.Aim(input.Gesture);
                        input.StepAim(Time.deltaTime);
                    }
                    heavyBufferedUntil = 0f;
                    State = CombatState.Attacking;
                    skillRecoveryUntil = Time.time + skills.CastRecovery;
                    if (skill != ShadowSkill.Step)
                    {
                        var pose = skill == ShadowSkill.Burst ? heavyAttack : lightCombo[0];
                        animator.SetFloat(AttackSpeedId, pose.Clip.length / skills.CastRecovery);
                        animator.CrossFadeInFixedTime(pose.StateId, BlendTime, 0, 0f);
                    }
                }
                return;
            }
            bool heavyBuffered = continuousAttacks && heavyBufferedUntil > Time.time;
            bool heavy = input.HeavyPressed || (continuousAttacks && input.HeavyHeld) || heavyBuffered;
            bool light = input.LightPressed || (continuousAttacks && input.LightHeld);
            if (ps != null && input.IsCaptured)
            {
                if (!heavy && input.BufferedCastMousePressed)
                    ps.BufferWeaponTap();
                var cast = ps.RequestedCast((light || ps.HasReadyBufferedTap) && !heavy);
                if (cast != PsArsenal.Cast.None && TryBeginPsCast(cast)) return;
                if (cast != PsArsenal.Cast.None && cast != PsArsenal.Cast.Magic) return;
                light &= ps.UsesSwordLight;
            }
            if (ps != null && ps.FrostfireEquipped && (!ps.FrostfireInputArmed || !input.IsCaptured)) return;
            if (ps != null && ps.ShardpiercerEquipped && (!ps.ShardpiercerInputArmed || !input.IsCaptured)) return;
            if (ps != null && ps.EmeraldEquipped && (!ps.EmeraldInputArmed || !input.IsCaptured)) return;
            if (heavy)
            {
                HandGesture direction = heavyBuffered ? queuedHeavyGesture : input.Gesture;
                heavyBufferedUntil = 0f;
                BeginAttack(ps != null && ps.FrostfireEquipped ? ps.FrostfireHeavy : heavyAttack, -1, direction);
            }
            else if (lightCombo.Length > 0 && light)
                BeginAttack(lightCombo[0], 0, input.Gesture);
        }

        private void LateUpdate()
        {
            if (LegendaryArtifactCinematic.Locks(gameObject.scene)) return;
            AttackDefinition current = attack;
            if (current == null) return;

            float elapsed = Time.time - attackStart;
            bool touchesHitWindow = elapsed > lastSample && elapsed >= current.HitStart && lastSample < current.HitEnd;
            float step = Mathf.Max(0.0001f, elapsed - lastSample);
            float from = touchesHitWindow ? Mathf.Clamp01((current.HitStart - lastSample) / step) : 1f;
            float to = touchesHitWindow ? Mathf.Clamp01((current.HitEnd - lastSample) / step) : 0f;
            sword.Sample(owner, current, from, to, reportOutgoing, reportSurface);
            lastSample = elapsed;

            if (attack != current || elapsed < current.Duration) return;
            bool canChain = comboIndex >= 0 && comboIndex + 1 < lightCombo.Length && input.IsCaptured && motor.Grounded &&
                (ps == null || (ps.UsesSwordLight && (!IsFrostfireSwing || !ps.FrostfireSwapQueued)));
            bool deferToHeavy = continuousAttacks && (input.HeavyHeld || heavyBufferedUntil > Time.time);
            bool deferToDefense = continuousAttacks && defensePreventsCombo &&
                (input.BlockHeld || input.DodgePressed || input.JumpPressed);
            if (canChain && !deferToHeavy && !deferToDefense && (comboQueued || (continuousAttacks && input.LightHeld)))
            {
                if (continuousAttacks && elapsed < lightAttackInterval) return;
                if (BeginAttack(lightCombo[comboIndex + 1], comboIndex + 1,
                    comboQueued ? queuedLightGesture : HandGesture.None)) return;
            }

            float recovery = current.Cooldown;
            if (continuousAttacks)
            {
                if (comboIndex == lightCombo.Length - 1 && comboIndex >= 0) recovery = Mathf.Max(recovery, comboRecovery);
                float interval = comboIndex < 0 ? heavyRepeatInterval : lightAttackInterval;
                nextAttackTime = Mathf.Max(Time.time + recovery, attackStart + interval);
            }
            else nextAttackTime = Time.time + recovery;
            sword.EndDiagnostic("Swing completed");
            FinishAttack(true);
            ReturnToMovement(EnhancedSwordPresentation ? .145f : 0f);
        }

        private bool TryBeginPsCast(PsArsenal.Cast cast)
        {
            var pose = cast == PsArsenal.Cast.Emerald ? ps.EmeraldCast :
                cast == PsArsenal.Cast.Shardpiercer ? ps.ShardpiercerCast :
                cast == PsArsenal.Cast.Magic ? heavyAttack : lightCombo.Length > 0 ? lightCombo[0] : null;
            if (pose == null || !pose.IsConfigured || !animator.HasState(0, pose.StateId) ||
                !ps.TryBegin(cast, out float recovery)) return false;
            input.Aim(input.Gesture);
            input.StepAim(Time.deltaTime);
            State = CombatState.Attacking;
            skillRecoveryUntil = Time.time + recovery;
            psPending = cast;
            recoveringCast = cast;
            psSourceVersion = input.SourceVersion;
            psRelease = Time.time + recovery * (pose.HitStart / pose.Duration);
            ps.BeginChargePresentation(cast, psRelease);
            animator.SetFloat(AttackSpeedId, pose.Clip.length / recovery);
            float blend = PsArsenal.IsBufferedWeapon(cast)
                ? Mathf.Lerp(.11f, .145f, animator.GetFloat(LocomotionSpeedId))
                : BlendTime;
            animator.CrossFadeInFixedTime(pose.StateId, blend, 0, 0f);
            return true;
        }

        private bool BeginAttack(AttackDefinition definition, int index, HandGesture direction)
        {
            if (definition == null || !definition.IsConfigured || !animator.HasState(0, definition.StateId))
            {
                Debug.LogError("Kael attack requires attack data and a matching Animator state.", this);
                return false;
            }

            bool frostfire = ps != null && ps.FrostfireEquipped;
            Transform bladeStart = null, bladeEnd = null;
            if (frostfire && !ps.TryGetFrostfireBlade(out bladeStart, out bladeEnd)) return false;
            bool linking = attack != null;
            input.Aim(direction);
            input.StepAim(Time.deltaTime);
            State = CombatState.Attacking;
            attack = definition;
            comboIndex = index;
            comboQueued = false;
            attackStart = Time.time;
            lastSample = 0f;
            chargedThisSwing = false;
            shardpiercerHeavy = index < 0 && ps != null && ps.ShardpiercerEquipped;
            if (shardpiercerHeavy) ps.StowShardpiercerForHeavy();
            emeraldHeavy = index < 0 && ps != null && ps.EmeraldEquipped;
            if (emeraldHeavy) ps.PresentEmeraldHeavy(true);
            IsFrostfireSwing = frostfire;
            if (frostfire) sword.BeginFrostfireSwing(bladeStart, bladeEnd);
            else sword.BeginSwing();
            if (owner.Faction == CombatFaction.Player && PsArsenal.Supports(gameObject.scene.path))
                sword.SetSwingDamage(frostfire
                    ? index switch { 0 => 240, 1 => 290, 2 => 360, _ => 540 }
                    : index switch { 0 => 120, 1 => 145, 2 => 180, _ => 270 });
            sword.StartDiagnostic(owner, definition, index);
            if (frostfire) effects?.FrostfireSwing(definition, index, bladeStart, bladeEnd);
            else effects?.Swing(definition, index);
            animator.SetFloat(AttackSpeedId, definition.Clip.length / definition.Duration);
            float blend = continuousAttacks ? (linking ? comboLinkBlend : attackEntryBlend) : BlendTime;
            if (EnhancedSwordPresentation)
            {
                float presentationBlend = linking ? .135f :
                    Mathf.Lerp(.105f, .145f, animator.GetFloat(LocomotionSpeedId));
                blend = Mathf.Max(blend, Mathf.Min(presentationBlend, definition.HitStart * .75f));
            }
            animator.CrossFadeInFixedTime(definition.StateId, Mathf.Min(blend, definition.HitStart), 0, 0f);
            if (frostfire) feedback.Show(KaelCombatEffects.FrostfireAttackName(index), new Color(.73f, .93f, 1f));
            else if (index < 0) feedback.Show("Heavy attack", Color.white);
            else feedback.Show($"Light combo  {index + 1}/{lightCombo.Length}", Color.white);
            return true;
        }

        private void OnSwordContact(Damageable target, DamageResult result)
        {
            feedback.ShowWeaponImpact(target, result,
                KaelCombatEffects.SwordTint(comboIndex, IsFrostfireSwing), comboIndex < 0);
            if (IsFrostfireSwing) effects?.FrostfireHit(result);
            else effects?.SwordHit(result, attack == heavyAttack);
            if (skills == null || result.Damage == 0) return;
            if (chargedThisSwing) return;
            skills.Charge();
            chargedThisSwing = true;
        }

        private void BeginBlock()
        {
            State = CombatState.Blocking;
            animator.SetFloat(GuardPoseId, tuning.GuardPose);
            animator.CrossFadeInFixedTime(BlockId, BlendTime, 0);
            canParry = tuning.ParryWindow > 0f && Time.time >= nextParryTime;
            if (canParry)
            {
                parryUntil = Time.time + tuning.ParryWindow;
                nextParryTime = Time.time + Mathf.Max(tuning.ParryCooldown, tuning.ParryWindow);
            }
        }

        private void OnDodgeStarted(float duration)
        {
            effects?.Dodge();
            State = CombatState.Dodging;
            canParry = false;
            invulnerableFrom = Time.time + tuning.DodgeInvulnerabilityStart;
            invulnerableUntil = Time.time + Mathf.Min(duration,
                tuning.DodgeInvulnerabilityStart + tuning.DodgeInvulnerabilityDuration);
        }

        public DamageOutcome Defend(DamageRequest request, ref int damage)
        {
            if (State == CombatState.Dodging && Time.time >= invulnerableFrom && Time.time < invulnerableUntil)
            {
                damage = 0;
                return DamageOutcome.Evaded;
            }
            Vector3 sourceDirection = Vector3.ProjectOnPlane(request.Source.transform.position - transform.position, Vector3.up);
            bool frontal = sourceDirection.sqrMagnitude > 0.0001f &&
                Vector3.Dot(transform.forward, sourceDirection.normalized) >= tuning.GuardFacingDot;
            bool blocking = State == CombatState.Blocking && frontal;
            if (blocking && canParry && Time.time < parryUntil)
            {
                canParry = false;
                damage = 0;
                return DamageOutcome.Parried;
            }
            float barrier = ps != null && ps.GuardianBarrierActive ? PsArsenal.GuardianReduction : 0f;
            if (blocking || barrier > 0f)
                damage = Mathf.RoundToInt(damage * (1f - Mathf.Max(blocking ? tuning.BlockReduction : 0f, barrier)));
            return blocking ? DamageOutcome.Blocked : DamageOutcome.Hit;
        }

        private void OnDamageResolved(DamageResult result)
        {
            feedback.ShowIncoming(result);
            effects?.Defense(result);
            if (ps != null && ps.GuardianBarrierActive &&
                (result.Outcome is DamageOutcome.Hit or DamageOutcome.Blocked) && result.Request.Damage > 0)
                ps.GuardianDefenseImpact(result.Request.Point);
            if (result.Outcome == DamageOutcome.Killed && ps != null && ps.EmeraldEquipped)
                ps.CancelGuardianBarrier();
            if (result.Outcome == DamageOutcome.Blocked)
            {
                impulse += result.Request.Impulse * (1f - tuning.BlockReduction);
                return;
            }
            if (result.Outcome is not (DamageOutcome.Hit or DamageOutcome.Killed)) return;

            CancelAttack();
            heavyBufferedUntil = 0f;
            canParry = false;
            impulse += result.Request.Impulse;
            motor.CancelDodge();
            if (skills != null) skills.Interrupt();
            bool dead = result.Outcome == DamageOutcome.Killed;
            State = dead ? CombatState.Dead : CombatState.HitStun;
            stunUntil = Time.time + tuning.HitStun;
            animator.CrossFadeInFixedTime(dead ? DeathId : HitId, BlendTime, 0, 0f);
        }

        public Vector3 StepKnockback(float deltaTime)
        {
            Vector3 previous = impulse;
            impulse = Vector3.MoveTowards(impulse, Vector3.zero, tuning.KnockbackDeceleration * deltaTime);
            return (previous + impulse) * (0.5f * deltaTime) + (skills != null ? skills.StepMotion(deltaTime) : Vector3.zero);
        }

        public void ResetPractice()
        {
            CancelAttack();
            heavyBufferedUntil = 0f;
            impulse = Vector3.zero;
            if (skills != null) skills.Interrupt();
            nextAttackTime = nextParryTime = 0f;
            owner.Health.ResetHealth();
            ReturnToMovement();
        }

        private void ReturnToMovement(float swordBlend = 0f)
        {
            State = CombatState.Ready;
            canParry = false;
            animator.CrossFadeInFixedTime(motor.Grounded ? LocomotionId : AirborneId,
                Mathf.Max(continuousAttacks ? attackExitBlend : BlendTime, swordBlend), 0);
        }

        private void CancelAttack() => FinishAttack(false);

        private void FinishAttack(bool completed)
        {
            sword?.EndDiagnostic("Swing interrupted");
            attack = null;
            if (IsFrostfireSwing)
            {
                sword.EndFrostfireSwing();
                effects?.EndFrostfireSwing(completed);
                IsFrostfireSwing = false;
            }
            else effects?.EndSwing();
            if (recoveringCast == PsArsenal.Cast.Shardpiercer) ps.EndShardpiercerCast(completed);
            if (recoveringCast == PsArsenal.Cast.Emerald) ps.EndGuardianCast(completed);
            if (emeraldHeavy)
            {
                emeraldHeavy = false;
                ps.PresentEmeraldHeavy(false);
            }
            if (shardpiercerHeavy)
            {
                shardpiercerHeavy = false;
                ps.RestoreShardpiercerAfterHeavy();
            }
            skillRecoveryUntil = 0f;
            ps?.EndChargePresentation();
            ps?.ClearBufferedTap();
            psPending = recoveringCast = PsArsenal.Cast.None;
            comboIndex = -1;
            comboQueued = false;
        }
    }
}
