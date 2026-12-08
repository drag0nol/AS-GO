using UnityEngine;
using NaughtyAttributes;

public class MoveSystem : MonoBehaviour
{
    [SerializeField] Transform target;
    [Tooltip("Optional physics body for horizontal movement with collisions and gravity.")]
    [SerializeField] Rigidbody body;

    [SerializeField, ReadOnly] float speed;
    [SerializeField, ReadOnly] Vector3 _direction;

    public float Speed { get => speed; set => speed = value; }

    public Vector3 Direction
    {
        get => _direction;
        set => _direction = value.normalized;
    }

    void Reset()
    {
        target = transform;
        speed = 2;
        _direction = Vector3.zero;
    }

    void Start()
    {
        ValidateSettings();
    }

    void ValidateSettings()
    {
        if (target != null || body != null)
            return;

        Debug.LogError("MoveSystem: assign a Target in the Inspector to enable movement.", this);
        enabled = false;
    }

    public void Update()
    {
        if (body == null && _direction != Vector3.zero)
            Displace(_direction * speed * Time.deltaTime);
    }

    void FixedUpdate()
    {
        if (body == null || body.isKinematic)
            return;

        Vector3 velocity = _direction * speed;
        velocity.y = body.linearVelocity.y;
        body.linearVelocity = velocity;
    }

    internal void Stop()
    {
        Direction = Vector3.zero;
        Speed = 0f;
        if (body != null && body.gameObject.activeInHierarchy && !body.isKinematic)
            body.linearVelocity = Vector3.up * body.linearVelocity.y;
    }

    internal void Displace(Vector3 offset)
    {
        if (isActiveAndEnabled && target != null)
            target.Translate(offset, Space.World);
    }
}
