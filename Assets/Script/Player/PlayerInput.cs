using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    [Header("Input Actions References")]
    [SerializeField] InputActionReference _moveAction;
    [SerializeField] InputActionReference _LookAction;
    [SerializeField] InputActionReference _jumpAction;
    [SerializeField] InputActionReference _sprintAction;
    

    // Events for input actions
    public event Action<Vector2> OnMove;
    public event Action<Vector2> OnLook;
    public event Action OnJump;
    public event Action<bool> OnSprint;
    
    private void Start()
    {
        _moveAction.action.Enable();
        _LookAction.action.Enable();
        _jumpAction.action.Enable();
        _sprintAction.action.Enable();

        _moveAction.action.performed += HandleMove;
        _moveAction.action.canceled += HandleMoveCanceled;

        _LookAction.action.performed += HandleLook;
        // _LookAction.action.canceled += HandleLookCanceled;
        
        _jumpAction.action.performed += HandleJump;

        _sprintAction.action.started += HandleSprint;
        _sprintAction.action.canceled += HandleSprintCanceled;
    }

    private void OnDestroy()
    {
        _moveAction.action.performed -= HandleMove;
        _moveAction.action.canceled -= HandleMoveCanceled;
        
        _LookAction.action.performed -= HandleLook;
        // _LookAction.action.canceled -= HandleLookCanceled;
        
        _jumpAction.action.performed -= HandleJump;
        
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
        Vector2 lookInput = context.ReadValue<Vector2>();
        OnLook?.Invoke(lookInput);
    }

    private void HandleJump(InputAction.CallbackContext context)
    {
        OnJump?.Invoke();
    }
}