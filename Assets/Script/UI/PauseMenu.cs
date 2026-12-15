using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject _menuPanel;

    private MouseLock _mouseLock;

    private void Start()
    {
        _mouseLock = FindFirstObjectByType<MouseLock>(FindObjectsInactive.Include);
        SetPaused(false);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Toggle();
        }
    }

    public void Toggle()
    {
        SetPaused(!_menuPanel.activeSelf);
    }

    private void SetPaused(bool paused)
    {
        _menuPanel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;

        if (_mouseLock != null) _mouseLock.enabled = !paused;
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}