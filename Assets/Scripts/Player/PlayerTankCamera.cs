using UnityEngine;

/// <summary>
/// Камера переслідування: плавно тримається позаду танка і дивиться на нього.
/// </summary>
public class PlayerTankCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 7.5f, -16f);
    [SerializeField] private float smoothTime = 0.25f;
    [SerializeField] private float lookAhead = 2f;

    private Vector3 _positionVelocity;
    private Vector3 _lookVelocity;
    private Vector3 _lookTarget;

    private void Start()
    {
        if (target != null)
        {
            transform.position = target.position + target.rotation * offset;
            _lookTarget = target.position + Vector3.up * lookAhead;
            transform.LookAt(_lookTarget);
        }
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 desiredPosition = target.position + target.rotation * offset;
        Vector3 desiredLook = target.position + Vector3.up * lookAhead;

        transform.position = Vector3.SmoothDamp(
            transform.position, desiredPosition, ref _positionVelocity, smoothTime);

        _lookTarget = Vector3.SmoothDamp(
            _lookTarget, desiredLook, ref _lookVelocity, smoothTime);

        transform.LookAt(_lookTarget);
    }
}
