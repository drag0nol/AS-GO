using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class JetStreamLogic : MonoBehaviour
{
    [Header("Weapons Settings")]
    [SerializeField] private int _damage;
    [SerializeField] private float _fireRate;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private Transform _bulletSpawn;
    [SerializeField] private float _rayDistance;
    
    [Header("References")]
    [SerializeField] private InputActionReference _fireInput;
    [SerializeField] private PlayerMotor _playerMotor;
    
    [Header("Booleans")]
    [SerializeField] private bool _isReadyToFire = false;

    void Awake()
    {
        _fireInput.action.Enable();

        _fireInput.action.performed += Shoot;
        _fireInput.action.canceled += CancelShoot;
    }
    
    void Reset()
    {
        _damage = 15;
        _fireRate = 20f;
        _rayDistance = 50f;
    }

    void Start()
    {
        _damage = 15;
        _fireRate = 20f;
        _rayDistance = 50f;
    }

    void OnDestroy()
    {
        _fireInput.action.performed -= Shoot;
        _fireInput.action.canceled -= CancelShoot;
    }

    private void Update()
    {
        RaycastHit hit;

        if (Physics.Raycast(_bulletSpawn.position, transform.forward, out hit, _rayDistance))
        {
            Debug.DrawRay(_bulletSpawn.position, transform.forward * hit.distance, Color.lightSlateBlue);
            Debug.DrawRay(_bulletSpawn.position, _bulletSpawn.forward * hit.distance, Color.lawnGreen);
            
            //scan depuis moi quand hit start from hands TO hitPoint
        }
    }

    async void Shoot(InputAction.CallbackContext context)
    {
        if (!_isReadyToFire) return;
        _isReadyToFire = false;

        RaycastHit hit;
        
        if (Physics.Raycast(_bulletSpawn.position, transform.forward, out hit, _rayDistance))
            if (hit.collider.gameObject.GetComponent<EnemyTag>())
                FireBullet(hit.point);

        await Awaitable.WaitForSecondsAsync(_fireRate);
        _isReadyToFire = true;
    }

    void CancelShoot(InputAction.CallbackContext context)
    {
        _isReadyToFire = true;
    }
    
    void FireBullet(Vector3 hitPos)
    {
            // var spawnPos = new Vector3(
            //     (hitPos.x - _bulletSpawn.transform.position.x) * 0.5f,
            //     (hitPos.y - _bulletSpawn.transform.position.y) * 0.5f,
            //     (hitPos.z - _bulletSpawn.transform.position.z) * 0.5f);
            //
            // Instantiate(_bulletPrefab, (spawnPos), _bulletPrefab.gameObject.transform.rotation);
            //
            // Debug.Log(spawnPos + "spawnPos" + hitPos + "hit" + _bulletSpawn.position);
            
            Vector3 pos = Vector3.Lerp(_bulletSpawn.position,hitPos,(float)0.5);
            GameObject segObj = (GameObject)Instantiate(_bulletPrefab);
            segObj.transform.position = pos;
            segObj.transform.LookAt(hitPos);
            
            Vector3 newScale = segObj.transform.localScale;
            newScale.z = Vector3.Distance(_bulletSpawn.position,hitPos) * 5 + 0.5f;
            segObj.transform.localScale = newScale;
            
            /*
             * calculer le centre du ray
             * instanciate un cylindre au centre et le scale de Raydist/2
             */

            /*
             *
m_transform = GetComponent<Transform>();
private void Update()
{
    ShootLaser();
}
void ShootLaser()
{
    if (Physics2D. Raycast (m_transform.position, transform.right))
    {
        RaycastHit2D _hit = Physics2D. Raycast(laserFirePoint.position, transform.right);
        Draw2DRay (laserFirePoint.position, _hit.point);
    }
    else
    {
        Draw2DRay (laserFirePoint.position, laserFirePoint.transform.right* defDistanceRay);
    }
}
void Draw2DRay (Vector2 startPos, Vector2 endPos)
{
    m_lineRenderer.SetPosition(0, startPos);
    m_lineRenderer.SetPosition(1, endPos);
S}
             *
             */
        
    }
}
