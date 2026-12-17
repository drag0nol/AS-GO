using System.Collections;
using UnityEngine;
public sealed class AkimboLogicRight : AkimboLogic
{
    
    [Header("Booleans")]
    [SerializeField] private bool _isReadyToFire = true;
    
    protected override bool LeftHand => false;
    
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
        if (!_isReadyToFire) return;
        
        _isReadyToFire = false;
        
        FireBullet();    
        await Awaitable.WaitForSecondsAsync(_fireRate);
        
        _isReadyToFire = true;
    }

    void CancelShoot()
    {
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
