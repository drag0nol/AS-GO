using UnityEngine;

[DisallowMultipleComponent]
public sealed class MovementPlayer : MonoBehaviour
{
    [SerializeField] MoveSystem motor;
    [SerializeField, Min(0f)] float walkSpeed = 4f;

    internal float WalkSpeed => walkSpeed;

    internal void Move(Vector2 input, Quaternion heading, float speed)
    {
        if (!isActiveAndEnabled)
            return;

        input = Vector2.ClampMagnitude(input, 1f);
        motor.Direction = heading * new Vector3(input.x, 0f, input.y);
        motor.Speed = speed * input.magnitude;
    }

    internal void Stop() => motor.Stop();
    void OnDisable() => Stop();
}
