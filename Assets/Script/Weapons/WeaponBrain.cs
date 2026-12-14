using System;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

internal enum WEAPON_TYPE
{
    AKIMBO,
    JETSTREAM,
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
    [SerializeField] private InputActionReference _switchHandSlash;
    [SerializeField] private InputActionReference _switchNone;

    [Header("Brain Settings")] 
    [SerializeField] private List<GameObject> _weapons;
    [SerializeField] private GameObject _currentWeapon;
    [SerializeField] private WEAPON_TYPE _currentWeaponIndex;


    public event Action LeftWeaponTrigger;
    public event Action RightWeaponTrigger;

    void Start()
    {
        if (_switchLeftWeapon)
        {
            _switchLeftWeapon.action.performed += SwitchLeft;
        }
        
    }

    private void OnDestroy()
    {
        if (_switchLeftWeapon)
        {
            _switchLeftWeapon.action.performed -= SwitchLeft;
        }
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
        if (_currentWeaponIndex == WEAPON_TYPE.AKIMBO)
            _currentWeaponIndex = WEAPON_TYPE.HANDSLASH;
        else
        {
            _currentWeaponIndex -= 1;
        }
        SetActiveWeapon(_currentWeaponIndex);
    }
    
    void SwitchRight(InputAction.CallbackContext context)
    {
        Debug.Log("Switch Left");
        if (_currentWeaponIndex == WEAPON_TYPE.HANDSLASH)
            _currentWeaponIndex = WEAPON_TYPE.AKIMBO;
        else
        {
            _currentWeaponIndex += 1;
        }
        SetActiveWeapon(_currentWeaponIndex);
    }
    
    
    void SetActiveWeapon(WEAPON_TYPE index)
    {
        _currentWeapon.SetActive(false);
        _currentWeaponIndex = index;
        _currentWeapon =  _weapons[(int)index];
        _currentWeapon.SetActive(true);
    }

    
    
    
    void SetAkimbo()
    {
        SetActiveWeapon(WEAPON_TYPE.AKIMBO);
    }
    
    void SetJet()
    {
        SetActiveWeapon(WEAPON_TYPE.JETSTREAM);
    }

    void SetHANDSLASH()
    {
        SetActiveWeapon(WEAPON_TYPE.HANDSLASH);
    }

    void SetNONE()
    {
        SetActiveWeapon(WEAPON_TYPE.NONE);
    }
    
    
    
    
}