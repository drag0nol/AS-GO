using UnityEngine;

public class JetStreamBehaviour : MonoBehaviour
{
    [SerializeField] private Collider _collider;
    
    [Header("JetStream Settings")]
    [SerializeField] private float _lifeSpan = 5f;
    [SerializeField] private float _speed = 75;
    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.GetComponent<PlayerTag>())
            return;
        
        if (collision.gameObject.GetComponent<EnemyTag>())
            Debug.Log("Enemy");
            //collision.gameObject.GetComponent<Rigidbody>().AddForce(-transform.forward * _speed);
    }

}
