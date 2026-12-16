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


    void Reset()
    {
        _lifeSpan = 10f;
        _speed = 300f;
        _damage = 15;
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _rb.AddForce(transform.forward * _speed);
        Destroy(gameObject, _lifeSpan);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.GetComponent<PlayerTag>() || other.gameObject.GetComponent<BulletTag>())
            return;
        
        if (other.gameObject.GetComponent<EnemyTag>())
            //Debug.Log(other.gameObject.name);
            other.gameObject.GetComponentInParent<Enemyreferences>().LifeSystem.TakeDamage(_damage);
            
        Destroy(gameObject);
    }

}
