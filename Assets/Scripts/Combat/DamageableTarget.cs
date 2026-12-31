using System;
using UnityEngine;

/// <summary>
/// Ціль, якій можна завдати шкоди снарядом.
/// </summary>
public class DamageableTarget : MonoBehaviour
{
    [SerializeField] private float maxHealth = 50f;
    [SerializeField] private bool destroyOnDeath = true;

    public float CurrentHealth { get; private set; }
    public bool IsAlive => CurrentHealth > 0f;

    public event Action<float> OnDamaged;
    public event Action OnDied;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        OnDamaged?.Invoke(amount);

        if (!IsAlive)
        {
            OnDied?.Invoke();
            if (destroyOnDeath)
                Destroy(gameObject);
        }
    }
}
