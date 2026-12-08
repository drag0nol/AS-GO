using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-10)]
[DisallowMultipleComponent]
public sealed class BrainPlayer : MonoBehaviour
{
    [SerializeField] MovementPlayer movement;
    [SerializeField] SprintPlayer running;
    [SerializeField] JumpPlayer jumping;
    [SerializeField] FirstPersonCameraPlayer view;
    [SerializeField] AimPlayer aiming;
    [SerializeField] MoveFeedback moveFeedback;

    InputAction move;
    InputAction sprint;
    InputAction look;
    InputAction jump;
    InputAction aim;
    bool wantsControl;
    bool hasFocus = true;
    CursorLockMode previousLock;
    bool previousVisibility;

    void Awake()
    {
        var player = InputSystem.actions.FindActionMap("Player", true);
        move = player.FindAction("Move", true);
        sprint = player.FindAction("Sprint", true);
        look = player.FindAction("Look", true);
        jump = player.FindAction("Jump", true);
        aim = player.FindAction("Aim", true);
    }

    void OnEnable()
    {
        previousLock = Cursor.lockState;
        previousVisibility = Cursor.visible;
        wantsControl = true;
        UpdateCursor();
    }

    void Update()
    {
        if (hasFocus && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            wantsControl = false;
            UpdateCursor();
        }
        else if (hasFocus && !wantsControl && Mouse.current?.leftButton.wasPressedThisFrame == true)
        {
            wantsControl = true;
            UpdateCursor();
        }

        bool playing = hasFocus && wantsControl && Time.timeScale > 0f;
        bool isAiming = aiming.SetAiming(playing && aim.IsPressed());
        if (playing)
            view.Look(look.ReadValue<Vector2>(), look.activeControl?.device is Pointer);
        float speed = isAiming ? aiming.MoveSpeed : running.GetSpeed(playing && sprint.IsPressed(), movement.WalkSpeed);
        movement.Move(playing ? move.ReadValue<Vector2>() : Vector2.zero, view.Heading, speed);
        if (playing && jump.WasPressedThisFrame())
            jumping.RequestJump();

        moveFeedback.UpdateHeadBob(playing && jumping.IsGrounded, Mathf.Max(movement.WalkSpeed, running.SprintSpeed));
    }

    void OnApplicationFocus(bool focused)
    {
        hasFocus = focused;
        if (!isActiveAndEnabled)
            return;
        UpdateCursor();
        if (!focused)
        {
            movement.Stop();
            jumping.CancelRequest();
            aiming.SetAiming(false);
        }
    }

    void UpdateCursor()
    {
        bool capture = wantsControl && hasFocus;
        Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !capture;
    }

    void OnDisable()
    {
        movement.Stop();
        jumping.CancelRequest();
        aiming.SetAiming(false);
        moveFeedback.ResetHeadBob();
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisibility;
    }
}
