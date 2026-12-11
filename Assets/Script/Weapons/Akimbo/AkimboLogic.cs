using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class AkimboLogic : MonoBehaviour
{
    [Header("Weapons Settings")]
    [SerializeField] private int _damage;
    [SerializeField] private float _fireRate, _spread;
    [SerializeField] private int _bulletsPerShot;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private Transform _bulletSpawn;
    
    [Header("References")]
    [SerializeField] private InputActionReference _fireInput;
    
    [Header("Booleans")]
    [SerializeField] private bool _isReadyToFire = true;

    void Awake()
    {
        _fireInput.action.Enable();

        _fireInput.action.performed += Shoot;
    }

    void Start()
    {
        _damage = 15;
        _fireRate = 0.1f;
        _spread = 30f;
        _bulletsPerShot = 1;
    }

    void OnDestroy()
    {
        _fireInput.action.performed -= Shoot;
    }
    
    async void Shoot(InputAction.CallbackContext context)
    {
        if (!_isReadyToFire) return;
        
        _isReadyToFire = false;

        FireBullet();
        
        await Awaitable.WaitForSecondsAsync(_fireRate);
        _isReadyToFire = true;
    }
    
    void FireBullet()
    {
        // Debug.Log("NTM RIDER");

        for (int i = _bulletsPerShot; i > 0; i--)
        {
            Instantiate(_bulletPrefab, _bulletSpawn.position, _bulletSpawn.rotation);
        }
    }
}
