using UnityEngine;

[DisallowMultipleComponent]
public sealed class SprintPlayer : MonoBehaviour
{
    [SerializeField, Min(0f)] float sprintSpeed = 7f;

    internal float SprintSpeed => sprintSpeed;
    internal float GetSpeed(bool held, float walkSpeed) => held && isActiveAndEnabled ? sprintSpeed : walkSpeed;
}
