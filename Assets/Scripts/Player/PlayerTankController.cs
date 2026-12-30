using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Керування танком по будь-якій поверхні: земля, дорога, пандуси й дахи будинків.
/// W/S — газ/задній хід, A/D — поворот корпусу,
/// Q/E або миша — вежа, Shift — прискорення, Space — гальмо.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerTankController : MonoBehaviour
{
    [Header("Рух")]
    [SerializeField] private float forwardSpeed = 10f;
    [SerializeField] private float reverseSpeed = 5.5f;
    [SerializeField] private float boostMultiplier = 1.5f;
    [SerializeField] private float acceleration = 18f;
    [SerializeField] private float brakeDeceleration = 26f;
    [SerializeField] private float turnSpeed = 110f;

    [Header("Вежа")]
    [SerializeField] private float turretTurnSpeed = 140f;
    [SerializeField] private float mouseTurretSensitivity = 0.25f;

    [Header("Посилання")]
    [SerializeField] private Transform turretPivot;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckDistance = 1f;

    private Rigidbody _rb;
    private Vector3 _groundNormal = Vector3.up;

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

        // Шукаємо поверхню під танком (земля, дорога, пандус або дах) і її нахил.
        RaycastHit hit = default;
        bool grounded = groundCheck != null &&
                        Physics.Raycast(groundCheck.position, Vector3.down, out hit, groundCheckDistance);
        _groundNormal = grounded ? hit.normal : Vector3.up;

        float throttle = 0f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) throttle += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) throttle -= 1f;

        float turn = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) turn -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) turn += 1f;

        float boost = keyboard.leftShiftKey.isPressed ? boostMultiplier : 1f;
        bool braking = keyboard.spaceKey.isPressed;

        // Напрямок руху лежить у площині поверхні, тому танк заїжджає на схили й дахи.
        Vector3 driveDirection = grounded
            ? Vector3.ProjectOnPlane(transform.forward, _groundNormal).normalized
            : transform.forward;

        Vector3 targetVelocity = Vector3.zero;
        if (grounded && !braking)
        {
            float speed = throttle >= 0f ? forwardSpeed : reverseSpeed;
            targetVelocity = driveDirection * (throttle * speed * boost);
        }
        else if (!grounded)
        {
            // У повітрі лише слабкий контроль, вертикальну швидкість лишаємо гравітації.
            targetVelocity = new Vector3(_rb.linearVelocity.x, _rb.linearVelocity.y, _rb.linearVelocity.z);
        }

        float rate = braking ? brakeDeceleration : (grounded ? acceleration : acceleration * 0.2f);
        Vector3 nextVelocity = Vector3.MoveTowards(_rb.linearVelocity, targetVelocity, rate * Time.fixedDeltaTime);
        if (!grounded)
            nextVelocity.y = _rb.linearVelocity.y;
        _rb.linearVelocity = nextVelocity;

        if (grounded && !Mathf.Approximately(turn, 0f))
        {
            Quaternion delta = Quaternion.Euler(0f, turn * turnSpeed * Time.fixedDeltaTime, 0f);
            _rb.MoveRotation(_rb.rotation * delta);
        }
    }
}
