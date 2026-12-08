using UnityEngine;

public class MoveFeedback : MonoBehaviour
{
    [SerializeField] Transform eyes;
    [SerializeField] Rigidbody body;
    [Tooltip("Vertical amplitude in metres at full running speed.")]
    [SerializeField, Min(0f)] float maxBobHeight = 0.05f;
    [Tooltip("Horizontal distance in metres for one complete oscillation.")]
    [SerializeField, Min(0.1f)] float bobCycleDistance = 2f;

    float restEyeHeight;
    float bobPhase;
    float bobStrength;

    void Awake()
    {
        if (eyes == null || body == null)
        {
            Debug.LogWarning("Assign the eye pivot and player Rigidbody to enable movement feedback.", this);
            enabled = false;
            return;
        }
        restEyeHeight = eyes.localPosition.y;
    }

    internal void UpdateHeadBob(bool grounded, float fullSpeed)
    {
        if (!isActiveAndEnabled)
            return;

        Vector3 velocity = grounded ? body.linearVelocity : Vector3.zero;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        float targetStrength = speed > 0.05f && fullSpeed > 0f ? Mathf.Clamp01(speed / fullSpeed) : 0f;
        if (targetStrength == 0f && bobStrength == 0f)
            return;

        bobStrength = Mathf.MoveTowards(bobStrength, targetStrength, 10f * Time.deltaTime);
        if (targetStrength > 0f)
            bobPhase = Mathf.Repeat(bobPhase + speed * Time.deltaTime / bobCycleDistance, 1f);
        else if (bobStrength == 0f)
            bobPhase = 0f;

        ApplyOffset(Mathf.Sin(2f * Mathf.PI * bobPhase) * maxBobHeight * bobStrength);
    }

    internal void ResetHeadBob()
    {
        if (bobStrength == 0f)
            return;
        bobPhase = bobStrength = 0f;
        ApplyOffset(0f);
    }

    void OnDisable() => ResetHeadBob();

    void ApplyOffset(float offset)
    {
        Vector3 position = eyes.localPosition;
        position.y = restEyeHeight + offset;
        eyes.localPosition = position;
    }
}
