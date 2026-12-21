namespace ShadowArena.Enemy
{
    public enum EnemyState
    {
        Idle,
        Patrol,
        Alert,
        Chase,
        Circle,
        Attack,
        Defend,
        Hit,
        Stagger,
        Retreat,
        Search,
        Return,
        Dead
    }

    public sealed class EnemyStateMachine
    {
        public EnemyState State { get; private set; }
        public float EnteredAt { get; private set; }
        public float Elapsed(float now) => now - EnteredAt;

        public bool Enter(EnemyState state, float now)
        {
            if (State == state) return false;
            State = state;
            EnteredAt = now;
            return true;
        }
    }
}
