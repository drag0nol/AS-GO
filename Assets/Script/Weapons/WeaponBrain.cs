using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponBrain : MonoBehaviour
{
    [SerializeField] private InputActionReference _leftAttackTrigger;
    [SerializeField] private InputActionReference _rightAttackTrigger;
    [SerializeField] private InputActionReference _switchLeftWeapon;
    [SerializeField] private InputActionReference _switchRightWeapon;
    [SerializeField] private GameObject _akimbo;
    [SerializeField] private GameObject _jetStream;

    public event Action LeftWeaponTrigger;
    public event Action RightWeaponTrigger;

    private void FireLeft(InputAction.CallbackContext context) => LeftWeaponTrigger?.Invoke();
    private void FireRight(InputAction.CallbackContext context) => RightWeaponTrigger?.Invoke();

    private void OnEnable()
    {
        _leftAttackTrigger.action.Enable();
        _rightAttackTrigger.action.Enable();
        _leftAttackTrigger.action.performed += FireLeft;
        _rightAttackTrigger.action.performed += FireRight;
        _switchLeftWeapon.action.Enable();
        _switchRightWeapon.action.Enable();
        _switchLeftWeapon.action.performed += SelectAkimbo;
        _switchRightWeapon.action.performed += SelectJetStream;
    }

    private void OnDisable()
    {
        _leftAttackTrigger.action.performed -= FireLeft;
        _rightAttackTrigger.action.performed -= FireRight;
        _switchLeftWeapon.action.performed -= SelectAkimbo;
        _switchRightWeapon.action.performed -= SelectJetStream;
    }

    private void SelectAkimbo(InputAction.CallbackContext context)
    {
        _jetStream.SetActive(false);
        _akimbo.SetActive(true);
    }

    private void SelectJetStream(InputAction.CallbackContext context)
    {
        _akimbo.SetActive(false);
        _jetStream.SetActive(true);
    }
}
