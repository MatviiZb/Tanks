using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Стрільба з FirePoint за характеристиками з TankConfig.
/// Кнопка: F / Enter / ліва кнопка миші.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class TankShooter : MonoBehaviour
{
    [SerializeField] private TankConfig config;
    [SerializeField] private Transform firePoint;

    private float _cooldownTimer;

    private void Awake()
    {
        if (firePoint == null)
            firePoint = transform.Find("FirePoint");
    }

    private void Update()
    {
        if (_cooldownTimer > 0f)
            _cooldownTimer -= Time.deltaTime;

        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool firePressed = (keyboard != null && (keyboard.fKey.isPressed || keyboard.enterKey.isPressed))
                           || (mouse != null && mouse.leftButton.isPressed);

        if (firePressed)
            TryShoot();
    }

    public void TryShoot()
    {
        if (config == null || firePoint == null || config.projectilePrefab == null || _cooldownTimer > 0f)
            return;

        GameObject shell = Instantiate(config.projectilePrefab, firePoint.position, firePoint.rotation);
        var projectile = shell.GetComponent<Projectile>();
        if (projectile != null)
            projectile.Initialize(config.projectileSpeed, config.projectileDamage,
                                  config.projectileLifetime, gameObject);

        _cooldownTimer = config.fireCooldown;
    }
}
