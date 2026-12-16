using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class AkimboLogicRight : MonoBehaviour
{
    [Header("Weapons Settings")]
    [SerializeField] private float _fireRate;
    [SerializeField] private int _bulletsPerShot;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private Transform _bulletSpawn;
    
    [Header("References")]
    [SerializeField] private WeaponBrain _weaponBrain;
    
    [Header("Booleans")]
    [SerializeField] private bool _isReadyToFire = true;
    [SerializeField] private bool _isAutomatic = false;
    
    void Reset()
    {
        _fireRate = 0.3f;
        _bulletsPerShot = 1;
    }

    void Start()
    {
        _fireRate = 0.3f;
        _bulletsPerShot = 1;
        
        
    }

    void OnEnable()
    {
        if (_weaponBrain)
        {
            _weaponBrain.RightWeaponTrigger += Shoot;
            _weaponBrain.RightWeaponTriggerEnd += CancelShoot;
        }
        
    }

    void OnDisable()
    {
        if (_weaponBrain)
        {
            _weaponBrain.RightWeaponTrigger -= Shoot;
            _weaponBrain.RightWeaponTriggerEnd -= CancelShoot;
        }
        
    }
    

    void OnDestroy()
    {
        if (_weaponBrain)
        {
            _weaponBrain.RightWeaponTrigger -= Shoot;
            _weaponBrain.RightWeaponTriggerEnd -= CancelShoot;
        }
    }
    
    
    
    async void Shoot()
    {
        _isAutomatic = true;
        if (!_isReadyToFire) return;
        
        _isReadyToFire = false;
        
        while (_isAutomatic)
        {
            FireBullet();    
            await Awaitable.WaitForSecondsAsync(_fireRate);
        }
        
        _isReadyToFire = true;
    }

    void CancelShoot()
    {
        _isReadyToFire = true;
        _isAutomatic = false;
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
