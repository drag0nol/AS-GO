using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    private const string PauseActionPath = "UI/Pause";

    [SerializeField] private GameObject _menuPanel;

    [SerializeField] private InputActionAsset _actions;

    [SerializeField] private PlayerPortrait _portrait;
    [SerializeField] private WeaponBrain _weapons;
    [SerializeField] private GameObject[] _hud = System.Array.Empty<GameObject>();

    private readonly List<ParticleSystem> _particles = new();
    private bool _defeated;
    private bool _resuming;
    private MouseLock _mouseLock;

    private InputAction _pauseAction;
    private InputAction _cancelAction;
    private InputAction _navigateAction;

    private int _lastToggleFrame = -1;

    private void Start()
    {
        _mouseLock = FindFirstObjectByType<MouseLock>(FindObjectsInactive.Include);
        _menuPanel.SetActive(false);

        _pauseAction = _actions != null ? _actions.FindAction(PauseActionPath) : null;
        _cancelAction = MenuFocus.GetCancelAction();
        _navigateAction = MenuFocus.GetNavigateAction();

        if (_pauseAction == null)
        {
            Debug.LogError($"PauseMenu: action '{PauseActionPath}' not found. Assign InputSystem_Actions to '_actions'.", this);
        }
        else
        {
            _pauseAction.Enable();
            _pauseAction.performed += OnPause;
        }

        if (_cancelAction != null) _cancelAction.performed += OnCancel;
        if (_navigateAction != null) _navigateAction.performed += OnNavigate;
    }

    private void OnPause(InputAction.CallbackContext context)
    {
        if (SettingsMenu.IsOpen || _lastToggleFrame == Time.frameCount) return;
        Toggle();
    }

    private void OnCancel(InputAction.CallbackContext context)
    {
        if (SettingsMenu.IsOpen || _lastToggleFrame == Time.frameCount) return;
        if (_menuPanel.activeSelf) Toggle();
    }

    private void OnNavigate(InputAction.CallbackContext context)
    {
        if (_menuPanel.activeSelf)
            MenuFocus.SelectFirstIfNothingSelected(_menuPanel);
    }

    public void Toggle()
    {
        if (_defeated || _resuming) return;
        _lastToggleFrame = Time.frameCount;
        if (_menuPanel.activeSelf)
        {
            StartCoroutine(Resume());
            return;
        }

        Freeze(false);
        _menuPanel.SetActive(true);
        MenuFocus.SelectFirst(_menuPanel);
    }

    public bool IsOpen => _menuPanel.activeSelf;
    public bool IsResuming => _resuming;

    public void ShowDefeat(GameObject results) => ShowResults(results, true);

    public void ShowResults(GameObject results, bool defeated)
    {
        if (_defeated) return;
        _defeated = true;
        MenuFocus.ClearSelection();
        _menuPanel.SetActive(false);
        Freeze(defeated);
        results.SetActive(true);
        MenuFocus.SelectFirst(results);
    }

    private void Freeze(bool defeated)
    {
        // Online the world keeps running: only this player's controls are cut.
        if (!NetSession.Active)
        {
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }
        if (_mouseLock) _mouseLock.enabled = false;
        if (_weapons) _weapons.enabled = false;
        foreach (var panel in _hud) panel.SetActive(false);

        foreach (var system in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
        {
            var main = system.main;
            if (main.useUnscaledTime) continue;
            main.useUnscaledTime = true;
            _particles.Add(system);
        }
        if (_portrait) _portrait.Show(defeated);
    }

    private IEnumerator Resume()
    {
        _resuming = true;
        _menuPanel.SetActive(false);
        MenuFocus.ClearSelection();
        if (_portrait) yield return _portrait.ReturnToPlayer();
        RestoreParticles();
        foreach (var panel in _hud) panel.SetActive(true);
        if (_mouseLock) _mouseLock.enabled = true;
        if (_weapons) _weapons.enabled = true;
        AudioListener.pause = false;
        Time.timeScale = 1f;
        _resuming = false;
    }

    private void RestoreParticles()
    {
        foreach (var system in _particles)
        {
            if (!system) continue;
            var main = system.main;
            main.useUnscaledTime = false;
        }
        _particles.Clear();
    }

    private void OnDisable()
    {
        if (_pauseAction != null) _pauseAction.performed -= OnPause;
        if (_cancelAction != null) _cancelAction.performed -= OnCancel;
        if (_navigateAction != null) _navigateAction.performed -= OnNavigate;

        RestoreParticles();
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
