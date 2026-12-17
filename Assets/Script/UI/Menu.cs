using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Menu : MonoBehaviour
{
    [SerializeField] private string _playScene;
    [SerializeField] private string _menuScene;

    [SerializeField] private GameObject _loadingScreen;
    [SerializeField] private Slider _progressBar;

    private bool _isLoading;

    // In the game scene this component sits next to PauseMenu, which handles the focus itself.
    private bool _isMainMenu;
    private InputAction _navigateAction;

    private IEnumerator Start()
    {
        _isMainMenu = GetComponent<PauseMenu>() == null;
        if (!_isMainMenu) yield break;

        // Wait one frame so the EventSystem is ready, then focus the first button for gamepad use.
        yield return null;
        MenuFocus.SelectFirst(gameObject);

        // UI/Navigate: if a mouse click deselected the button, the first navigation input re-selects it.
        _navigateAction = MenuFocus.GetNavigateAction();
        if (_navigateAction != null) _navigateAction.performed += OnNavigate;
    }

    private void OnNavigate(InputAction.CallbackContext context)
    {
        if (!_isLoading)
            MenuFocus.SelectFirstIfNothingSelected(gameObject);
    }

    private void OnDestroy()
    {
        if (_navigateAction != null) _navigateAction.performed -= OnNavigate;
    }

    public void Play()
    {
        Load(_playScene);
    }

    public void ReturnToMenu()
    {
        Load(_menuScene);
    }

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void Load(string sceneName)
    {
        if (_isLoading) return;
        StartCoroutine(LoadRoutine(sceneName));
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        _isLoading = true;
        _progressBar.value = 0f;
        _loadingScreen.SetActive(true);

        yield return null;

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

        while (!operation.isDone)
        {
            _progressBar.value = Mathf.Clamp01(operation.progress / 0.75f);
            yield return null;
        }
    }
}