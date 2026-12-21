namespace ShadowArena.Combat
{
    public interface IDamageDefense
    {
        DamageOutcome Defend(DamageRequest request, ref int damage);
    }
}
