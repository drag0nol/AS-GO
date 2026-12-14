using UnityEngine;
using System.Collections;

public class AkimboBulletBehaviour : MonoBehaviour
{
    [SerializeField] private Rigidbody _rb;
    [SerializeField] private Collider _collider;
    
    [Header("Bullet Settings")]
    [SerializeField] private float _lifeSpan = 5f;
    [SerializeField] private float _speed = 75;
    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _rb.AddForce(transform.forward * _speed);
        Destroy(gameObject, _lifeSpan);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.GetComponent<PlayerTag>())
            return;
        
        
        
        Debug.Log(collision.gameObject.name);
        Destroy(gameObject);
    }

}
