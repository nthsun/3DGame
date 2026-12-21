using UnityEngine;

namespace ShadowArena.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class Hurtbox : MonoBehaviour
    {
        [SerializeField] private Damageable target;
        public Damageable Target => target;

        private void Reset() => target = GetComponentInParent<Damageable>();
    }
}
