using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DamageBush : MonoBehaviour
{
    [SerializeField] private Collider _collider;
    [SerializeField] private int _damage;

    async void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.GetComponent<PlayerTag>())
            other.gameObject.GetComponentInParent<PlayerReferences>().LifeSystem.TakeDamage(_damage);
    }
    
}
