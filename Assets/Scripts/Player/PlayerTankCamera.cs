using UnityEngine;

/// <summary>
/// Камера переслідування: слідує за танком по позиції та лише за його поворотом навколо Y,
/// не реагуючи на нахил/крен від підвіски.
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
        if (target == null)
        {
            var tank = GameObject.Find("PlayerTank");
            if (tank != null) target = tank.transform;
        }
        if (target == null) return;

        Vector3 desiredPosition = target.position + YawOnly() * offset;
        transform.position = desiredPosition;
        _lookTarget = target.position + Vector3.up * lookAhead;
        transform.LookAt(_lookTarget);
    }

    private Quaternion YawOnly()
    {
        return Quaternion.Euler(0f, target.eulerAngles.y, 0f);
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            var tank = GameObject.Find("PlayerTank");
            if (tank == null) return;
            target = tank.transform;
        }

        Vector3 desiredPosition = target.position + YawOnly() * offset;
        Vector3 desiredLook = target.position + Vector3.up * lookAhead;

        transform.position = Vector3.SmoothDamp(
            transform.position, desiredPosition, ref _positionVelocity, smoothTime);

        _lookTarget = Vector3.SmoothDamp(
            _lookTarget, desiredLook, ref _lookVelocity, smoothTime);

        transform.LookAt(_lookTarget);
    }
}
