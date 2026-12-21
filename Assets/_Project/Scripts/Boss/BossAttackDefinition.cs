using UnityEngine;

namespace ShadowArena.Boss
{
    [CreateAssetMenu(menuName = "Shadow Arena/Boss Attack")]
    public sealed class BossAttackDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private string animatorState;
        [SerializeField] private AnimationClip clip;
        [SerializeField, Range(0.05f, 0.95f)] private float clipContact = 0.4f;
        [SerializeField, Min(1)] private int damage = 24;
        [SerializeField, Min(0.1f)] private float range = 2.2f;
        [SerializeField, Min(0.1f)] private float verticalReach = 1.6f;
        [SerializeField, Range(1f, 180f)] private float halfAngle = 58f;
        [SerializeField, Min(0.05f)] private float windup = 0.55f;
        [SerializeField, Min(0.02f)] private float activeTime = 0.16f;
        [SerializeField, Min(0.1f)] private float recovery = 0.55f;
        [SerializeField, Min(0f)] private float knockback = 2f;
        [SerializeField, Min(0f)] private float lungeSpeed;
        [SerializeField, Min(0f)] private float engageBonus;
        [SerializeField] private Color warningColor = new(1f, 0.33f, 0.12f);

        public string DisplayName => displayName;
        public int AnimationState => Animator.StringToHash("Base Layer." + animatorState);
        public AnimationClip Clip => clip;
        public float ClipContact => clipContact;
        public int Damage => damage;
        public float Range => range;
        public float VerticalReach => verticalReach;
        public float HalfAngle => halfAngle;
        public float Windup => windup;
        public float HitEnd => windup + activeTime;
        public float Recovery => recovery;
        public float Knockback => knockback;
        public float LungeSpeed => lungeSpeed;
        public float EngageRange => range + engageBonus;
        public Color WarningColor => warningColor;
    }
}
