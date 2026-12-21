using UnityEngine;

namespace ShadowArena.Combat
{
    [CreateAssetMenu(menuName = "Shadow Arena/Combat/Attack Definition")]
    public sealed class AttackDefinition : ScriptableObject
    {
        [SerializeField] private AnimationClip animationClip;
        [SerializeField] private string animatorState;
        [SerializeField, Min(1)] private int damage = 24;
        [SerializeField, Min(0.01f)] private float duration = 0.65f;
        [SerializeField, Min(0f)] private float hitStart = 0.2f;
        [SerializeField, Min(0f)] private float hitEnd = 0.35f;
        [SerializeField, Min(0f)] private float comboStart = 0.3f;
        [SerializeField, Min(0f)] private float comboEnd = 0.6f;
        [SerializeField, Min(0f)] private float cooldown = 0.12f;
        [SerializeField, Min(0.01f)] private float reach = 2.1f;
        [SerializeField, Min(0.01f)] private float hitRadius = 0.32f;
        [SerializeField, Min(0f)] private float knockback = 1.25f;
        [SerializeField, Range(0f, 1f)] private float movementMultiplier = 0.3f;

        public AnimationClip Clip => animationClip;
        public int StateId => Animator.StringToHash("Base Layer." + animatorState);
        public int Damage => damage;
        public float Duration => duration;
        public float HitStart => hitStart;
        public float HitEnd => hitEnd;
        public float ComboStart => comboStart;
        public float ComboEnd => comboEnd;
        public float Cooldown => cooldown;
        public float Reach => reach;
        public float HitRadius => hitRadius;
        public float Knockback => knockback;
        public float MovementMultiplier => movementMultiplier;
        public bool IsConfigured => animationClip != null && animationClip.length > 0f &&
            !string.IsNullOrEmpty(animatorState) && damage > 0 && hitStart >= 0f && hitEnd > hitStart &&
            hitEnd <= duration && comboStart >= 0f && comboEnd >= comboStart && comboEnd <= duration;

        private void OnValidate()
        {
            hitStart = Mathf.Clamp(hitStart, 0f, Mathf.Max(0f, duration - 0.01f));
            hitEnd = Mathf.Clamp(hitEnd, hitStart + 0.01f, duration);
            comboStart = Mathf.Clamp(comboStart, 0f, duration);
            comboEnd = Mathf.Clamp(comboEnd, comboStart, duration);
        }
    }
}
