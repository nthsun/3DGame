using System;
using ShadowArena.Combat;
using ShadowArena.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ShadowArena.Boss
{
    internal sealed class AmbushClearance
    {
        private const float FloorMargin = .14f;
        private readonly float radius, height;
        private readonly Collider[] overlaps = new Collider[32];
        private readonly RaycastHit[] hits = new RaycastHit[32];

        public AmbushClearance(float radius, float height)
        {
            this.radius = radius;
            this.height = height;
        }

        public bool HasRoom(Vector3 position)
        {
            GetCapsule(position, out Vector3 bottom, out Vector3 top);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps, ~0, QueryTriggerInteraction.Ignore);
            if (count == overlaps.Length) return false;
            for (int i = 0; i < count; i++)
                if (IsTerrainObstacle(overlaps[i])) return false;
            return true;
        }

        // Used for spawn only. Moving agents use NavMesh avoidance instead of treating
        // every neighboring actor as a permanent obstruction to the whole route.
        internal bool HasActorRoom(Vector3 position)
        {
            Vector3 bottom = position + Vector3.up * radius;
            Vector3 top = position + Vector3.up * Mathf.Max(radius, height - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps, ~0, QueryTriggerInteraction.Ignore);
            if (count == overlaps.Length) return false;
            for (int i = 0; i < count; i++)
                if (overlaps[i] != null && overlaps[i].GetComponentInParent<Damageable>() != null)
                    return false;
            return true;
        }

        internal static bool HasSpawnGround(Vector3 position)
        {
            return Physics.Raycast(position + Vector3.up * .35f, Vector3.down, out var hit,
                .7f, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y >= .65f &&
                Mathf.Abs(hit.point.y - position.y) <= .22f && IsTerrainObstacle(hit.collider);
        }

        public bool CanStep(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            if (delta.sqrMagnitude < .000001f) return true;
            GetCapsule(from, out Vector3 bottom, out Vector3 top);
            int count = Physics.CapsuleCastNonAlloc(bottom, top, radius, delta.normalized,
                hits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
                if (hits[i].normal.y < .7f && IsTerrainObstacle(hits[i].collider)) return false;
            return HasRoom(to);
        }

        public bool CanFollow(Vector3 from, Vector3 to, NavMeshQueryFilter filter, NavMeshPath path)
        {
            if (!NavMesh.CalculatePath(from, to, filter, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;

            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                // Probe along the baked route rather than cutting across a slope between distant corners.
                Vector3 previous = corners[i - 1];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(previous, corners[i]) / 1.25f));
                for (int step = 1; step <= steps; step++)
                {
                    Vector3 point = Vector3.Lerp(corners[i - 1], corners[i], (float)step / steps);
                    if (!NavMesh.SamplePosition(point, out NavMeshHit floor, .55f, filter) ||
                        !CanStep(previous, floor.position)) return false;
                    previous = floor.position;
                }
            }
            return true;
        }

        public static bool CanBeSeen(Camera camera, Vector3 position, Vector3 size)
        {
            if (camera == null) return true;
            var bounds = new Bounds(position + Vector3.up * (size.y * .5f), size);
            if (!GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera), bounds)) return false;

            Vector3 eye = camera.transform.position;
            Vector3 lateral = camera.transform.right * (size.x * .45f);
            Vector3 center = bounds.center;
            return Uncovered(eye, center) || Uncovered(eye, center + lateral) || Uncovered(eye, center - lateral) ||
                Uncovered(eye, center + Vector3.up * (size.y * .45f)) || Uncovered(eye, center - Vector3.up * (size.y * .45f));
        }

        private static bool Uncovered(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            foreach (RaycastHit hit in Physics.RaycastAll(from, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (IsTerrainObstacle(hit.collider)) return false;
            return true;
        }

        private void GetCapsule(Vector3 position, out Vector3 bottom, out Vector3 top)
        {
            bottom = position + Vector3.up * (radius + FloorMargin);
            top = position + Vector3.up * Mathf.Max(radius + FloorMargin, height - radius);
        }

        private static bool IsTerrainObstacle(Collider collider) =>
            collider != null && collider.GetComponentInParent<Damageable>() == null;
    }
    internal sealed class NavMeshSpawnSearch
    {
        private static readonly float[] Angles = { -30f, 30f, 0f, -70f, 70f, -115f, 115f, 180f };
        private static readonly float[] Distances = { 10f, 8.7f, 11.6f };
        private NavMeshPath route;
        private Vector3 previous;
        private Vector3 heading;
        private float sampledAt = float.NegativeInfinity;
        private float movingAt = float.NegativeInfinity;

        internal void Track(Transform player)
        {
            float now = Time.time;
            if (now - sampledAt < .12f) return;
            Vector3 position = player.position;
            Vector3 movement = Vector3.ProjectOnPlane(position - previous, Vector3.up);
            if (now - sampledAt <= .4f && movement.sqrMagnitude >= .0081f && movement.sqrMagnitude < 16f)
            {
                heading = movement.normalized;
                movingAt = now;
            }
            else if (now - sampledAt > .4f)
                movingAt = float.NegativeInfinity;
            previous = position;
            sampledAt = now;
        }

        internal bool TryFind(Transform player, Camera camera, Vector3 bounds, NavMeshAgent agent,
            AmbushClearance clearance, WorldTravelState travel, string scenePath, float minimum,
            Predicate<Vector3> occupied, out Vector3 result, Transform[] authored = null)
        {
            result = default;
            if (camera == null) return false;
            Track(player);
            Vector3 origin = player.position;
            Vector3 forward = Time.time - movingAt <= .28f ? heading : player.forward;
            forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(origin, out NavMeshHit target, .9f, filter)) return false;

            foreach (float distance in Distances)
                foreach (float angle in Angles)
                {
                    Vector3 candidate = origin + Quaternion.AngleAxis(angle, Vector3.up) * forward * distance;
                    candidate.y = target.position.y;
                    if (TrySite(candidate, origin, target.position, camera, bounds, agent, filter, clearance,
                        travel, scenePath, minimum, 12f, occupied, out result)) return true;
                }

            if (authored != null)
                foreach (Transform pocket in authored)
                    if (pocket != null && TrySite(pocket.position, origin, target.position, camera, bounds, agent, filter,
                        clearance, travel, scenePath, minimum, 16f, occupied, out result)) return true;
            return false;
        }

        private bool TrySite(Vector3 candidate, Vector3 origin, Vector3 target, Camera camera, Vector3 bounds,
            NavMeshAgent agent, NavMeshQueryFilter filter, AmbushClearance clearance, WorldTravelState travel,
            string scenePath, float minimum, float maximum, Predicate<Vector3> occupied, out Vector3 result)
        {
            result = default;
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit floor, .65f, filter)) return false;
            Vector3 point = floor.position;
            float distance = Vector3.ProjectOnPlane(point - origin, Vector3.up).sqrMagnitude;
            if (distance < minimum * minimum || distance > maximum * maximum || Mathf.Abs(point.y - target.y) > 1.8f ||
                !AmbushClearance.HasSpawnGround(point) || !clearance.HasRoom(point) || !clearance.HasActorRoom(point) ||
                Physics.CheckSphere(point + Vector3.up * agent.height * .45f, agent.radius, ~0, QueryTriggerInteraction.Ignore) ||
                occupied != null && occupied(point) ||
                travel.NearPlacedCrystal(scenePath, point, 1f) || travel.NearPlacedTreasure(scenePath, point, 1.65f) ||
                AmbushClearance.CanBeSeen(camera, point, bounds) || !clearance.CanFollow(point, target, filter, route ??= new NavMeshPath()))
                return false;
            result = point;
            return true;
        }
    }
}
