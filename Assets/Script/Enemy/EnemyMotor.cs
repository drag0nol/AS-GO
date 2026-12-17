using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class EnemyMotor : MonoBehaviour
{
    [SerializeField] private EnemyReferences _eReferences;
    
    [SerializeField] private float _moveSpeed;
    [SerializeField] private float _moveSpeedVariation;
    [SerializeField] private float _maxSpeed;
    [SerializeField] private float _maxSpeedVariation;
    
    [SerializeField] private float _rotationSpeed;
    [SerializeField] private float _matchWindow;

    [SerializeField] private float scaleVariation;
    
    [SerializeField] private Transform _playerPosition;

    private void Awake()
    {
        _playerPosition = GameObject.FindGameObjectWithTag("Player").transform;
    }

    private void Start()
    {
        _eReferences.LifeSystem.OnDeath += DeathHandle;
        
        
        _moveSpeed *= 1 + Random.Range(-_moveSpeedVariation, _moveSpeedVariation);  
        _maxSpeed *= 1 + Random.Range(-_maxSpeedVariation, _maxSpeedVariation);  
        _eReferences.transform.localScale *= 1 + Random.Range(-scaleVariation, scaleVariation);
    }

    private void OnDestroy()
    {
        _eReferences.LifeSystem.OnDeath -= DeathHandle;
    }

    private void DeathHandle()
    {
        if (!enabled) return;
        enabled = false;

        foreach (EnemyShooter shooter in _eReferences.EnemyRoot.GetComponentsInChildren<EnemyShooter>())
            shooter.enabled = false;

        Animator animator = _eReferences.EnemyRoot.GetComponentInChildren<Animator>();
        if (animator) animator.enabled = false;
    }

    void FixedUpdate()
    {
        Rigidbody rb = _eReferences.RigidBody;
        Vector3 toPlayer = _playerPosition.position - rb.position;

        if (toPlayer.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(toPlayer);
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, targetRot, _rotationSpeed * Time.fixedDeltaTime));
        }

        Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
        Vector3 targetVel = flat.normalized * _maxSpeed;

        if (Mathf.Abs(toPlayer.y) > _matchWindow)
            targetVel.y = Mathf.Sign(toPlayer.y) * _maxSpeed;

        Vector3 vel = rb.linearVelocity;
        Vector3 newVel = Vector3.MoveTowards(vel, targetVel, _moveSpeed * Time.fixedDeltaTime);
        rb.AddForce(newVel - vel, ForceMode.VelocityChange);
    }
}
