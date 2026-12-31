using UnityEngine;

/// <summary>
/// Характеристики танка та його снаряда (ScriptableObject).
/// </summary>
[CreateAssetMenu(fileName = "TankConfig", menuName = "Tanks/Tank Config")]
public class TankConfig : ScriptableObject
{
    [Header("Ідентифікація")]
    public string tankName = "PlayerTank";

    [Header("Стрільба")]
    [Tooltip("Інтервал між пострілами, сек")]
    public float fireCooldown = 0.6f;
    public float projectileSpeed = 35f;
    public float projectileDamage = 25f;
    public float projectileLifetime = 3f;
    public GameObject projectilePrefab;
}
