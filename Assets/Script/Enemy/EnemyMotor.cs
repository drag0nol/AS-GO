using System.Collections;
using FisherStrike.Jade;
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
    
    [Header("Death")]
    [SerializeField, Min(0.01f)] private float _rollDuration = 0.65f;
    [SerializeField, Min(0.1f)] private float _riseSpeed = 4f;

    private Animator _animator;
    private bool _dead;

    private void Awake()
    {
        _eReferences.LifeSystem.OnDeath += DeathHandle;
        _animator = _eReferences.EnemyRoot.GetComponentInChildren<Animator>();
        if (_animator) _animator.updateMode = AnimatorUpdateMode.UnscaledTime;
    }

    private void Start()
    {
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
        if (_dead) return;
        _dead = true;
        enabled = false;

        foreach (EnemyShooter shooter in _eReferences.EnemyRoot.GetComponentsInChildren<EnemyShooter>())
            shooter.enabled = false;

        if (_animator) _animator.enabled = false;

        Rigidbody body = _eReferences.RigidBody;
        body.detectCollisions = false;
        body.isKinematic = true;

        // Multiplayer copies only stop here: the host moves the corpse for them.
        if (NetSession.IsReplica) return;

        Camera camera = Camera.main;
        float surface = camera && camera.TryGetComponent(out JadeUnderwater lake) ? lake.SurfaceHeight : 0f;
        StartCoroutine(FloatToSurface(body.transform, surface));
    }

    private IEnumerator FloatToSurface(Transform body, float surface)
    {
        Quaternion start = body.rotation;
        Vector3 heading = Vector3.ProjectOnPlane(body.forward, Vector3.up);
        if (heading.sqrMagnitude < 0.001f)
            heading = Vector3.Cross(body.right, Vector3.up);

        Quaternion bellyUp = Quaternion.LookRotation(heading, Vector3.down);
        for (float t = 0f; t < _rollDuration; t += Time.deltaTime)
        {
            body.rotation = Quaternion.Slerp(start, bellyUp, Mathf.SmoothStep(0f, 1f, t / _rollDuration));
            yield return null;
        }
        body.rotation = bellyUp;

        Vector3 position = body.position;
        float waterline = surface - 0.15f * body.lossyScale.y;
        float velocity = 0f;
        while (Mathf.Abs(waterline - position.y) > 0.01f)
        {
            position.y = Mathf.SmoothDamp(position.y, waterline, ref velocity, 0.45f, _riseSpeed);
            body.position = position;
            yield return null;
        }

        for (float t = 0f; ; t += Time.deltaTime)
        {
            position.y = waterline + 0.06f * Mathf.Sin(t * 2f);
            body.SetPositionAndRotation(position, bellyUp * Quaternion.AngleAxis(3f * Mathf.Sin(t * 1.5f), Vector3.forward));
            yield return null;
        }
    }

    void FixedUpdate()
    {
        Rigidbody rb = _eReferences.RigidBody;
        Transform target = NetworkPlayer.NearestTarget(rb.position);
        Vector3 toPlayer = target ? target.position - rb.position : Vector3.zero;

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
