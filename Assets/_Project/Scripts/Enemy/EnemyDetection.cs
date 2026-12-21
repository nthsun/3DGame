using ShadowArena.Combat;
using UnityEngine;

namespace ShadowArena.Enemy
{
    [DisallowMultipleComponent]
    public sealed class EnemyDetection : MonoBehaviour
    {
        [SerializeField] private Damageable target;
        [SerializeField] private LayerMask obstructionLayers = ~0;
        [SerializeField, Min(0f)] private float eyeHeight = 0.85f;
        [SerializeField, Min(0f)] private float targetHeight = 0.9f;
        private readonly RaycastHit[] hits = new RaycastHit[12];

        public Damageable Target => target;
        public bool HasLivingTarget => target != null && target.Health != null && target.Health.IsAlive;

        private void Start()
        {
            if (target == null)
            {
                GameObject candidate = GameObject.FindWithTag("Player");
                if (candidate != null) target = candidate.GetComponent<Damageable>();
            }
        }

        public bool CanSee(float radius) => HasLivingTarget &&
            (target.transform.position - transform.position).sqrMagnitude <= radius * radius && ClearLine();

        public bool ClearLine()
        {
            if (!HasLivingTarget) return false;
            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            Vector3 delta = target.transform.position + Vector3.up * targetHeight - origin;
            if (delta.sqrMagnitude < 0.0001f) return true;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, hits, delta.magnitude, obstructionLayers,
                QueryTriggerInteraction.Ignore);
            if (count == hits.Length)
            {
                foreach (RaycastHit hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, obstructionLayers,
                    QueryTriggerInteraction.Ignore))
                {
                    if (IsObstacle(hit.collider)) return false;
                }
                return true;
            }
            for (int index = 0; index < count; index++)
            {
                if (IsObstacle(hits[index].collider)) return false;
            }
            return true;
        }

        private bool IsObstacle(Collider item) =>
            !item.transform.IsChildOf(transform) && !item.transform.IsChildOf(target.transform) &&
            !item.TryGetComponent<Hurtbox>(out _);
    }
}
