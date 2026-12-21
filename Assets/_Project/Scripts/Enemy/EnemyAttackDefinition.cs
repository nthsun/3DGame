using UnityEngine;

namespace ShadowArena.Enemy
{
    [CreateAssetMenu(menuName = "Shadow Arena/Enemy Attack")]
    public sealed class EnemyAttackDefinition : ScriptableObject
    {
        [SerializeField, Min(1)] private int damage = 18;
        [SerializeField, Min(0.01f)] private float range = 1.55f;
        [SerializeField, Min(0.01f)] private float verticalReach = 1.1f;
        [SerializeField, Range(0f, 180f)] private float halfAngle = 45f;
        [SerializeField, Min(0.01f)] private float windup = 0.45f;
        [SerializeField, Min(0.01f)] private float activeTime = 0.15f;
        [SerializeField, Min(0.01f)] private float recovery = 0.6f;
        [SerializeField, Min(0f)] private float knockback = 1.8f;
        [SerializeField, Min(0f)] private float lungeSpeed;

        public int Damage => damage;
        public float Range => range;
        public float VerticalReach => verticalReach;
        public float FacingDot => Mathf.Cos(halfAngle * Mathf.Deg2Rad);
        public float Windup => windup;
        public float HitEnd => windup + activeTime;
        public float Duration => HitEnd + recovery;
        public float Knockback => knockback;
        public float LungeSpeed => lungeSpeed;
    }
}
