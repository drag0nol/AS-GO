using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class JetStreamLogic : MonoBehaviour
{
    [SerializeField] private WeaponBrain _weaponBrain;
    [SerializeField] private PlayerReferences _player;
    [SerializeField] private PsybeamVfx _beam;
    [SerializeField] private Transform _startPos;
    [SerializeField] private Animator _characterAnimator;
    [SerializeField] private Vector3 _poseOffset = new(0f, -0.13f, 0.06f);

    [SerializeField, Min(1f)] private float _rayDistance = 50f;
    [SerializeField, Min(1)] private int _damage = 15;
    [SerializeField, Min(0f)] private float _pushAcceleration = 35f;

    private readonly Dictionary<LifeSystem, double> _nextDamage = new();
    private RaycastHit[] _hits = new RaycastHit[8];
    private Vector3 _defaultPosition;
    private bool _firing;
    private double _started;

    private void OnEnable()
    {
        _weaponBrain.LeftWeaponTrigger += Shoot;
        _weaponBrain.RightWeaponTrigger += Shoot;

        if (!_characterAnimator) return;
        _defaultPosition = _characterAnimator.transform.localPosition;
        _characterAnimator.transform.localPosition = _defaultPosition + _poseOffset;
        _characterAnimator.ResetTrigger("shoot_G");
        _characterAnimator.ResetTrigger("shoot_D");
        PlayHands("Pose JetStream");
    }

    private void OnDisable()
    {
        _weaponBrain.LeftWeaponTrigger -= Shoot;
        _weaponBrain.RightWeaponTrigger -= Shoot;
        StopShot();

        if (!_characterAnimator) return;
        _characterAnimator.transform.localPosition = _defaultPosition;
        PlayHands("Pose Shot");
    }

    private void PlayHands(string state)
    {
        if (!_characterAnimator || !_characterAnimator.isActiveAndEnabled) return;
        _characterAnimator.Play("Bras gauche." + state, _characterAnimator.GetLayerIndex("Bras gauche"), 0f);
        _characterAnimator.Play("Bras droit." + state, _characterAnimator.GetLayerIndex("Bras droit"), 0f);
    }

    private void Shoot()
    {
        if (_firing || Time.timeScale == 0f) return;
        _started = Time.timeAsDouble;
        _firing = true;
        PlayHands("JetStream Charge");
        if (NetworkPlayer.Local) NetworkPlayer.Local.ReportBeam(true);
    }

    private void StopShot()
    {
        if (_firing && NetworkPlayer.Local) NetworkPlayer.Local.ReportBeam(false);
        _firing = false;
        _nextDamage.Clear();
        _beam.gameObject.SetActive(false);
    }

    private void FixedUpdate()
    {
        if (!_firing) return;
        double now = Time.fixedTimeAsDouble;
        float elapsed = (float)(now - _started);
        if (elapsed < _beam.ChargeSeconds) return;
        if (elapsed >= _beam.ChargeSeconds + _beam.BeamSeconds)
        {
            StopShot();
            return;
        }

        Trace(out RaycastHit hit);
        if (!hit.collider) return;

        Rigidbody body = hit.rigidbody;
        LifeSystem life = hit.collider.GetComponentInParent<LifeSystem>();
        if (!life && body) life = body.GetComponentInChildren<LifeSystem>();
        if (!life || life.IsDead) return;

        if (body && !body.isKinematic)
            body.AddForce(_startPos.forward * _pushAcceleration, ForceMode.Acceleration);

        if (_nextDamage.TryGetValue(life, out double next) && now + 0.000001 < next) return;
        _nextDamage[life] = now + 1.0;
        life.TakeDamage(_damage);
    }

    private void LateUpdate()
    {
        if (!_firing) return;
        float elapsed = (float)(Time.timeAsDouble - _started);
        if (elapsed >= _beam.ChargeSeconds + _beam.BeamSeconds)
        {
            StopShot();
            return;
        }

        float distance = Trace(out _);
        if (_beam.gameObject.activeSelf != (distance > 0f)) _beam.gameObject.SetActive(distance > 0f);
        if (distance <= 0f) return;
        _beam.transform.SetPositionAndRotation(_startPos.position, _startPos.rotation);
        _beam.SampleFrame(elapsed, distance);
    }

    private float Trace(out RaycastHit hit)
    {
        Vector3 origin = _startPos.position;
        Vector3 toStart = origin - _player.transform.position;
        if (FirstHit(new Ray(_player.transform.position, toStart), toStart.magnitude, out _))
        {
            hit = default;
            return 0f;
        }
        Ray ray = new Ray(origin, _startPos.forward);
        return FirstHit(ray, _rayDistance, out hit) ? hit.distance : _rayDistance;
    }

    private bool FirstHit(Ray ray, float range, out RaycastHit nearest)
    {
        int count;
        while ((count = Physics.RaycastNonAlloc(ray, _hits, range,
                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) == _hits.Length)
            System.Array.Resize(ref _hits, _hits.Length * 2);

        nearest = default;
        for (int i = 0; i < count; i++)
        {
            RaycastHit candidate = _hits[i];
            if (candidate.collider.transform.IsChildOf(_player.transform)) continue;
            if (candidate.collider.GetComponentInParent<PlayerTag>()) continue; // no friendly fire
            if (!nearest.collider || candidate.distance < nearest.distance) nearest = candidate;
        }
        return nearest.collider != null;
    }
}
