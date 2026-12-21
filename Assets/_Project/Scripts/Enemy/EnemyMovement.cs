using ShadowArena.PSGameplay;
using UnityEngine;
using UnityEngine.AI;

namespace ShadowArena.Enemy
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class EnemyMovement : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float repathInterval = 0.18f;
        [SerializeField, Min(0.1f)] private float projectionRadius = 1.25f;
        private NavMeshAgent agent;
        private float nextPath;
        private Vector3 requested;
        private bool hasRequest;
        private float psFrostUntil;

        public bool OnSurface => agent != null && agent.enabled && agent.isOnNavMesh;
        public float Speed => OnSurface ? agent.velocity.magnitude : 0f;
        internal float PsFrostUntil => psFrostUntil;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.updateRotation = false;
        }

        public bool Navigate(Vector3 destination, float stoppingDistance, float speed)
        {
            if (!OnSurface) return false;
            agent.stoppingDistance = stoppingDistance;
            agent.speed = Time.time < psFrostUntil ? speed * .55f : speed;
            if (hasRequest && Time.time < nextPath) return agent.hasPath || agent.pathPending;
            if (hasRequest && (requested - destination).sqrMagnitude < 0.1f && (agent.hasPath || agent.pathPending))
                return true;

            requested = destination;
            hasRequest = true;
            nextPath = Time.time + repathInterval;
            if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, projectionRadius, agent.areaMask))
            {
                agent.isStopped = true;
                return false;
            }
            agent.isStopped = false;
            return agent.SetDestination(hit.position);
        }

        public void Stop()
        {
            hasRequest = false;
            if (!OnSurface) return;
            agent.isStopped = true;
            if (agent.hasPath || agent.pathPending) agent.ResetPath();
        }

        internal void ApplyPsFrost(PsArsenal source)
        {
            if (source != null && source.isActiveAndEnabled && source.gameObject.scene == gameObject.scene &&
                PsArsenal.Supports(gameObject.scene.path)) psFrostUntil = Time.time + 2f;
        }

        public void Face(Vector3 point, float degreesPerSecond)
        {
            Vector3 offset = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (offset.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(offset),
                degreesPerSecond * Time.deltaTime);
        }

        public void FaceTravel(float turnSpeed)
        {
            if (OnSurface) Face(transform.position + agent.desiredVelocity, turnSpeed);
        }

        public void Push(Vector3 offset)
        {
            if (!OnSurface || offset.sqrMagnitude < 0.000001f) return;
            Vector3 start = agent.nextPosition;
            if (NavMesh.Raycast(start, start + offset, out NavMeshHit hit, agent.areaMask))
            {
                offset = Vector3.MoveTowards(hit.position - start, Vector3.zero, 0.05f);
            }
            agent.Move(offset);
        }

        public void Lunge(Vector3 target, float speed)
        {
            Vector3 delta = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            float advance = Mathf.Min(speed * Time.deltaTime, Mathf.Max(0f, delta.magnitude - agent.radius - 0.4f));
            Push(delta.normalized * advance);
        }

        public void DisableAgent()
        {
            Stop();
            agent.enabled = false;
        }
    }
}
