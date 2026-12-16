using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class SMGLogic : MonoBehaviour
{
    [Header("Weapons Settings")]
    [SerializeField] private float _fireRate;
    [SerializeField] private float _reloadTime;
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
        _fireRate = 0.05f;
        _bulletsPerShot = 1;
        _reloadTime = 3f;
    }

    void Start()
    {
        _fireRate = 0.05f;
        _bulletsPerShot = 1;
        _reloadTime = 2.5f;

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
        if (!_isReadyToFire) return;

        Debug.Log("fireStart");
        
        int bullets = 35;
        
        _isReadyToFire = false;
        _isAutomatic = true;
        
        while (_isAutomatic && bullets >= 0)
        {
            FireBullet();    
            await Awaitable.WaitForSecondsAsync(_fireRate);
            
            bullets--;
            
            if (bullets == 0 && _isAutomatic)
            {
                await Awaitable.WaitForSecondsAsync(_reloadTime);
                bullets = 35;
            }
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

        for (int i = _bulletsPerShot; i > 0; i--)
        {
            Instantiate(_bulletPrefab, _bulletSpawn.position, _bulletSpawn.rotation);
        }
    }
}
