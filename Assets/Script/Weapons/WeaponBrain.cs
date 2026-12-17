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

    private void Awake()
    {
        DisableWeapons();

        if (_weapons == null || _weapons.Count == 0) return;
        int selected = _weapons.IndexOf(_currentWeapon);
        if (_currentWeapon && selected >= 0)
            _currentWeaponIndex = (WEAPON_TYPE)selected;
        else
            _currentWeapon = _weapons[Mathf.Clamp((int)_currentWeaponIndex, 0, _weapons.Count - 1)];

        foreach (var item in _weapons)
            if (item) item.SetActive(item == _currentWeapon);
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

    private void OnEnable()
    {
        Bind(_switchLeftWeapon, SwitchLeft);
        Bind(_switchRightWeapon, SwitchRight);
        Bind(_switchAkimbo, SetAkimbo);
        Bind(_switchJet, SetJet);
        Bind(_switchHandSlash, SetHandSlash);
        Bind(_switchNone, SetNone);
        Bind(_leftAttackTrigger, FireLeft, StopFireLeft);
        Bind(_rightAttackTrigger, FireRight, StopFireRight);
    }

    private void OnDisable()
    {
        Unbind(_switchLeftWeapon, SwitchLeft);
        Unbind(_switchRightWeapon, SwitchRight);
        Unbind(_switchAkimbo, SetAkimbo);
        Unbind(_switchJet, SetJet);
        Unbind(_switchHandSlash, SetHandSlash);
        Unbind(_switchNone, SetNone);
        Unbind(_leftAttackTrigger, FireLeft, StopFireLeft);
        Unbind(_rightAttackTrigger, FireRight, StopFireRight);
        LeftWeaponTriggerEnd?.Invoke();
        RightWeaponTriggerEnd?.Invoke();
    }

    private static void Bind(InputActionReference input, Action<InputAction.CallbackContext> pressed,
        Action<InputAction.CallbackContext> released = null)
    {
        if (!input || input.action == null) return;
        input.action.Enable();
        input.action.performed += pressed;
        if (released != null) input.action.canceled += released;
    }

    private static void Unbind(InputActionReference input, Action<InputAction.CallbackContext> pressed,
        Action<InputAction.CallbackContext> released = null)
    {
        if (!input || input.action == null) return;
        input.action.performed -= pressed;
        if (released != null) input.action.canceled -= released;
    }

    private void FireLeft(InputAction.CallbackContext context) => LeftWeaponTrigger?.Invoke();
    private void FireRight(InputAction.CallbackContext context) => RightWeaponTrigger?.Invoke();
    private void StopFireLeft(InputAction.CallbackContext context) => LeftWeaponTriggerEnd?.Invoke();
    private void StopFireRight(InputAction.CallbackContext context) => RightWeaponTriggerEnd?.Invoke();

    private void SwitchLeft(InputAction.CallbackContext context) => Cycle(-1);
    private void SwitchRight(InputAction.CallbackContext context) => Cycle(1);
    private void SetAkimbo(InputAction.CallbackContext context) => SetActiveWeapon(WEAPON_TYPE.AKIMBO);
    private void SetJet(InputAction.CallbackContext context) => SetActiveWeapon(WEAPON_TYPE.JETSTREAM);
    private void SetHandSlash(InputAction.CallbackContext context) => SetActiveWeapon(WEAPON_TYPE.HANDSLASH);
    private void SetNone(InputAction.CallbackContext context) => SetActiveWeapon(WEAPON_TYPE.NONE);

    private void Cycle(int direction)
    {
        int count = (int)WEAPON_TYPE.NONE;
        int current = _currentWeaponIndex == WEAPON_TYPE.NONE && direction > 0 ? -1 : (int)_currentWeaponIndex;
        int next = (current + direction + count) % count;
        SetActiveWeapon((WEAPON_TYPE)next);
    }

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

    private void SetActiveWeapon(WEAPON_TYPE index)
    {
        if (_weapons == null || (int)index >= _weapons.Count) return;
        var next = _weapons[(int)index];
        if (!next || next == _currentWeapon) return;
        if (_currentWeapon) _currentWeapon.SetActive(false);
        _currentWeaponIndex = index;
        _currentWeapon = next;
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
