using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Menu : MonoBehaviour
{
    [SerializeField] private GameSession _session;

    [SerializeField] private GameObject _loadingScreen;
    [SerializeField] private Slider _progressBar;

    private bool _isLoading;

    private static bool _replaying;

    internal static bool ConsumeReplay()
    {
        bool replay = _replaying;
        _replaying = false;
        return replay;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetReplay() => _replaying = false;

    private bool _isMainMenu;
    private InputAction _navigateAction;

    private IEnumerator Start()
    {
        _isMainMenu = GetComponent<PauseMenu>() == null;
        if (!_isMainMenu) yield break;

        yield return null;
        MenuFocus.SelectFirst(gameObject);

        _navigateAction = MenuFocus.GetNavigateAction();
        if (_navigateAction != null) _navigateAction.performed += OnNavigate;
    }

    private void OnNavigate(InputAction.CallbackContext context)
    {
        if (!_isLoading)
            MenuFocus.SelectFirstIfNothingSelected(gameObject);
    }

    private void OnDisable()
    {
        if (_navigateAction != null) _navigateAction.performed -= OnNavigate;
    }

    public void Play()
    {
        if (_session)
        {
            _session.Play();
            return;
        }

        Reload(replay: true);
    }

    public void ReturnToMenu()
    {
        Reload(replay: false);
    }

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void Reload(bool replay)
    {
        if (_isLoading) return;
        // Leaving an online game goes back to the home menu, where a new one can be hosted or joined.
        if (NetSession.Active)
        {
            replay = false;
            NetSession.Instance.Shutdown();
        }
        _replaying = replay;
        StartCoroutine(LoadRoutine());
    }

    private IEnumerator LoadRoutine()
    {
        _isLoading = true;
        _progressBar.value = 0f;
        _loadingScreen.SetActive(true);

        yield return null;
        if (NetSession.Instance) yield return NetSession.Instance.Close();

        AsyncOperation operation = SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);

        while (!operation.isDone)
        {
            _progressBar.value = Mathf.Clamp01(operation.progress / 0.75f);
            yield return null;
        }
    }
}