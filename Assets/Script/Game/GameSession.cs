using Unity.Cinemachine;
using UnityEngine;

public sealed class GameSession : MonoBehaviour
{
    [Header("Cameras")]
    [SerializeField] private CinemachineBrain _brain;
    [SerializeField] private CinemachineCamera _menuCamera;
    [SerializeField] private CinemachineCamera _fpsCamera;

    [Header("Menu")]
    [SerializeField] private GameObject _home;
    [SerializeField] private GameObject _axolotl;
    [SerializeField] private GameObject _defeat;
    [SerializeField] private GameObject _victory;

    [Header("Gameplay")]
    [SerializeField] private GameObject _gameplay;
    [SerializeField] private PlayerReferences _player;
    [SerializeField] private Transform _startView;
    [SerializeField] private WaveSpawner _waves;
    [SerializeField] private PauseMenu _pause;

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _player.LifeSystem.OnDeath += ShowDefeat;
        _waves.OnVictory += ShowVictory;

        if (Menu.ConsumeReplay())
        {
            LeaveMenu();
            StartRound();
        }
    }

    private void OnDestroy()
    {
        CinemachineCore.CameraUpdatedEvent.RemoveListener(OnIntroCameraUpdated);
        _player.LifeSystem.OnDeath -= ShowDefeat;
        _waves.OnVictory -= ShowVictory;
    }

    public void Play()
    {
        if (!_home.activeSelf) return;
        LeaveMenu();
        CinemachineCore.CameraUpdatedEvent.AddListener(OnIntroCameraUpdated);
    }

    private void LeaveMenu()
    {
        MenuFocus.ClearSelection();
        _home.SetActive(false);

        PlaceAtStart();
        _menuCamera.Priority = _fpsCamera.Priority.Value - 1;
    }

    // Online players start side by side instead of inside each other.
    public void PlaceAtStart()
    {
        int slot = NetSession.Active ? (int)(Unity.Netcode.NetworkManager.Singleton.LocalClientId % NetSession.MaxPlayers) : 0;
        Vector3 position = _startView.position + _startView.right * (slot * 2.5f);
        _player.transform.SetPositionAndRotation(position, _startView.rotation);
        _player.Rigidbody.position = position;
    }

    public void ShowNetworkResult(bool victory)
    {
        _pause.ShowResults(victory ? _victory : _defeat, !victory);
    }

    private void OnIntroCameraUpdated(CinemachineBrain brain)
    {
        if (brain != _brain) return;

        if (_axolotl.activeSelf && Vector3.Distance(brain.transform.position, _startView.position) < 1f)
            _axolotl.SetActive(false);

        if (brain.IsBlending || !ReferenceEquals(brain.ActiveVirtualCamera, _fpsCamera)) return;
        CinemachineCore.CameraUpdatedEvent.RemoveListener(OnIntroCameraUpdated);
        StartRound();
    }

    private void StartRound()
    {
        _axolotl.SetActive(false);
        _gameplay.SetActive(true);
    }

    private void ShowDefeat()
    {
        // Online, the game is only lost when everyone is down (see NetworkGameState).
        if (!_gameplay.activeSelf || NetSession.Active) return;
        _pause.ShowDefeat(_defeat);
    }

    private void ShowVictory()
    {
        if (!_gameplay.activeSelf || NetSession.Active) return;
        if (_player.LifeSystem.IsDead) return;
        _gameplay.SetActive(false);
        Time.timeScale = 0f;
        MenuFocus.ClearSelection();
        _victory.SetActive(true);
    }
}
