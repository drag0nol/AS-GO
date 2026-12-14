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

    [Header("Brain Settings")] 
    [SerializeField] private GameObject _weapons;
    [SerializeField] private GameObject _currentWeapon;
    [SerializeField] private WEAPON_TYPE _currentWeaponIndex;

    public event Action LeftWeaponTrigger;
    public event Action RightWeaponTrigger;

    void Awake()
    {
    }
    
    
    
}