using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class JetStreamLogic : MonoBehaviour
{
    [SerializeField] private WeaponBrain _weaponBrain;
    [SerializeField] private PlayerReferences _player;
    [SerializeField] private PsybeamVfx _beam;
    [SerializeField] private GameObject _arms;
    [SerializeField] private Transform _leftIndex, _rightIndex;
    [SerializeField, Range(0f, 0.5f)] private float _fingertipHeight = 0.36f;
    [SerializeField] private Transform _leftThumb, _rightThumb;
    [SerializeField] private AnimationClip _charge, _release;
    [SerializeField] private Renderer _staticArms;
    [SerializeField] private Renderer[] _placeholderArms = System.Array.Empty<Renderer>();

    [SerializeField, Min(1f)] private float _rayDistance = 50f;
    [SerializeField, Min(1)] private int _damage = 15;
    [SerializeField, Min(0f)] private float _pushAcceleration = 35f;

    private readonly Dictionary<LifeSystem, double> _nextDamage = new();
    private RaycastHit[] _hits = new RaycastHit[8];
    private bool _firing;
    private double _started;
    private readonly List<Renderer> _hiddenArms = new();
    private Transform View => _player.Camera ? _player.Camera.transform : _player.transform;
    private Vector3 Fingertips => (_leftIndex.position + _rightIndex.position) * 0.5f;

    private void HideArms(Renderer part)
    {
        if (!part || !part.enabled) return;
        _hiddenArms.Add(part);
        part.enabled = false;
    }

    private void OnEnable()
    {
        HideArms(_staticArms);
        foreach (var part in _placeholderArms) HideArms(part);
        _charge.SampleAnimation(_arms, 0f);
        AlignFingertips();
        _weaponBrain.LeftWeaponTrigger += Shoot;
        _weaponBrain.RightWeaponTrigger += Shoot;
    }

    private void OnDisable()
    {
        _weaponBrain.LeftWeaponTrigger -= Shoot;
        _weaponBrain.RightWeaponTrigger -= Shoot;
        foreach (var part in _hiddenArms)
            if (part) part.enabled = true;
        _hiddenArms.Clear();
        StopShot();
    }

    private void Shoot()
    {
        if (_firing || Time.timeScale == 0f) return;
        _started = Time.timeAsDouble;
        _firing = true;
    }

    private void StopShot()
    {
        _firing = false;
        _nextDamage.Clear();
        _beam.gameObject.SetActive(false);
        _charge.SampleAnimation(_arms, 0f);
        if (isActiveAndEnabled) AlignFingertips();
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

        // Sample the same hand pose for physics even when several steps run per frame.
        SampleHands(elapsed);
        Trace(out Ray ray, out RaycastHit hit);
        if (!hit.collider) return;

        Rigidbody body = hit.rigidbody;
        LifeSystem life = hit.collider.GetComponentInParent<LifeSystem>();
        if (!life && body) life = body.GetComponentInChildren<LifeSystem>();
        if (!life || life.IsDead) return;

        if (body && !body.isKinematic)
            body.AddForce(ray.direction * _pushAcceleration, ForceMode.Acceleration);

        // A brief miss or a second hitbox must not reset a target's cooldown.
        if (_nextDamage.TryGetValue(life, out double next) && now + 0.000001 < next) return;
        _nextDamage[life] = now + 1.0;
        life.TakeDamage(_damage);
    }

    private void LateUpdate()
    {
        if (!_firing)
        {
            AlignFingertips();
            return;
        }
        float elapsed = (float)(Time.timeAsDouble - _started);
        if (elapsed >= _beam.ChargeSeconds + _beam.BeamSeconds)
        {
            StopShot();
            return;
        }

        SampleHands(elapsed);
        float distance = Trace(out Ray ray, out _);
        if (_beam.gameObject.activeSelf != (distance > 0f)) _beam.gameObject.SetActive(distance > 0f);
        if (distance <= 0f) return;
        // Keep the glow just beyond the hands so the beam can be seen rising from the palms.
        float offset = Mathf.Min(0.05f, distance * 0.5f);
        _beam.transform.SetPositionAndRotation(ray.GetPoint(offset), Quaternion.LookRotation(ray.direction, transform.up));
        _beam.SampleFrame(elapsed, distance - offset);
    }

    private void SampleHands(float elapsed)
    {
        float shotTime = elapsed - _beam.ChargeSeconds;
        if (shotTime < 0f)
            _charge.SampleAnimation(_arms, _charge.length * elapsed / _beam.ChargeSeconds);
        else
            _release.SampleAnimation(_arms, _release.length * shotTime / _beam.BeamSeconds);
        AlignFingertips();
    }

    private void AlignFingertips()
    {
        // Keep the triangle low in the frame without cancelling the reach of the animation.
        Transform view = View;
        Vector3 tips = Fingertips;
        float depth = Vector3.Dot(tips - view.position, view.forward);
        Vector3 anchor = _player.Camera
            ? _player.Camera.ViewportToWorldPoint(new Vector3(0.5f, _fingertipHeight, depth))
            : view.position + view.forward * depth;
        _arms.transform.position += anchor - tips;
    }

    private float Trace(out Ray ray, out RaycastHit hit)
    {
        // Aim straight ahead independently of the hands' screen position.
        Transform view = View;
        Ray aim = new Ray(view.position, view.forward);
        // Both the visible beam and the damage ray start between the hands.
        Vector3 origin = (_leftThumb.position + _rightThumb.position) * 0.5f;
        Vector3 target = FirstHit(aim, _rayDistance, out RaycastHit aimed) ? aimed.point : aim.GetPoint(_rayDistance);
        Vector3 direction = target - origin;
        ray = new Ray(origin, direction);
        // Keep the hands from firing backwards or through cover when pressed against a wall.
        Vector3 toHands = origin - view.position;
        if (Vector3.Dot(direction, view.forward) <= 0f ||
            FirstHit(new Ray(view.position, toHands), toHands.magnitude, out _))
        {
            hit = default;
            return 0f;
        }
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
            if (!nearest.collider || candidate.distance < nearest.distance) nearest = candidate;
        }
        return nearest.collider != null;
    }
}
