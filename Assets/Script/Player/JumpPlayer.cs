using UnityEngine;

[DisallowMultipleComponent]
public sealed class JumpPlayer : MonoBehaviour
{
    [SerializeField] SphereCollider groundTrigger;
    [SerializeField] LayerMask groundLayers = Physics.AllLayers;
    [SerializeField, Min(0f)] float jumpImpulse = 5f;
    [SerializeField, Range(0f, 89f)] float maxGroundAngle = 50f;
    [Tooltip("Time in seconds that a jump is still available after walking off a ledge.")]
    [SerializeField, Min(0f)] float coyoteTime = 0.12f;

    readonly RaycastHit[] contacts = new RaycastHit[16];
    Rigidbody body;
    bool requested;
    bool leavingGround;
    double lastGroundedTime = double.NegativeInfinity;

    internal bool IsGrounded { get; private set; }

    void Awake()
    {
        body = groundTrigger != null ? groundTrigger.attachedRigidbody : null;
        if (body != null && groundTrigger.isTrigger)
            return;

        Debug.LogError("Assign a ground trigger belonging to the player's Rigidbody.", this);
        enabled = false;
    }

    internal void RequestJump() => requested = isActiveAndEnabled;
    internal void CancelRequest() => requested = false;
    void OnDisable() => ResetGroundState();

    void ResetGroundState()
    {
        requested = false;
        leavingGround = false;
        IsGrounded = false;
        lastGroundedTime = double.NegativeInfinity;
    }

    void FixedUpdate()
    {
        if (body.isKinematic || !groundTrigger.enabled || !groundTrigger.gameObject.activeInHierarchy)
        {
            ResetGroundState();
            return;
        }

        bool supported = HasGroundContact();
        if (!supported || body.linearVelocity.y <= 0f)
            leavingGround = false;

        IsGrounded = supported && !leavingGround;
        double now = Time.fixedTimeAsDouble;
        if (IsGrounded)
            lastGroundedTime = now;

        if (!requested)
            return;

        requested = false;
        if (now - lastGroundedTime > coyoteTime)
            return;

        body.AddForce(Vector3.up * jumpImpulse, ForceMode.Impulse);
        lastGroundedTime = double.NegativeInfinity;
        leavingGround = true;
        IsGrounded = false;
    }

    bool HasGroundContact()
    {
        Bounds probe = groundTrigger.bounds;
        float radius = probe.extents.x;
        Vector3 origin = probe.center + Vector3.up * radius;
        int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, contacts, radius,
            groundLayers, QueryTriggerInteraction.Ignore);
        float minUp = Mathf.Cos(maxGroundAngle * Mathf.Deg2Rad);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = contacts[i];
            if (hit.rigidbody != body && hit.normal.y >= minUp)
                return true;
        }
        return false;
    }
}
