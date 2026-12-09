using System;
using UnityEngine;
using UnityEngine.InputSystem;

[CreateAssetMenu(fileName = "SO_Weapons", menuName = "Scriptable Objects/SO_Weapons")]
public class SO_Weapons : ScriptableObject
{
    [Header("Weapons Settings")]
    [SerializeField] private int _damage;
    [SerializeField] private float _fireRate, _spread, _range;
    [SerializeField] private int _bulletsPerShot;
    [SerializeField] private Transform _firePoint;
    [SerializeField] private GameObject _prefab;
    
    [Header("Input Actions")]
    [SerializeField] private InputActionReference _fireInput;
    
    [Header("Booleans")]
    [SerializeField] private bool _isShooting, _isReadyToFire;
    
    void Awake()
    {
        _fireInput.action.Enable();

        _fireInput.action.performed += Shoot;
    }
    
    void Shoot()
    {
        
    }
    
}
