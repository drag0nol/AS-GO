using UnityEngine;

public class EnemyBulletBehaviour : MonoBehaviour
{
    [SerializeField] private Rigidbody _rb;

    [Header("Bullet Settings")]
    [SerializeField] private float _lifeSpan = 10f;
    [SerializeField] private float _speed = 300f;
    [SerializeField] private int _damage = 10;

    void Start()
    {
        _rb.AddForce(transform.forward * _speed);
        Destroy(gameObject, _lifeSpan);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<EnemyTag>() || other.GetComponent<BulletTag>())
            return;

        PlayerReferences player = other.GetComponentInParent<PlayerReferences>();
        if (player)
            player.LifeSystem.TakeDamage(_damage);

        Destroy(gameObject);
    }
}
