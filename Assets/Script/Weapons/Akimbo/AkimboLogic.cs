using System.Collections;
using UnityEngine;

public class AkimboLogic : MonoBehaviour
{
    [Header("Weapons Settings")]
    [SerializeField, Min(0.01f)] protected float _fireRate = 0.3f;
    [SerializeField, Min(1)] protected int _bulletsPerShot = 1;
    [SerializeField] protected GameObject _bulletPrefab;
    [SerializeField] protected Transform _bulletSpawn;

    [Header("References")]
    [SerializeField] protected WeaponBrain _weaponBrain;
    [SerializeField] protected Animator _characterAnimator;

    protected virtual bool LeftHand => true;
    private Coroutine _sequence;

    protected void OnEnable()
    {
        if (!_weaponBrain) return;
        if (LeftHand)
        {
            _weaponBrain.LeftWeaponTrigger += Shoot;
            _weaponBrain.LeftWeaponTriggerEnd += CancelShoot;
        }
        else
        {
            _weaponBrain.RightWeaponTrigger += Shoot;
            _weaponBrain.RightWeaponTriggerEnd += CancelShoot;
        }
    }

    protected void OnDisable()
    {
        CancelShoot();
        if (!_weaponBrain) return;
        if (LeftHand)
        {
            _weaponBrain.LeftWeaponTrigger -= Shoot;
            _weaponBrain.LeftWeaponTriggerEnd -= CancelShoot;
        }
        else
        {
            _weaponBrain.RightWeaponTrigger -= Shoot;
            _weaponBrain.RightWeaponTriggerEnd -= CancelShoot;
        }
    }

    private void Shoot()
    {
        if (_sequence == null && Time.timeScale > 0f)
            _sequence = StartCoroutine(FireWhileHeld());
    }

    private void CancelShoot()
    {
        if (_sequence == null) return;
        StopCoroutine(_sequence);
        _sequence = null;
    }

    private IEnumerator FireWhileHeld()
    {
        var delay = new WaitForSeconds(_fireRate);
        while (true)
        {
            if (_characterAnimator)
                _characterAnimator.SetTrigger(LeftHand ? "shoot_G" : "shoot_D");

            for (int i = 0; i < _bulletsPerShot; i++)
            {
                Instantiate(_bulletPrefab, _bulletSpawn.position, _bulletSpawn.rotation);
                if (NetworkPlayer.Local) NetworkPlayer.Local.ReportShot(SHOT_TYPE.AKIMBO, _bulletSpawn, LeftHand);
            }

            yield return delay;
        }
    }
}
