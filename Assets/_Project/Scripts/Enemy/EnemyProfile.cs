using UnityEngine;

namespace ShadowArena.Enemy
{
    public enum EnemyTactic
    {
        Skirmisher,
        Guard,
        Flanker
    }

    [CreateAssetMenu(menuName = "Shadow Arena/Enemy Profile")]
    public sealed class EnemyProfile : ScriptableObject
    {
        [SerializeField] private EnemyTactic tactic;
        [SerializeField] private EnemyAttackDefinition attack;

        [Header("Awareness")]
        [SerializeField, Min(0.1f)] private float detectionRange = 6f;
        [SerializeField, Min(0.1f)] private float chaseRange = 12f;
        [SerializeField, Min(0.01f)] private float alertTime = 0.3f;
        [SerializeField, Min(0.01f)] private float memory = 1.8f;
        [SerializeField, Min(0.1f)] private float patrolRadius = 1.5f;

        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.2f;
        [SerializeField, Min(0.1f)] private float chaseSpeed = 3.4f;
        [SerializeField, Min(0.1f)] private float turnSpeed = 500f;
        [SerializeField, Min(0.01f)] private float hitStun = 0.24f;
        [SerializeField, Min(0.01f)] private float parryStun = 0.95f;

        [Header("Tactics")]
        [SerializeField, Min(0.1f)] private float retreatDistance = 2f;
        [SerializeField, Min(0.01f)] private float retreatTime = 0.85f;
        [SerializeField, Min(0.1f)] private float circleRadius = 2.5f;
        [SerializeField, Min(0.01f)] private float circleTime = 0.9f;
        [SerializeField, Min(0.01f)] private float guardTime = 0.9f;
        [SerializeField, Min(0f)] private float guardCooldown = 2.7f;
        [SerializeField, Range(0f, 1f)] private float guardReduction = 0.55f;

        public EnemyTactic Tactic => tactic;
        public EnemyAttackDefinition Attack => attack;
        public float DetectionRange => detectionRange;
        public float ChaseRange => Mathf.Max(chaseRange, detectionRange);
        public float AlertTime => alertTime;
        public float Memory => memory;
        public float PatrolRadius => patrolRadius;
        public float WalkSpeed => walkSpeed;
        public float ChaseSpeed => chaseSpeed;
        public float TurnSpeed => turnSpeed;
        public float HitStun => hitStun;
        public float ParryStun => parryStun;
        public float RetreatDistance => retreatDistance;
        public float RetreatTime => retreatTime;
        public float CircleRadius => circleRadius;
        public float CircleTime => circleTime;
        public float GuardTime => guardTime;
        public float GuardCooldown => guardCooldown;
        public float GuardReduction => guardReduction;
    }
}
