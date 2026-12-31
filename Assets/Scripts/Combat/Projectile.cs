using UnityEngine;

/// <summary>
/// Снаряд: летить у напрямку FirePoint і завдає шкоди DamageableTarget при зіткненні.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class Projectile : MonoBehaviour
{
    private float _speed;
    private float _damage;
    private GameObject _owner;

    public void Initialize(float speed, float damage, float lifetime, GameObject owner)
    {
        _speed = speed;
        _damage = damage;
        _owner = owner;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        transform.Translate(Vector3.forward * _speed * Time.deltaTime, Space.Self);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == _owner)
            return;

        var target = other.GetComponentInParent<DamageableTarget>();
        if (target != null)
            target.TakeDamage(_damage);

        Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject == _owner)
            return;

        var target = collision.gameObject.GetComponentInParent<DamageableTarget>();
        if (target != null)
            target.TakeDamage(_damage);

        Destroy(gameObject);
    }
}
