using UnityEngine;

public class Enemyreferences : MonoBehaviour
{
    
    [SerializeField] private GameObject _enemyRoot;
    
    [SerializeField] private LifeSystem _lifeSystem;
    
    public GameObject EnemyRoot => _enemyRoot;
    
    public LifeSystem LifeSystem => _lifeSystem;
    
}
