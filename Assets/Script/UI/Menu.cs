using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Menu : MonoBehaviour
{
    [SerializeField] private string _playScene;
    [SerializeField] private string _menuScene;

    [SerializeField] private GameObject _loadingScreen;
    [SerializeField] private Slider _progressBar;

    private bool _isLoading;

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