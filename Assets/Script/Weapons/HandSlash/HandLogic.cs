using UnityEngine;

[DisallowMultipleComponent]
public sealed class HandLogic : MonoBehaviour
{
    [Header("Weapons Settings")]
    [SerializeField] private float _fireRate;
    [SerializeField] private int _bulletsPerShot;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private Transform _bulletSpawnLeft;
    [SerializeField] private Transform _bulletSpawnRight;
    
    [Header("References")]
    [SerializeField] private WeaponBrain _weaponBrain;
    
    [Header("Booleans")]
    [SerializeField] private bool _isReadyToFire = true;
    
    [SerializeField] private Transform _leftHand, _rightHand;
    [SerializeField, Min(0.01f)] private float _activeSeconds = 0.3f;

    private GameObject _leftSlash, _rightSlash;

    public void SlashLeft() => SwingLeft(_bulletSpawnLeft, ref _leftSlash);
    public void SlashRight() => SwingRight(_bulletSpawnRight, ref _rightSlash);

    void Reset()
    {
        _fireRate = 0.5f;
        _bulletsPerShot = 1;
    }

    void Start()
    {
        _fireRate = 0.5f;
        _bulletsPerShot = 1;
    }

    private void SwingLeft(Transform hand, ref GameObject current)
    {
        _fireRate = 0.5f;
        _bulletsPerShot = 1;
        Clear(ref current);
        current = Instantiate(_bulletPrefab, hand, false);
        // Follow the animated hand through the swing, including when both hands move.
        if (current.TryGetComponent(out Rigidbody body))
            body.isKinematic = true;
        Destroy(current, _activeSeconds);
    }
    
    private void SwingRight(Transform hand, ref GameObject current)
    {
        _fireRate = 0.5f;
        _bulletsPerShot = 1;
        Clear(ref current);
        current = Instantiate(_bulletPrefab, hand, false);
        // Follow the animated hand through the swing, including when both hands move.
        if (current.TryGetComponent(out Rigidbody body))
            body.isKinematic = true;
        Destroy(current, _activeSeconds);
    }

    private static void Clear(ref GameObject slash)
    {
        if (!slash) return;
        slash.SetActive(false);
        Destroy(slash);
        slash = null;
    }

    void OnEnable()
    {
        if (_weaponBrain)
        {
            _weaponBrain.LeftWeaponTrigger += ShootLeft;
            _weaponBrain.RightWeaponTrigger += ShootRight;
            _weaponBrain.LeftWeaponTriggerEnd += CancelShoot;
            _weaponBrain.RightWeaponTriggerEnd += CancelShoot;
        }
        
    }

    void OnDisable()
    {
        if (_weaponBrain)
        {
            _weaponBrain.LeftWeaponTrigger -= ShootLeft;
            _weaponBrain.RightWeaponTrigger -= ShootRight;
            _weaponBrain.LeftWeaponTriggerEnd -= CancelShoot;
            _weaponBrain.RightWeaponTriggerEnd -= CancelShoot;
        }
        
        Clear(ref _leftSlash);
        Clear(ref _rightSlash);
    }
    

    void OnDestroy()
    {
        if (_weaponBrain)
        {
            _weaponBrain.LeftWeaponTrigger -= ShootLeft;
            _weaponBrain.RightWeaponTrigger -= ShootRight;
            _weaponBrain.LeftWeaponTriggerEnd -= CancelShoot;
            _weaponBrain.RightWeaponTriggerEnd -= CancelShoot;
        }
    }

    async void ShootRight()
    {
        if (!_isReadyToFire) return;
        
        _isReadyToFire = false;
        
        FireBulletRight();    
        await Awaitable.WaitForSecondsAsync(_fireRate);
        
        _isReadyToFire = true;
    }


    async void ShootLeft()
    {
        if (!_isReadyToFire) return;
        
        _isReadyToFire = false;
        
        FireBulletLeft();
        await Awaitable.WaitForSecondsAsync(_fireRate);
        
        _isReadyToFire = true;
    }

    void CancelShoot()
    {
        _isReadyToFire = true;
    }
    
    void FireBulletLeft()
    {
        // Debug.Log("NTM RIDER");

        for (int i = _bulletsPerShot; i > 0; i--)
        {
            Instantiate(_bulletPrefab, _bulletSpawnLeft.position, _bulletSpawnLeft.rotation);
        }
    }
    void FireBulletRight()
    {
        // Debug.Log("NTM RIDER");

        for (int i = _bulletsPerShot; i > 0; i--)
        {
            Instantiate(_bulletPrefab, _bulletSpawnRight.position, _bulletSpawnRight.rotation);
        }
    }
        
}
