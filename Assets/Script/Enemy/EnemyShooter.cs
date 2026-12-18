using UnityEngine;

public class EnemyShooter : MonoBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private float _fireRate = 1f;
    [SerializeField] private int _bulletsPerShot = 1;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private Transform _bulletSpawn;
    [SerializeField, Min(0.01f)] private float _projectileScale = 2f;

    [Header("Animation")]
    [SerializeField] private string _shootTrigger;

    [Header("Sight")]
    [SerializeField] private float _sightRange = 30f;

    private NetworkEnemy _network;
    private Animator _animator;
    private AxolotlColor _appearance;
    private float _nextShotTime;

    void Awake()
    {
        _appearance = GetComponentInParent<AxolotlColor>();
        _network = GetComponentInParent<NetworkEnemy>();
        EnemyReferences refs = GetComponentInParent<EnemyReferences>();
        Transform root = refs ? refs.EnemyRoot.transform : transform;
        _animator = root.GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (Time.timeScale == 0f || Time.time < _nextShotTime) return;
        Vector3 origin = _bulletSpawn.position;
        Transform target = NetworkPlayer.NearestTarget(origin);
        if (!target) return;
        Vector3 toPlayer = target.position - origin;
        if (!HasPlayerInSight(origin, toPlayer)) return;

        Quaternion aim = toPlayer.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(toPlayer)
            : _bulletSpawn.rotation;
        PlayShot(origin, aim);
        if (_network) _network.BroadcastShot(this, origin, aim);
        _nextShotTime = Time.time + _fireRate;
    }

    bool HasPlayerInSight(Vector3 origin, Vector3 toTarget)
    {
        float distance = toTarget.magnitude;

        if (distance > _sightRange)
        {
            return false;
        }
        if (distance < 0.01f) return true;

        RaycastHit[] hits = Physics.RaycastAll(origin, toTarget / distance, distance, ~0, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<EnemyTag>()) continue;
            if (hit.collider.GetComponentInParent<PlayerTag>()) continue;
            return false;
        }

        return true;
    }

    public void PlayShot(Vector3 origin, Quaternion aim)
    {
        if (_animator && _animator.enabled && !string.IsNullOrEmpty(_shootTrigger))
            _animator.SetTrigger(_shootTrigger);

        for (int i = _bulletsPerShot; i > 0; i--)
        {
            var shot = Instantiate(_bulletPrefab, origin, aim);
            shot.transform.localScale *= _projectileScale;
            if (_appearance) _appearance.Skin?.ApplyEffects(shot);
        }
    }
}
