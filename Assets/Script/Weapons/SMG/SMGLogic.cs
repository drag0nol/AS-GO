using System.Collections;
using UnityEngine;

public class SMGLogic : MonoBehaviour
{
    private const int MagazineSize = 35;
    private const float DefaultReloadTime = 2.5f;

    [Header("Weapons Settings")]
    [SerializeField, Min(0.01f)] private float _fireRate = 0.05f;
    [SerializeField, Min(0f)] private float _reloadTime = DefaultReloadTime;
    [SerializeField, Min(1)] private int _bulletsPerShot = 1;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private Transform _bulletSpawn;

    [Header("References")]
    [SerializeField] private WeaponBrain _weaponBrain;

    private Animator _characterAnimator;
    private Coroutine _burst;
    private bool _leftHeld, _rightHeld;

    private void Awake()
    {
        var player = GetComponentInParent<PlayerReferences>();
        if (player) _characterAnimator = player.GetComponentInChildren<Animator>(true);
    }

    private void OnEnable()
    {
        if (_weaponBrain)
        {
            _weaponBrain.LeftWeaponTrigger += PressLeft;
            _weaponBrain.LeftWeaponTriggerEnd += ReleaseLeft;
            _weaponBrain.RightWeaponTrigger += PressRight;
            _weaponBrain.RightWeaponTriggerEnd += ReleaseRight;
        }

        if (!_characterAnimator) return;
        _characterAnimator.ResetTrigger("shoot_G");
        _characterAnimator.ResetTrigger("shoot_D");
        PlayHands("Pose Rafale");
    }

    private void OnDisable()
    {
        if (_weaponBrain)
        {
            _weaponBrain.LeftWeaponTrigger -= PressLeft;
            _weaponBrain.LeftWeaponTriggerEnd -= ReleaseLeft;
            _weaponBrain.RightWeaponTrigger -= PressRight;
            _weaponBrain.RightWeaponTriggerEnd -= ReleaseRight;
        }

        _leftHeld = _rightHeld = false;
        StopBurst();
        PlayHands("Pose Shot");
    }

    private void PressLeft() => SetTrigger(ref _leftHeld, true);
    private void PressRight() => SetTrigger(ref _rightHeld, true);
    private void ReleaseLeft() => SetTrigger(ref _leftHeld, false);
    private void ReleaseRight() => SetTrigger(ref _rightHeld, false);

    private void SetTrigger(ref bool held, bool pressed)
    {
        held = pressed && Time.timeScale > 0f;
        if (_leftHeld || _rightHeld)
        {
            if (_burst == null)
                _burst = StartCoroutine(FireWhileHeld());
        }
        else if (_burst != null)
        {
            StopBurst();
            PlayHands("Pose Rafale");
        }
    }

    private void StopBurst()
    {
        if (_burst == null) return;
        StopCoroutine(_burst);
        _burst = null;
    }

    private IEnumerator FireWhileHeld()
    {
        var reload = new WaitForSeconds(_reloadTime > 0f ? _reloadTime : DefaultReloadTime);
        while (true)
        {
            // Let the full two-hand recoil loop play across consecutive shots.
            PlayHands("rafale");
            double nextShot = Time.timeAsDouble;
            for (int round = 0; round < MagazineSize; round++)
            {
                for (int i = 0; i < _bulletsPerShot; i++)
                    Instantiate(_bulletPrefab, _bulletSpawn.position, _bulletSpawn.rotation);

                // Schedule from the start of the magazine so frame rounding doesn't accumulate.
                nextShot += _fireRate;
                do { yield return null; } while (Time.timeAsDouble + 0.000001 < nextShot);
            }

            PlayHands("Pose Rafale");
            yield return reload;
        }
    }

    private void PlayHands(string state)
    {
        if (!_characterAnimator || !_characterAnimator.isActiveAndEnabled) return;
        _characterAnimator.Play("Bras gauche." + state, _characterAnimator.GetLayerIndex("Bras gauche"), 0f);
        _characterAnimator.Play("Bras droit." + state, _characterAnimator.GetLayerIndex("Bras droit"), 0f);
    }
}
