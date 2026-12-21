using System;
using ShadowArena.Character;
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

        private CombatInputHandler input;
        private Damageable owner;
        private CombatFeedback feedback;
        private Action<Damageable, DamageResult> reportOutgoing;
        private KaelMotor motor;
        private KaelShadowSkills skills;
        private KaelCombatEffects effects;
        private bool chargedThisSwing;
        private float skillRecoveryUntil;
        private AttackDefinition attack;
        private int comboIndex = -1;
        private bool comboQueued;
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
            motor = GetComponent<KaelMotor>();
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
            canParry = false;
        }

        private void Update()
        {
            if (State == CombatState.Dead) return;
            if (skillRecoveryUntil > 0f)
            {
                if (Time.time < skillRecoveryUntil) return;
                skillRecoveryUntil = 0f;
                ReturnToMovement();
            }
            if (attack != null)
            {
                float elapsed = Time.time - attackStart;
                if (comboIndex >= 0 && comboIndex + 1 < lightCombo.Length && input.LightPressed &&
                    elapsed >= attack.ComboStart && elapsed <= attack.ComboEnd)
                {
                    comboQueued = true;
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
                if (State != CombatState.Blocking) BeginBlock();
                return;
            }
            if (State == CombatState.Blocking) ReturnToMovement();
            if (Time.time < nextAttackTime) return;

            if (skills != null && input.SkillPressed != ShadowSkill.None)
            {
                ShadowSkill skill = input.SkillPressed;
                if (skills.TryCast(skill))
                {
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
            if (input.HeavyPressed) BeginAttack(heavyAttack, -1);
            else if (input.LightPressed && lightCombo.Length > 0) BeginAttack(lightCombo[0], 0);
        }

        private void LateUpdate()
        {
            AttackDefinition current = attack;
            if (current == null) return;

            float elapsed = Time.time - attackStart;
            bool touchesHitWindow = elapsed > lastSample && elapsed >= current.HitStart && lastSample < current.HitEnd;
            float step = Mathf.Max(0.0001f, elapsed - lastSample);
            float from = touchesHitWindow ? Mathf.Clamp01((current.HitStart - lastSample) / step) : 1f;
            float to = touchesHitWindow ? Mathf.Clamp01((current.HitEnd - lastSample) / step) : 0f;
            sword.Sample(owner, current, from, to, reportOutgoing);
            lastSample = elapsed;

            if (attack != current || elapsed < current.Duration) return;
            if (comboQueued && input.IsCaptured && motor.Grounded)
            {
                int nextIndex = comboIndex + 1;
                if (BeginAttack(lightCombo[nextIndex], nextIndex)) return;
            }

            nextAttackTime = Time.time + current.Cooldown;
            CancelAttack();
            ReturnToMovement();
        }

        private bool BeginAttack(AttackDefinition definition, int index)
        {
            if (definition == null || !definition.IsConfigured || !animator.HasState(0, definition.StateId))
            {
                Debug.LogError("Kael attack requires attack data and a matching Animator state.", this);
                return false;
            }

            State = CombatState.Attacking;
            attack = definition;
            comboIndex = index;
            comboQueued = false;
            attackStart = Time.time;
            lastSample = 0f;
            chargedThisSwing = false;
            sword.BeginSwing();
            effects?.Swing(definition, index);
            animator.SetFloat(AttackSpeedId, definition.Clip.length / definition.Duration);
            animator.CrossFadeInFixedTime(definition.StateId, BlendTime, 0, 0f);
            if (index < 0) feedback.Show("Heavy attack", Color.white);
            else feedback.Show($"Light combo  {index + 1}/{lightCombo.Length}", Color.white);
            return true;
        }

        private void OnSwordContact(Damageable target, DamageResult result)
        {
            feedback.ShowOutgoing(target, result);
            effects?.SwordHit(result, attack == heavyAttack);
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
            if (State != CombatState.Blocking || !frontal) return DamageOutcome.Hit;
            if (canParry && Time.time < parryUntil)
            {
                canParry = false;
                damage = 0;
                return DamageOutcome.Parried;
            }
            damage = Mathf.RoundToInt(damage * (1f - tuning.BlockReduction));
            return DamageOutcome.Blocked;
        }

        private void OnDamageResolved(DamageResult result)
        {
            feedback.ShowIncoming(result);
            effects?.Defense(result);
            if (result.Outcome == DamageOutcome.Blocked)
            {
                impulse += result.Request.Impulse * (1f - tuning.BlockReduction);
                return;
            }
            if (result.Outcome is not (DamageOutcome.Hit or DamageOutcome.Killed)) return;

            CancelAttack();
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
            impulse = Vector3.zero;
            if (skills != null) skills.Interrupt();
            nextAttackTime = nextParryTime = 0f;
            owner.Health.ResetHealth();
            ReturnToMovement();
        }

        private void ReturnToMovement()
        {
            State = CombatState.Ready;
            canParry = false;
            animator.CrossFadeInFixedTime(motor.Grounded ? LocomotionId : AirborneId, BlendTime, 0);
        }

        private void CancelAttack()
        {
            attack = null;
            effects?.EndSwing();
            skillRecoveryUntil = 0f;
            comboIndex = -1;
            comboQueued = false;
        }
    }
}
