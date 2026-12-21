using ShadowArena.Input;
using UnityEngine;

namespace ShadowArena.CameraSystem
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.Camera))]
    public sealed class KaelOrbitCamera : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private KaelInput input;

        [Header("Orbit")]
        [SerializeField, Min(0.1f)] private float distance = 4.2f;
        [SerializeField, Min(0f)] private float sensitivity = 0.16f;
        [SerializeField, Range(-80f, 80f)] private float minPitch = -30f;
        [SerializeField, Range(-80f, 80f)] private float maxPitch = 65f;
        [SerializeField, Range(-80f, 80f)] private float initialPitch = 15f;
        [SerializeField, Min(0f)] private float orbitSmoothTime = 0.055f;
        [SerializeField, Min(0f)] private float followSmoothTime = 0.10f;

        [Header("Collision")]
        [SerializeField] private LayerMask obstructionLayers = ~0;
        [SerializeField, Min(0.01f)] private float probeRadius = 0.23f;
        [SerializeField, Min(0f)] private float wallPadding = 0.06f;
        [SerializeField, Min(0f)] private float recoverySmoothTime = 0.15f;

        private readonly RaycastHit[] hits = new RaycastHit[24];
        private float targetYaw;
        private float targetPitch;
        private float yaw;
        private float pitch;
        private float yawVelocity;
        private float pitchVelocity;
        private float wallDistance;
        private float wallVelocity;
        private Vector3 pivot;
        private Vector3 followVelocity;
        private float impactStart;
        private float impactEnd;
        private float impactStrength;

        public void AddImpact(float amplitude, float duration)
        {
            if (Time.time < impactEnd && impactStrength > amplitude) return;
            impactStart = Time.time;
            impactEnd = impactStart + duration;
            impactStrength = amplitude;
        }

        public Vector3 PlanarForward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        private void Start()
        {
            if (followTarget == null || input == null)
            {
                Debug.LogError("Kael's camera needs a follow point and an input source.", this);
                enabled = false;
                return;
            }

            targetYaw = yaw = input.transform.eulerAngles.y;
            targetPitch = pitch = ClampPitch(initialPitch);
            pivot = followTarget.position;
            wallDistance = distance;
            PlaceCamera(true);
        }

        private void Update()
        {
            Vector2 mouse = input.Look;
            targetYaw = Mathf.Repeat(targetYaw + mouse.x * sensitivity, 360f);
            targetPitch = ClampPitch(targetPitch - mouse.y * sensitivity);
            yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVelocity, orbitSmoothTime);
            pitch = Mathf.SmoothDampAngle(pitch, targetPitch, ref pitchVelocity, orbitSmoothTime);
        }

        private void LateUpdate()
        {
            pivot = Vector3.SmoothDamp(pivot, followTarget.position, ref followVelocity, followSmoothTime);
            PlaceCamera(false);
        }

        private float ClampPitch(float value) =>
            Mathf.Clamp(value, Mathf.Min(minPitch, maxPitch), Mathf.Max(minPitch, maxPitch));

        private void PlaceCamera(bool snap)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 origin = followTarget.position;
            Vector3 offset = pivot - rotation * Vector3.forward * distance - origin;
            if (Time.time < impactEnd)
            {
                float age = Time.time - impactStart;
                float decay = 1f - age / (impactEnd - impactStart);
                offset += rotation * new Vector3(Mathf.Sin(age * 84f), Mathf.Sin(age * 107f), 0f) * (impactStrength * decay);
            }
            float requestedDistance = offset.magnitude;
            Vector3 direction = requestedDistance > 0.001f ? offset / requestedDistance : rotation * Vector3.back;
            float available = GetClearDistance(origin, direction, requestedDistance);

            if (snap || available < wallDistance)
            {
                wallDistance = available;
                wallVelocity = 0f;
            }
            else
            {
                wallDistance = Mathf.SmoothDamp(wallDistance, available, ref wallVelocity, recoverySmoothTime);
            }

            transform.SetPositionAndRotation(origin + direction * Mathf.Min(wallDistance, available), rotation);
        }

        private float GetClearDistance(Vector3 origin, Vector3 direction, float requestedDistance)
        {
            int count = Physics.SphereCastNonAlloc(
                origin, probeRadius, direction, hits, requestedDistance, obstructionLayers, QueryTriggerInteraction.Ignore);
            float limit = requestedDistance;
            for (int index = 0; index < count; index++)
            {
                RaycastHit hit = hits[index];
                if (!hit.collider.transform.IsChildOf(input.transform))
                {
                    limit = Mathf.Min(limit, Mathf.Max(0f, hit.distance - wallPadding));
                }
            }

            return limit;
        }
    }
}
