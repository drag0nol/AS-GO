using UnityEngine;

public class EnemyReferences : MonoBehaviour
{
    
    [SerializeField] private GameObject _enemyRoot;
    
    [SerializeField] private LifeSystem _lifeSystem;
    
    [SerializeField] private Rigidbody rigidBody;
    
    public GameObject EnemyRoot => _enemyRoot;
    
    public LifeSystem LifeSystem => _lifeSystem;
    
    public Rigidbody RigidBody => rigidBody;
    
}
