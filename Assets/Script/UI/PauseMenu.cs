using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    private const string PauseActionPath = "UI/Pause";

    [SerializeField] private GameObject _menuPanel;

    [Tooltip("Project input actions (InputSystem_Actions). The EventSystem uses another asset, so Pause is read from here.")]
    [SerializeField] private InputActionAsset _actions;

    private MouseLock _mouseLock;

    private InputAction _pauseAction;
    private InputAction _cancelAction;
    private InputAction _navigateAction;

    // Pause (Escape) and Cancel (Escape / B) can fire on the same frame: only one toggle per frame.
    private int _lastToggleFrame = -1;

    private void Start()
    {
        _mouseLock = FindFirstObjectByType<MouseLock>(FindObjectsInactive.Include);
        SetPaused(false);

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
        if (_lastToggleFrame == Time.frameCount) return;
        Toggle();
    }

    // Cancel only closes the menu, it never opens it.
    private void OnCancel(InputAction.CallbackContext context)
    {
        if (_lastToggleFrame == Time.frameCount) return;
        if (_menuPanel.activeSelf) Toggle();
    }

    private void OnNavigate(InputAction.CallbackContext context)
    {
        if (_menuPanel.activeSelf)
            MenuFocus.SelectFirstIfNothingSelected(_menuPanel);
    }

    public void Toggle()
    {
        SetPaused(!_menuPanel.activeSelf);
    }

    private void SetPaused(bool paused)
    {
        _lastToggleFrame = Time.frameCount;

        _menuPanel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;

        if (_mouseLock != null) _mouseLock.enabled = !paused;

        // Gamepad: focus the first button when opening, drop the focus when closing.
        if (paused) MenuFocus.SelectFirst(_menuPanel);
        else MenuFocus.ClearSelection();
    }

    private void OnDestroy()
    {
        if (_pauseAction != null) _pauseAction.performed -= OnPause;
        if (_cancelAction != null) _cancelAction.performed -= OnCancel;
        if (_navigateAction != null) _navigateAction.performed -= OnNavigate;

        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
