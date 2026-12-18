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
        _damage = 2;
    }
    
    void Start()
    {
        if (AxolotlPalette.Current) AxolotlPalette.Current.Player.ApplyEffects(gameObject);
        Destroy(gameObject, _lifeSpan);
    }

    void OnTriggerStay(Collider other)
    {
        if (other.gameObject.GetComponentInParent<PlayerTag>() || other.gameObject.GetComponent<BulletTag>())
            return;
        
        if (other.gameObject.GetComponentInParent<EnemyTag>())
            other.gameObject.GetComponent<EnemyReferences>().LifeSystem.TakeDamage(_damage);
            
    }

}
