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
    
    void Start()
    {
        if (AxolotlPalette.Current) AxolotlPalette.Current.Player.ApplyEffects(gameObject);
        _rb.AddForce(transform.forward * _speed);
        Destroy(gameObject, _lifeSpan);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.GetComponentInParent<PlayerTag>() || other.gameObject.GetComponent<BulletTag>())
            return;
        
        if (other.gameObject.GetComponentInParent<EnemyTag>())
            other.gameObject.GetComponent<EnemyReferences>().LifeSystem.TakeDamage(_damage);
            
        Destroy(gameObject);
    }

}
