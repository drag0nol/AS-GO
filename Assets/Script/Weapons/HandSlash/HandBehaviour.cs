using UnityEngine;
using System.Collections;

public class HandBehaviour : MonoBehaviour
{
    [SerializeField] private Collider _collider;
    
    [Header("Bullet Settings")]
    [SerializeField] private float _lifeSpan;
    [SerializeField] private int _damage;


    void Reset()
    {
        _lifeSpan = 3f;
        _damage = 15;
    }
    
    void Start()
    {
        Destroy(gameObject, _lifeSpan);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.GetComponent<PlayerTag>() || other.gameObject.GetComponent<BulletTag>())
            return;
        
        if (other.gameObject.GetComponentInParent<EnemyTag>())
            other.gameObject.GetComponent<EnemyReferences>().LifeSystem.TakeDamage(_damage);
            
        Destroy(gameObject);
    }

}
