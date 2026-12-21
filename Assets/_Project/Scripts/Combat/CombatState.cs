using UnityEngine;

namespace ShadowArena.Combat
{
    public enum CombatState
    {
        Ready,
        Attacking,
        Blocking,
        Dodging,
        HitStun,
        Dead
    }

    public enum CombatFaction
    {
        Neutral,
        Player,
        Enemy
    }

    public enum DamageOutcome
    {
        Ignored,
        Hit,
        Blocked,
        Parried,
        Evaded,
        Killed
    }

    public readonly struct DamageRequest
    {
        public readonly Damageable Source;
        public readonly int Damage;
        public readonly Vector3 Point;
        public readonly Vector3 Impulse;

        public DamageRequest(Damageable source, int damage, Vector3 point, Vector3 impulse)
        {
            Source = source;
            Damage = damage;
            Point = point;
            Impulse = impulse;
        }
    }

    public readonly struct DamageResult
    {
        public readonly DamageRequest Request;
        public readonly DamageOutcome Outcome;
        public readonly int Damage;

        public DamageResult(DamageRequest request, DamageOutcome outcome, int damage)
        {
            Request = request;
            Outcome = outcome;
            Damage = damage;
        }
    }
}
