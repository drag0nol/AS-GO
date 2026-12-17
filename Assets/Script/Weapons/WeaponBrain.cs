using System;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

internal enum WEAPON_TYPE
{
    AKIMBO,
    JETSTREAM,
    SMG,
    HANDSLASH,
    NONE
}

public class WeaponBrain : MonoBehaviour
{
    [Header("Fire Trigger Input")] 
    [SerializeField] private InputActionReference _leftAttackTrigger;
    [SerializeField] private InputActionReference _rightAttackTrigger;

    [Header("Switch Weapon Input")] 
    [SerializeField] private InputActionReference _switchLeftWeapon;
    [SerializeField] private InputActionReference _switchRightWeapon;
    
    [SerializeField] private InputActionReference _switchAkimbo;
    [SerializeField] private InputActionReference _switchJet;
    [SerializeField] private InputActionReference _switchSMG;
    [SerializeField] private InputActionReference _switchHandSlash;
    [SerializeField] private InputActionReference _switchNone;

    [Header("Brain Settings")] 
    [SerializeField] private List<GameObject> _weapons;
    [SerializeField] private GameObject _currentWeapon;
    [SerializeField] private WEAPON_TYPE _currentWeaponIndex;


    public event Action LeftWeaponTrigger;
    public event Action LeftWeaponTriggerEnd;
    
    public event Action RightWeaponTrigger;
    public event Action RightWeaponTriggerEnd;

    void Awake()
    {
        DisableWeapons();
    }
    
    void Start()
    {
        if (_switchLeftWeapon)
        {
            _switchLeftWeapon.action.started += SwitchLeft;
        }

        if (_switchRightWeapon)
        {
            _switchRightWeapon.action.started += SwitchRight;
        }

        if (_switchAkimbo)
            _switchAkimbo.action.performed += SetAkimbo;
        if (_switchJet)
            _switchJet.action.performed += SetJet;
        if (_switchSMG)
            _switchSMG.action.performed += SetSMG;
        if (_switchHandSlash)
            _switchHandSlash.action.performed += SetHANDSLASH;
        
        if (_leftAttackTrigger)
        {
            _leftAttackTrigger.action.performed += FireLeft;
            _leftAttackTrigger.action.canceled += StopFireLeft;
        }
        if (_rightAttackTrigger)
        {
            _rightAttackTrigger.action.performed += FireRight;
            _rightAttackTrigger.action.canceled += StopFireRight;
        }

    }

    private void OnDestroy()
    {
        if (_switchLeftWeapon)
        {
            _switchLeftWeapon.action.started -= SwitchLeft;
        }
        if (_switchRightWeapon)
        {
            _switchRightWeapon.action.started -= SwitchRight;
        }
        if (_switchAkimbo)
            _switchAkimbo.action.performed -= SetAkimbo;
        if (_switchJet)
            _switchJet.action.performed -= SetJet;
        if (_switchSMG)
            _switchSMG.action.performed -= SetSMG;
        if (_switchHandSlash)
            _switchHandSlash.action.performed -= SetHANDSLASH;
        
        if (_leftAttackTrigger)
        {
            _leftAttackTrigger.action.performed -= FireLeft;
            _leftAttackTrigger.action.canceled -= StopFireLeft;
        }
        if (_rightAttackTrigger)
        {
            _rightAttackTrigger.action.performed -= FireRight;
            _rightAttackTrigger.action.canceled -= StopFireRight;
        }
    }

    void FireLeft(InputAction.CallbackContext context)
    {
        LeftWeaponTrigger?.Invoke();
    }
    void StopFireLeft(InputAction.CallbackContext context)
    {
        LeftWeaponTriggerEnd?.Invoke();
    }

    void FireRight(InputAction.CallbackContext context)
    {
        RightWeaponTrigger?.Invoke();
    }
    void StopFireRight(InputAction.CallbackContext context)
    {
        RightWeaponTriggerEnd?.Invoke();
    }

    
    

    [ContextMenu("DisableAll")]
    void DisableWeapons()
    {
        foreach (GameObject weapon in _weapons)
        {
            weapon.SetActive(false);
        }
    }

    void SwitchLeft(InputAction.CallbackContext context)
    {
        Debug.Log("Switch Left");
        int count = (int)WEAPON_TYPE.NONE;
        SetActiveWeapon((WEAPON_TYPE)(((int)_currentWeaponIndex - 1 + count) % count));
    }
    
    void SwitchRight(InputAction.CallbackContext context)
    {
        Debug.Log("Switch Right");
        int count = (int)WEAPON_TYPE.NONE;
        SetActiveWeapon((WEAPON_TYPE)(((int)_currentWeaponIndex + 1) % count));
    }
    
    void SetActiveWeapon(WEAPON_TYPE index)
    {
        _currentWeapon.SetActive(false);
        _currentWeaponIndex = index;
        _currentWeapon =  _weapons[(int)index];
        _currentWeapon.SetActive(true);
    }

    void SetAkimbo(InputAction.CallbackContext context)
    {
        SetActiveWeapon(WEAPON_TYPE.AKIMBO);
    }
    
    void SetJet(InputAction.CallbackContext context)
    {
        SetActiveWeapon(WEAPON_TYPE.JETSTREAM);
    }

    void SetSMG(InputAction.CallbackContext context)
    {
        SetActiveWeapon(WEAPON_TYPE.SMG);
    }

    void SetHANDSLASH(InputAction.CallbackContext context)
    {
        SetActiveWeapon(WEAPON_TYPE.HANDSLASH);
    }

    void SetNONE()
    {
        SetActiveWeapon(WEAPON_TYPE.NONE);
    }
}