using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    [Header("Input Actions References")]
    [SerializeField] InputActionReference _moveAction;
    [SerializeField] InputActionReference _LookAction;
    [SerializeField] InputActionReference _goUpAction;
    [SerializeField] InputActionReference _goDownAction;
    [SerializeField] InputActionReference _sprintAction;

    [SerializeField] private PlayerMotor _playerMotor;
    
    // Events for input actions
    public event Action<Vector2> OnMove;
    public event Action<Vector2, bool> OnLook;
    public event Action<bool> OnSprint;
    
    private void Start()
    {
        _moveAction.action.Enable();
        _LookAction.action.Enable();
        _goUpAction.action.Enable();
        _goDownAction.action.Enable();
        _sprintAction.action.Enable();

        _moveAction.action.performed += HandleMove;
        _moveAction.action.canceled += HandleMoveCanceled;

        _LookAction.action.performed += HandleLook;
        _LookAction.action.canceled += HandleLookCanceled;
        
        _goUpAction.action.started += EnableGoingUp;
        _goUpAction.action.canceled += DisableGoingUp;
        
        _goDownAction.action.started += EnableGoingDown;
        _goDownAction.action.canceled += DisableGoingDown;

        _sprintAction.action.started += HandleSprint;
        _sprintAction.action.canceled += HandleSprintCanceled;
    }

    private void OnDestroy()
    {
        _moveAction.action.performed -= HandleMove;
        _moveAction.action.canceled -= HandleMoveCanceled;
        
        _LookAction.action.performed -= HandleLook;
        _LookAction.action.canceled -= HandleLookCanceled;
        
        _goUpAction.action.started -= EnableGoingUp;
        _goUpAction.action.canceled -= DisableGoingUp;
        
        _goDownAction.action.started -= EnableGoingDown;
        _goDownAction.action.canceled -= DisableGoingDown;
        
        _sprintAction.action.started -= HandleSprint;
        _sprintAction.action.canceled -= HandleSprintCanceled;
    }

    void HandleSprint(InputAction.CallbackContext context)
    {
        OnSprint?.Invoke(true);
    }
    
    void HandleSprintCanceled(InputAction.CallbackContext context)
    {
        OnSprint?.Invoke(false);
    }

    private void HandleMove(InputAction.CallbackContext context)
    {
        Vector2 moveInput = context.ReadValue<Vector2>();
        OnMove?.Invoke(moveInput);
    }
    
    private void HandleMoveCanceled(InputAction.CallbackContext context)
    {
        OnMove?.Invoke(Vector2.zero);
    }
    
    private void HandleLook(InputAction.CallbackContext context)
    {
        OnLook?.Invoke(context.ReadValue<Vector2>(), context.control.device is Gamepad);
    }
    
    private void HandleLookCanceled(InputAction.CallbackContext context)
    {
        OnLook?.Invoke(Vector2.zero, context.control.device is Gamepad);
    }

    /*private void HandleGoUp(InputAction.CallbackContext context)
    {
        OnGoUp?.Invoke();
    }*/

    private void EnableGoingUp(InputAction.CallbackContext context)
    {
        _playerMotor.IsGoingUp = true;
        // Debug.Log("Going up start");
    }
    
    private void DisableGoingUp(InputAction.CallbackContext context)
    {
        _playerMotor.IsGoingUp = false;
        // Debug.Log("Going up stop");
    }
    
    private void EnableGoingDown(InputAction.CallbackContext context)
    {
        _playerMotor.IsGoingDown = true;
        // Debug.Log("Going down start");
    }
    
    private void DisableGoingDown(InputAction.CallbackContext context)
    {
        _playerMotor.IsGoingDown = false;
        // Debug.Log("Going down stop");
    }
}