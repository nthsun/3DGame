using UnityEngine;

namespace ShadowArena.Enemy
{
    [DisallowMultipleComponent]
    public sealed class EnemyAnimator : MonoBehaviour
    {
        public const string SpeedParameter = "Locomotion";
        public const string AttackRateParameter = "AttackRate";
        private static readonly int SpeedId = Animator.StringToHash(SpeedParameter);
        private static readonly int AttackRateId = Animator.StringToHash(AttackRateParameter);
        private static readonly int LocomotionId = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int AttackId = Animator.StringToHash("Base Layer.Attack");
        private static readonly int DefendId = Animator.StringToHash("Base Layer.Defend");
        private static readonly int HitId = Animator.StringToHash("Base Layer.Hit");
        private static readonly int DeathId = Animator.StringToHash("Base Layer.Death");

        [SerializeField] private Animator animator;
        [SerializeField] private AnimationClip attackMotion;
        [SerializeField] private Transform fallbackPosePivot;
        private int requested = LocomotionId;
        private float poseStarted;
        private float strikeDuration;

        public void Enter(EnemyState state, float attackDuration)
        {
            int motion = state switch
            {
                EnemyState.Attack => AttackId,
                EnemyState.Defend => DefendId,
                EnemyState.Hit or EnemyState.Stagger => HitId,
                EnemyState.Dead => DeathId,
                _ => LocomotionId
            };
            if (motion == AttackId)
            {
                animator.SetFloat(AttackRateId, attackMotion.length / attackDuration);
            }
            if (motion != requested || motion == HitId)
            {
                animator.CrossFadeInFixedTime(motion, 0.09f, 0, 0f);
                requested = motion;
                poseStarted = Time.time;
                strikeDuration = attackDuration;
            }
        }

        public void SetSpeed(float speed) => animator.SetFloat(SpeedId, speed, 0.10f, Time.deltaTime);

        private void LateUpdate()
        {
            float elapsed = Time.time - poseStarted;
            if (requested == DeathId && animator.speed > 0f && !animator.IsInTransition(0))
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.fullPathHash == DeathId)
                {
                    bool poseComplete = fallbackPosePivot != null ? elapsed >= .38f : state.normalizedTime >= 1f;
                    if (poseComplete) animator.speed = 0f;
                }
            }
            if (fallbackPosePivot == null) return;
            float pitch = 0f;
            float roll = 0f;
            float drop = 0f;
            if (requested == AttackId)
            {
                float pounce = Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed / strikeDuration));
                pitch = -13f * pounce;
            }
            else if (requested == HitId)
            {
                pitch = -14f * (1f - Mathf.Clamp01(elapsed / 0.22f));
            }
            else if (requested == DeathId)
            {
                float collapse = Mathf.SmoothStep(0f, 1f, elapsed / 0.38f);
                roll = -80f * collapse;
                drop = -0.16f * collapse;
            }
            fallbackPosePivot.SetLocalPositionAndRotation(Vector3.up * drop, Quaternion.Euler(pitch, 0f, roll));
        }
    }
}
