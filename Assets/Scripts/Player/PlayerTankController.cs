using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Просте керування танком: W/S — газ/задній хід, A/D — поворот корпусу,
/// Q/E або миша — обертання вежі, Shift — прискорення, Space — гальмо.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerTankController : MonoBehaviour
{
    [Header("Рух")]
    [SerializeField] private float forwardSpeed = 10f;
    [SerializeField] private float reverseSpeed = 5.5f;
    [SerializeField] private float boostMultiplier = 1.5f;
    [SerializeField] private float acceleration = 16f;
    [SerializeField] private float brakeDeceleration = 26f;
    [SerializeField] private float turnSpeed = 110f;

    [Header("Вежа")]
    [SerializeField] private float turretTurnSpeed = 140f;
    [SerializeField] private float mouseTurretSensitivity = 0.25f;

    [Header("Посилання")]
    [SerializeField] private Transform turretPivot;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckDistance = 0.6f;

    private Rigidbody _rb;
    private bool _grounded;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();

        if (turretPivot == null)
            turretPivot = transform.Find("TurretPivot");
        if (groundCheck == null)
            groundCheck = transform.Find("GroundCheck");
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || turretPivot == null)
            return;

        float turretInput = 0f;
        if (keyboard.qKey.isPressed) turretInput -= 1f;
        if (keyboard.eKey.isPressed) turretInput += 1f;

        var mouse = Mouse.current;
        if (mouse != null)
            turretInput += mouse.delta.x.ReadValue() * mouseTurretSensitivity;

        if (!Mathf.Approximately(turretInput, 0f))
            turretPivot.Rotate(Vector3.up, turretInput * turretTurnSpeed * Time.deltaTime, Space.Self);
    }

    private void FixedUpdate()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || _rb == null)
            return;

        _grounded = groundCheck != null &&
                    Physics.Raycast(groundCheck.position, Vector3.down, out _, groundCheckDistance);

        float throttle = 0f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) throttle += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) throttle -= 1f;

        float turn = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) turn -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) turn += 1f;

        float boost = keyboard.leftShiftKey.isPressed ? boostMultiplier : 1f;
        bool braking = keyboard.spaceKey.isPressed;

        Vector3 targetVelocity = Vector3.zero;
        if (_grounded && !braking)
        {
            float speed = throttle >= 0f ? forwardSpeed : reverseSpeed;
            targetVelocity = transform.forward * (throttle * speed * boost);
        }

        float rate = braking ? brakeDeceleration : (_grounded ? acceleration : acceleration * 0.2f);
        Vector3 currentHorizontal = Vector3.ProjectOnPlane(_rb.linearVelocity, Vector3.up);
        Vector3 nextHorizontal = Vector3.MoveTowards(currentHorizontal, targetVelocity, rate * Time.fixedDeltaTime);
        _rb.linearVelocity = new Vector3(nextHorizontal.x, _rb.linearVelocity.y, nextHorizontal.z);

        if (_grounded && !Mathf.Approximately(turn, 0f))
        {
            Quaternion delta = Quaternion.Euler(0f, turn * turnSpeed * Time.fixedDeltaTime, 0f);
            _rb.MoveRotation(_rb.rotation * delta);
        }
    }
}
