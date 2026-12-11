using UnityEngine;
using System.Collections;

public class AkimboBulletBehaviour : MonoBehaviour
{
    [SerializeField] private Rigidbody _rb;
    [SerializeField] private Collider _collider;
    
    [SerializeField] private float _lifeSpan = 5f;
    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _rb.AddForce(transform.forward * 500f);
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
