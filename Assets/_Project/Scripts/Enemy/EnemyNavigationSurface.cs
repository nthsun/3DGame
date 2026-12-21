using UnityEngine;
using UnityEngine.AI;

namespace ShadowArena.Enemy
{
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class EnemyNavigationSurface : MonoBehaviour
    {
        [SerializeField] private NavMeshData navigation;
        private NavMeshDataInstance registration;

        private void OnEnable()
        {
            if (navigation != null) registration = NavMesh.AddNavMeshData(navigation);
        }

        private void OnDisable()
        {
            if (registration.valid) registration.Remove();
        }
    }
}
