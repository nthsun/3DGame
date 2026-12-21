using UnityEngine;

namespace ShadowArena.Combat
{
    [CreateAssetMenu(menuName = "Shadow Arena/Combat/Combat Tuning")]
    public sealed class CombatTuning : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] private float blockReduction = 0.7f;
        [SerializeField, Range(-1f, 1f)] private float guardFacingDot = 0.2f;
        [SerializeField, Range(0f, 1f)] private float blockMovement = 0.45f;
        [SerializeField, Range(0f, 1f)] private float guardPose = 0.45f;
        [SerializeField, Min(0f)] private float parryWindow = 0.18f;
        [SerializeField, Min(0f)] private float parryCooldown = 0.75f;
        [SerializeField, Min(0f)] private float dodgeInvulnerabilityStart = 0.03f;
        [SerializeField, Min(0f)] private float dodgeInvulnerabilityDuration = 0.22f;
        [SerializeField, Min(0f)] private float hitStun = 0.38f;
        [SerializeField, Min(0.01f)] private float knockbackDeceleration = 14f;

        public float BlockReduction => blockReduction;
        public float GuardFacingDot => guardFacingDot;
        public float BlockMovement => blockMovement;
        public float GuardPose => guardPose;
        public float ParryWindow => parryWindow;
        public float ParryCooldown => parryCooldown;
        public float DodgeInvulnerabilityStart => dodgeInvulnerabilityStart;
        public float DodgeInvulnerabilityDuration => dodgeInvulnerabilityDuration;
        public float HitStun => hitStun;
        public float KnockbackDeceleration => knockbackDeceleration;
    }
}
