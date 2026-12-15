using UnityEngine;
using System.Collections;

public class AkimboBulletBehaviour : MonoBehaviour
{
    [SerializeField] private Rigidbody _rb;
    [SerializeField] private Collider _collider;
    
    [Header("Bullet Settings")]
    [SerializeField] private float _lifeSpan;
    [SerializeField] private float _speed;
    [SerializeField] private int _damage;
    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _lifeSpan = 5f;
        _speed = 75f;
        _damage = 15;
        
        _rb.AddForce(transform.forward * _speed);
        Destroy(gameObject, _lifeSpan);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.GetComponent<PlayerTag>())
            return;
        
        if (other.gameObject.GetComponent<EnemyTag>())
            other.gameObject.GetComponent<LifeSystem>().TakeDamage(_damage);
            
        Destroy(gameObject);
    }

}
