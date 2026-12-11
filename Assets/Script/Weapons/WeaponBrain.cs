using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class WeaponBrain : MonoBehaviour
{
    
    [Header("Fire Trigger Input")]
    [SerializeField] private InputActionReference _leftAttackTrigger;
    [SerializeField] private InputActionReference _rightAttackTrigger;
    
    [Header("Switch Weapon Input")]
    [SerializeField] private InputActionReference _switchLeftWeapon;
    [SerializeField] private InputActionReference _switchRightWeapon;

    [Header("Brain Settings")]
    // [SerializeField] private List<SO_Weapons> _weapons;
    // [SerializeField] private SO_Weapons _currentWeapon;
    [SerializeField] private int _currentWeaponindex;
    

    void Awake()
    {
        
    }
    
}
