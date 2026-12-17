using UnityEngine;

[DisallowMultipleComponent]
public sealed class HandLogic : MonoBehaviour
{
    [SerializeField] private GameObject _slashPrefab;
    [SerializeField] private Transform _leftHand, _rightHand;
    [SerializeField, Min(0.01f)] private float _activeSeconds = 0.3f;

    private GameObject _leftSlash, _rightSlash;

    public void SlashLeft() => Swing(_leftHand, ref _leftSlash);
    public void SlashRight() => Swing(_rightHand, ref _rightSlash);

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

    private void Swing(Transform hand, ref GameObject current)
    {
        _fireRate = 0.5f;
        _bulletsPerShot = 1;
        Clear(ref current);
        current = Instantiate(_slashPrefab, hand, false);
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
            _weaponBrain.LeftWeaponTrigger += Shoot;
            _weaponBrain.LeftWeaponTriggerEnd += CancelShoot;
        }
        
    }

    void OnDisable()
    {
        if (_weaponBrain)
        {
            _weaponBrain.LeftWeaponTrigger -= Shoot;
            _weaponBrain.LeftWeaponTriggerEnd -= CancelShoot;
        }
        
        Clear(ref _leftSlash);
        Clear(ref _rightSlash);
    }
    

    void OnDestroy()
    {
        if (_weaponBrain)
        {
            _weaponBrain.LeftWeaponTrigger -= Shoot;
            _weaponBrain.LeftWeaponTriggerEnd -= CancelShoot;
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
