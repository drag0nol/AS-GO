using UnityEngine;

[DisallowMultipleComponent]
public sealed class FirstPersonCameraPlayer : MonoBehaviour
{
    [SerializeField] Transform yawPivot;
    [SerializeField] Transform eyes;
    [SerializeField, Min(0f)] float mouseDegreesPerPixel = 0.12f;
    [SerializeField, Min(0f)] float stickDegreesPerSecond = 160f;
    [SerializeField, Range(1f, 89f)] float pitchLimit = 85f;

    float pitch;

    internal Quaternion Heading => yawPivot.rotation;

    void Awake()
    {
        pitch = Mathf.DeltaAngle(0f, eyes.localEulerAngles.x);
    }

    internal void Look(Vector2 input, bool pointer)
    {
        if (!isActiveAndEnabled)
            return;

        float sensitivity = pointer ? mouseDegreesPerPixel : stickDegreesPerSecond * Time.deltaTime;
        Vector2 degrees = input * sensitivity;
        yawPivot.Rotate(0f, degrees.x, 0f);
        pitch = Mathf.Clamp(pitch - degrees.y, -pitchLimit, pitchLimit);
        eyes.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }
}
