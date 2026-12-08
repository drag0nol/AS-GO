using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class MouseLock : MonoBehaviour
{
    [SerializeField] private InputActionReference _unlock;
    [SerializeField] private InputActionReference _lock;


    private void OnDisable()
    {
        _unlock.action.Disable();
        _lock.action.Disable();
        
        _unlock.action.performed -= UnlockCursor;
        _lock.action.performed -= LockCursor;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

    }
    private void OnEnable()
    {
        _unlock.action.Enable();
        _lock.action.Enable();
        
        _unlock.action.performed += UnlockCursor;
        _lock.action.performed += LockCursor;

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void LockCursor(InputAction.CallbackContext obj)
    {
        // Debug.Log("mousedown");
        
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void UnlockCursor(InputAction.CallbackContext obj)
    {
        // Debug.Log("UnlockCursor");
        
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
