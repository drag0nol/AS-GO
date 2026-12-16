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
    [SerializeField] private Animator _characterAnimator;
    [SerializeField] private bool _leftHand;
    
    [Header("Booleans")]
    [SerializeField] private bool _isReadyToFire = true;
    [SerializeField] private bool _isAutomatic = false;

    void OnEnable()
    {
        _fireInput.action.Enable();

        _fireInput.action.performed += Shoot;
        _fireInput.action.canceled += CancelShoot;
    }
    
    void Reset()
    {
        _damage = 15;
        _fireRate = 0.3f;
        _spread = 30f;
        _bulletsPerShot = 1;
    }

    void Start()
    {
        _damage = 15;
        _fireRate = 0.3f;
        _spread = 30f;
        _bulletsPerShot = 1;
    }

    void OnDisable()
    {
        _isAutomatic = false;
        _fireInput.action.performed -= Shoot;
        _fireInput.action.canceled -= CancelShoot;
    }
    
    async void Shoot(InputAction.CallbackContext context)
    {
        if (!_isReadyToFire) return;
        
        _isReadyToFire = false;
        _isAutomatic = true;
        
        while (_isAutomatic)
        {
            FireBullet();

            await Awaitable.WaitForSecondsAsync(_fireRate);
            _isReadyToFire = true;

            if (!_fireInput.action.inProgress) _isAutomatic = false;
        }
    }

    void CancelShoot(InputAction.CallbackContext context)
    {
        _isAutomatic = false;
    }
    
    void FireBullet()
    {
        if (_characterAnimator)
            _characterAnimator.SetTrigger(_leftHand ? "shoot_G" : "shoot_D");

        for (int i = _bulletsPerShot; i > 0; i--)
        {
            Instantiate(_bulletPrefab, _bulletSpawn.position, _bulletSpawn.rotation);
        }
    }
}
