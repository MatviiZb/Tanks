using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Фізичний рух танка по нерівній поверхні:
/// окремі колайдери гусениць + 6 точок пружинно-демпферної підвіски +
/// диференціальний привід і гальмування силами Rigidbody.
/// W/S — газ/задній хід, A/D — поворот, Q/E — вежа, Shift — прискорення, Space — гальмо.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerTankController : MonoBehaviour
{
    [Header("Двигун")]
    [SerializeField] private float maxForwardSpeed = 10f;
    [SerializeField] private float maxReverseSpeed = 5.5f;
    [SerializeField] private float boostMultiplier = 1.5f;
    [SerializeField] private float engineForce = 26000f;
    [SerializeField] private float turnTorque = 26000f;
    [SerializeField] private float brakeForce = 32000f;

    [Header("Підвіска та зчеплення")]
    [SerializeField] private float suspensionLength = 0.6f;
    [SerializeField] private float springStrength = 4000f;
    [SerializeField] private float damperStrength = 600f;
    [SerializeField] private float lateralGrip = 9f;
    [SerializeField] private int tankLayer = 6;

    [Header("Вежа")]
    [SerializeField] private Transform turretPivot;
    [SerializeField] private float turretTurnSpeed = 140f;

    // 3 точки на кожній гусениці: передня, середня, задня (локальні координати від кореня).
    private static readonly Vector3[] Samples =
    {
        new Vector3(-1.45f, 0.45f, -1.85f),
        new Vector3(-1.45f, 0.45f,  0.0f),
        new Vector3(-1.45f, 0.45f,  1.85f),
        new Vector3( 1.45f, 0.45f, -1.85f),
        new Vector3( 1.45f, 0.45f,  0.0f),
        new Vector3( 1.45f, 0.45f,  1.85f),
    };

    private Rigidbody _rb;
    private int _groundMask;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.maxAngularVelocity = 3f;
        _groundMask = ~(1 << tankLayer); // промені не чіпають власні колайдери танка

        if (turretPivot == null)
            turretPivot = transform.Find("TurretPivot");
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || turretPivot == null)
            return;

        float turretInput = 0f;
        if (keyboard.qKey.isPressed) turretInput -= 1f;
        if (keyboard.eKey.isPressed) turretInput += 1f;

        if (!Mathf.Approximately(turretInput, 0f))
            turretPivot.Rotate(Vector3.up, turretInput * turretTurnSpeed * Time.deltaTime, Space.Self);
    }

    private void FixedUpdate()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || _rb == null)
            return;

        float throttle = 0f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) throttle += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) throttle -= 1f;

        float turn = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) turn -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) turn += 1f;

        bool boost = keyboard.leftShiftKey.isPressed;
        bool braking = keyboard.spaceKey.isPressed;

        Vector3 up = transform.up;
        Vector3 forward = transform.forward;
        Vector3 right = transform.right;

        int contacts = 0;
        Vector3 avgNormal = Vector3.zero;

        // Пружинно-демпферні сили та бокове зчеплення в кожній точці опори.
        for (int i = 0; i < Samples.Length; i++)
        {
            Vector3 origin = transform.TransformPoint(Samples[i]);
            if (!Physics.Raycast(origin, -up, out RaycastHit hit, suspensionLength, _groundMask))
                continue;

            contacts++;
            avgNormal += hit.normal;

            float compression = suspensionLength - hit.distance;
            float pointVerticalSpeed = Vector3.Dot(_rb.GetPointVelocity(origin), up);
            float spring = Mathf.Max(0f, compression * springStrength - pointVerticalSpeed * damperStrength);
            _rb.AddForceAtPosition(up * spring, origin, ForceMode.Force);

            float lateralSpeed = Vector3.Dot(_rb.GetPointVelocity(origin), right);
            _rb.AddForceAtPosition(-right * (lateralSpeed * lateralGrip * _rb.mass / Samples.Length),
                                   origin, ForceMode.Force);
        }

        if (contacts == 0)
            return;

        avgNormal /= contacts;
        Vector3 driveDir = Vector3.ProjectOnPlane(forward, avgNormal).normalized;
        float maxSpeed = (throttle >= 0f ? maxForwardSpeed : maxReverseSpeed) * (boost ? boostMultiplier : 1f);
        float forwardSpeed = Vector3.Dot(_rb.linearVelocity, driveDir);

        float driveInput = braking ? 0f : throttle;
        if (throttle * forwardSpeed > maxSpeed)
            driveInput = 0f;

        // Диференціальний привід: ліва й права гусениці отримують різну тягу при повороті.
        float totalDrive = driveInput * engineForce;
        float turnForce = turn * engineForce * 1.0f;
        for (int i = 0; i < Samples.Length; i++)
        {
            Vector3 origin = transform.TransformPoint(Samples[i]);
            if (!Physics.Raycast(origin, -up, out _, suspensionLength, _groundMask))
                continue;

            // При повороті вліво (turn < 0) права гусениця отримує більше тяги ->
            // момент навколо Y віднімається -> корпус повертає вліво.
            float sideSign = Samples[i].x < 0f ? -1f : 1f;
            _rb.AddForceAtPosition(driveDir * ((totalDrive - turnForce * sideSign) / contacts),
                                   origin, ForceMode.Force);
        }

        // Поворот на місці (момент відносно нормалі поверхні).
        _rb.AddTorque(avgNormal * (turn * turnTorque), ForceMode.Force);

        if (braking)
        {
            Vector3 horizontal = Vector3.ProjectOnPlane(_rb.linearVelocity, avgNormal);
            if (horizontal.sqrMagnitude > 0.0001f)
                _rb.AddForce(-horizontal.normalized * Mathf.Min(horizontal.magnitude * _rb.mass * 4f, brakeForce),
                             ForceMode.Force);
        }

        // М'який захист від перекидання на крутих схилах.
        if (Vector3.Dot(up, Vector3.up) < 0.4f)
            _rb.AddTorque(Vector3.Cross(up, Vector3.up) * (_rb.mass * 12f), ForceMode.Force);
    }
}
