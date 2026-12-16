using UnityEngine;

public class EnemyShooter : MonoBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private float _fireRate = 1f;
    [SerializeField] private int _bulletsPerShot = 1;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private Transform _bulletSpawn;

    [Header("Sight")]
    [SerializeField] private float _sightRange = 30f;

    private Transform _player;
    private float _nextShotTime;

    void Start()
    {
        _player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Update()
    {
        if (Time.time < _nextShotTime) return;
        if (!HasPlayerInSight()) return;

        FireBullet();
        _nextShotTime = Time.time + _fireRate;
    }

    bool HasPlayerInSight()
    {
        Vector3 origin = _bulletSpawn.position;
        Vector3 target = _player.position;
        Vector3 toTarget = target - origin;
        float distance = toTarget.magnitude;

        if (distance > _sightRange)
        {
            Debug.Log("Sight: trop loin " + distance, this);
            return false;
        }
        if (distance < 0.01f) return true;

        RaycastHit[] hits = Physics.RaycastAll(origin, toTarget / distance, distance, ~0, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<EnemyTag>()) continue;
            if (hit.collider.GetComponentInParent<PlayerReferences>()) continue;
            Debug.Log("Sight: bloque par " + hit.collider.name + " layer " + hit.collider.gameObject.layer, hit.collider);
            return false;
        }

        Debug.Log("Player un sight");
        return true;
    }

    void FireBullet()
    {
        Debug.Log("FireBullet");
        for (int i = _bulletsPerShot; i > 0; i--)
        {
            Instantiate(_bulletPrefab, _bulletSpawn.position, _bulletSpawn.rotation);
        }
    }
}
