using System;
using ShadowArena.CameraSystem;
using ShadowArena.Combat;
using ShadowArena.Diagnostics;
using ShadowArena.Input;
using UnityEngine;
using ShadowArena.Audio;

namespace ShadowArena.Character
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(KaelInput))]
    public sealed class KaelMotor : MonoBehaviour
    {
        public const string LocomotionParameter = "Locomotion";
        public const string GroundedParameter = "Grounded";
        public const string JumpParameter = "Jump";
        public const string DodgeParameter = "Dodge";
        public const float WalkBlendThreshold = 0.55f;

        private static readonly int LocomotionId = Animator.StringToHash(LocomotionParameter);
        private static readonly int GroundedId = Animator.StringToHash(GroundedParameter);
        private static readonly int JumpId = Animator.StringToHash(JumpParameter);
        private static readonly int DodgeId = Animator.StringToHash(DodgeParameter);

        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private KaelOrbitCamera orbitCamera;

        [Header("Movement")]
        [SerializeField, Min(0f)] private float walkSpeed = 4f;
        [SerializeField, Min(0f)] private float sprintSpeed = 6.5f;
        [SerializeField, Min(0f)] private float acceleration = 20f;
        [SerializeField, Min(0f)] private float deceleration = 24f;
        [SerializeField, Min(0f)] private float turnSpeed = 720f;

        [Header("Jump and gravity")]
        [SerializeField, Min(0.01f)] private float gravity = 22f;
        [SerializeField, Min(0.01f)] private float jumpHeight = 1.25f;
        [SerializeField, Min(0.01f)] private float terminalSpeed = 35f;
        [SerializeField, Min(0.01f)] private float groundStickSpeed = 2f;

        [Header("Dodge")]
        [SerializeField, Min(0f)] private float dodgeSpeed = 9f;
        [SerializeField, Min(0.01f)] private float dodgeDuration = 0.4f;
        [SerializeField, Min(0f)] private float dodgeCooldown = 0.55f;

        private CharacterController controller;
        private KaelInput input;
        private PlayerCombatController combat;
        private Vector3 planarVelocity;
        private Vector3 dodgeDirection;
        private float verticalSpeed;
        private float dodgeRemaining;
        private float nextDodgeTime;

        public bool Grounded => controller != null && controller.isGrounded;
        public bool IsDodging => dodgeRemaining > 0f;
        public event Action<float> DodgeStarted;
        private float footDistance;
        private bool rightFoot;

        public void CancelDodge() => dodgeRemaining = 0f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<KaelInput>();
            combat = GetComponent<PlayerCombatController>();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            bool groundedBefore = Grounded;
            Vector2 rawInput = input.Move;
            Vector2 move = Vector2.ClampMagnitude(rawInput, 1f);
            Vector3 forward = orbitCamera != null ? orbitCamera.PlanarForward : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = right * move.x + forward * move.y;

            if (Grounded && verticalSpeed <= 0f)
            {
                verticalSpeed = -groundStickSpeed;
                if (!IsDodging && input.DodgePressed && (combat == null || combat.CanDodge) && Time.time >= nextDodgeTime)
                {
                    dodgeDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
                    dodgeRemaining = dodgeDuration;
                    nextDodgeTime = Time.time + dodgeDuration + dodgeCooldown;
                    animator.SetTrigger(DodgeId);
                    DodgeStarted?.Invoke(dodgeDuration);
                }
                else if (!IsDodging && input.JumpPressed && (combat == null || combat.CanJump))
                {
                    verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
                    animator.SetTrigger(JumpId);
                    footDistance = 0f;
                    SceneAudio.At(this, AudioCue.Jump, transform.position);
                }
            }

            Vector3 horizontalDisplacement;
            if (IsDodging)
            {
                float dashTime = Mathf.Min(dodgeRemaining, deltaTime);
                dodgeRemaining -= dashTime;
                direction = dodgeDirection;
                horizontalDisplacement = dodgeDirection * (dodgeSpeed * dashTime);
                planarVelocity = Vector3.zero;
            }
            else
            {
                float movementScale = combat != null ? combat.MovementMultiplier : 1f;
                Vector3 desired = direction * ((input.Sprint ? sprintSpeed : walkSpeed) * movementScale);
                float changeRate = desired.sqrMagnitude > 0.001f ? acceleration : deceleration;
                planarVelocity = combat != null && combat.State == CombatState.Dead
                    ? Vector3.zero
                    : Vector3.MoveTowards(planarVelocity, desired, changeRate * deltaTime);
                horizontalDisplacement = planarVelocity * deltaTime;
            }

            if (direction.sqrMagnitude > 0.001f && (IsDodging || (combat == null || combat.CanTurn)))
            {
                Quaternion facing = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * deltaTime);
            }

            float previousVerticalSpeed = verticalSpeed;
            verticalSpeed = Mathf.Max(verticalSpeed - gravity * deltaTime, -terminalSpeed);
            float verticalDisplacement = (previousVerticalSpeed + verticalSpeed) * 0.5f * deltaTime;
            Vector3 previousPosition = transform.position;
            Vector3 knockback = combat != null ? combat.StepKnockback(deltaTime) : Vector3.zero;
            CollisionFlags flags = controller.Move(horizontalDisplacement + knockback + Vector3.up * verticalDisplacement);
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
            {
                verticalSpeed = 0f;
            }

            Vector3 actualDisplacement = transform.position - previousPosition;
            actualDisplacement.y = 0f;
            if (!groundedBefore && Grounded && previousVerticalSpeed < -2.5f)
            {
                footDistance = 0f;
                SceneAudio.At(this, AudioCue.Landing, transform.position);
            }
            else if (Grounded && !IsDodging && move.sqrMagnitude > .02f &&
                (combat == null || combat.State is CombatState.Ready or CombatState.Blocking))
            {
                footDistance += actualDisplacement.magnitude;
                if (footDistance >= (input.Sprint ? 1.9f : 1.37f))
                {
                    footDistance = 0f;
                    rightFoot = !rightFoot;
                    SceneAudio.At(this, rightFoot ? AudioCue.FootRight : AudioCue.FootLeft,
                        transform.position, input.Sprint ? .80f : .64f);
                }
            }
            RuntimeDiagnostics.RecordMotor(this, rawInput, move, horizontalDisplacement + knockback, actualDisplacement, flags);
            float speed = deltaTime > 0f ? actualDisplacement.magnitude / deltaTime : 0f;
            animator.SetFloat(LocomotionId, GetLocomotionBlend(speed), 0.08f, deltaTime);
            animator.SetBool(GroundedId, Grounded);
        }

        private float GetLocomotionBlend(float speed)
        {
            if (speed <= walkSpeed || sprintSpeed <= walkSpeed)
            {
                return Mathf.Clamp01(speed / Mathf.Max(0.01f, walkSpeed)) * WalkBlendThreshold;
            }

            return Mathf.Lerp(WalkBlendThreshold, 1f, Mathf.InverseLerp(walkSpeed, sprintSpeed, speed));
        }
    }
}
