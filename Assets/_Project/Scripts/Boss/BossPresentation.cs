using UnityEngine;

namespace ShadowArena.Boss
{
    [DisallowMultipleComponent]
    public sealed class BossPresentation : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Locomotion");
        private static readonly int AttackRate = Animator.StringToHash("AttackRate");
        private static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int Guard = Animator.StringToHash("Base Layer.Guard");
        private static readonly int Stagger = Animator.StringToHash("Base Layer.Stagger");
        private static readonly int Awakening = Animator.StringToHash("Base Layer.Awakening");
        private static readonly int Death = Animator.StringToHash("Base Layer.Death");
        private const int ArcSteps = 48;

        [SerializeField] private Animator animator;
        [SerializeField] private LineRenderer warningLine;
        [SerializeField] private Light corruptionGlow;
        [SerializeField] private Transform armorPose;
        private float staggerUntil;
        private float warningWidth;

        private void Awake()
        {
            warningWidth = warningLine.widthMultiplier;
            if (animator == null && armorPose != null)
            {
                var candidates = armorPose.GetComponentsInChildren<Animator>(true);
                foreach (Animator candidate in candidates)
                {
                    if (candidate.runtimeAnimatorController == null || !candidate.HasState(0, Locomotion) ||
                        !candidate.HasState(0, Death)) continue;
                    if (animator != null)
                    {
                        animator = null;
                        break;
                    }
                    animator = candidate;
                }
            }

            if (animator == null)
                Debug.LogWarning($"BossPresentation on '{gameObject.name}' needs its model Animator assigned.", this);
        }

        public void SetSpeed(float speed)
        {
            if (animator != null) animator.SetFloat(Speed, speed, 0.1f, Time.deltaTime);
        }

        public void ShowState(FallenKnightState state)
        {
            HideTell();
            if (state is FallenKnightState.Dead or FallenKnightState.DefeatedKael) corruptionGlow.enabled = false;
            int animation = state switch
            {
                FallenKnightState.Guard => Guard,
                FallenKnightState.Stagger => Stagger,
                FallenKnightState.Transition => Awakening,
                FallenKnightState.Dead => Death,
                _ => Locomotion
            };
            if (animator != null) animator.CrossFadeInFixedTime(animation, 0.12f, 0, 0f);
            staggerUntil = state == FallenKnightState.Stagger ? Time.time + 0.35f : 0f;
        }

        public void BeginAttack(BossAttackDefinition attack)
        {
            if (animator != null)
            {
                animator.SetFloat(AttackRate, attack.Clip.length * attack.ClipContact / attack.Windup);
                animator.CrossFadeInFixedTime(attack.AnimationState, 0.075f, 0, 0f);
            }
            DrawTell(attack.Range, attack.HalfAngle, attack.WarningColor);
        }

        public void Corrupt(float radius)
        {
            corruptionGlow.enabled = true;
            DrawTell(radius, 180f, new Color(0.62f, 0.24f, 1f));
        }

        public void HideTell() => warningLine.enabled = false;

        public void FlashImpact(Color color)
        {
            warningLine.widthMultiplier = warningWidth * 1.6f;
            warningLine.startColor = warningLine.endColor = Color.Lerp(color, Color.white, 0.35f);
        }

        private void DrawTell(float radius, float halfAngle, Color color)
        {
            bool closedCircle = halfAngle >= 180f;
            warningLine.positionCount = ArcSteps + (closedCircle ? 1 : 3);
            int offset = closedCircle ? 0 : 1;
            if (!closedCircle) warningLine.SetPosition(0, Vector3.zero);
            for (int i = 0; i <= ArcSteps; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, (float)i / ArcSteps) * Mathf.Deg2Rad;
                warningLine.SetPosition(i + offset, new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius));
            }
            if (!closedCircle) warningLine.SetPosition(ArcSteps + 2, Vector3.zero);
            warningLine.startColor = warningLine.endColor = color;
            warningLine.widthMultiplier = warningWidth;
            warningLine.enabled = true;
        }

        private void LateUpdate()
        {
            float angle = -13f * Mathf.Clamp01((staggerUntil - Time.time) / 0.35f);
            armorPose.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
