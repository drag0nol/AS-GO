using System;
using UnityEngine;

public class JetStreamBehaviour : MonoBehaviour
{
    [SerializeField] private Collider _collider;
    
    [Header("JetStream Settings")]
    [SerializeField] private float _lifeSpan = 5f;
    [SerializeField] private float _speed = 2500;
    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Destroy(gameObject, _lifeSpan);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.GetComponentInParent<PlayerTag>())
            return;
        
        if (other.gameObject.GetComponentInParent<EnemyTag>())
            other.gameObject.GetComponent<Rigidbody>().AddForce(gameObject.transform.up * _speed);

        if (other.gameObject.GetComponent<BulletTag>())
        {
            other.gameObject.transform.forward = gameObject.transform.forward; 
            other.gameObject.GetComponentInParent<EnemyReferences>().Rigidbody.AddForce(gameObject.transform.up * _speed);
        }
    }
}
