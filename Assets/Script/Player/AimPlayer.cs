using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class AimPlayer : MonoBehaviour
{
    [SerializeField] CinemachineCamera normalCamera;
    [SerializeField] CinemachineCamera aimCamera;
    [SerializeField, Min(0f)] float aimSpeed = 2f;

    internal float MoveSpeed => aimSpeed;

    internal bool SetAiming(bool held)
    {
        bool aiming = isActiveAndEnabled && held;
        aimCamera.Priority.Value = normalCamera.Priority.Value + (aiming ? 1 : -1);
        return aiming;
    }

    void OnDisable() => SetAiming(false);
}
