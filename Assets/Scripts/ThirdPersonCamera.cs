using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 3f, -6f);
    [SerializeField] private float lookHeight = 0.5f;
    [SerializeField, Min(0f)] private float smoothTime = 0.12f;

    private Vector3 followVelocity;

    public void SetTarget(Transform player)
    {
        target = player;
        SnapToTarget();
    }

    private void Start()
    {
        SnapToTarget();
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 position = Vector3.SmoothDamp(transform.position, target.position + offset, ref followVelocity, smoothTime);
        PlaceCamera(position);
    }

    private void SnapToTarget()
    {
        if (target == null)
        {
            return;
        }

        followVelocity = Vector3.zero;
        PlaceCamera(target.position + offset);
    }

    private void PlaceCamera(Vector3 position)
    {
        Vector3 lookDirection = target.position + Vector3.up * lookHeight - position;
        Quaternion rotation = lookDirection.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(lookDirection)
            : transform.rotation;
        transform.SetPositionAndRotation(position, rotation);
    }
}
