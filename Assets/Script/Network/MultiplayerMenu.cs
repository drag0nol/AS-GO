using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// "Multi" panel of the home menu. The PLAY button stays a pure solo game.
public sealed class MultiplayerMenu : MonoBehaviour
{
    [SerializeField] private NetSession _network;
    [SerializeField] private GameObject _main;
    [SerializeField] private GameObject _panel;
    [SerializeField] private Button _openButton;
    [SerializeField] private Button _hostButton;
    [SerializeField] private Button _joinButton;
    [FormerlySerializedAs("_address")]
    [SerializeField] private TMP_InputField _code;
    [SerializeField] private TMP_Text _status;

    private TMP_Text _hostLabel;
    private string _hostText;
    private bool _inLobby;

    private void Start()
    {
        _code.text = string.Empty;
        _code.characterLimit = NetSession.MaxCodeLength;
        _hostLabel = _hostButton.GetComponentInChildren<TMP_Text>(true);
        _hostText = _hostLabel.text;
        _network.StatusChanged += Refresh;
        Refresh();
        // Show why we were sent back to the menu.
        if (!string.IsNullOrEmpty(_network.Status)) Open();
    }

    private void OnDestroy()
    {
        if (_network) _network.StatusChanged -= Refresh;
    }

    public void Open()
    {
        _main.SetActive(false);
        _panel.SetActive(true);
        MenuFocus.SelectFirst(_panel);
    }

    public void Close()
    {
        _network.Leave();
        _panel.SetActive(false);
        _main.SetActive(true);
        _openButton.Select();
    }

    public void Host()
    {
        // The same button hosts, then starts the game from the lobby.
        if (_network.InLobby) _network.StartGame();
        else if (!_network.Connecting) _network.Host();
    }

    public void Join()
    {
        if (_network.Connecting || _network.InLobby) return;
        _network.Join(_code.text);
    }

    private void Update()
    {
        bool lobby = _network.InLobby;
        if (lobby != _inLobby) ShowLobby(lobby);
        if (!lobby) return;

        string wait = _network.IsHost ? "(code copié)" : "- en attente de l'hôte";
        string text = $"Code : {_network.Code}\nJoueurs {NetworkPlayer.All.Count}/{NetSession.MaxPlayers} {wait}";
        if (_status.text != text) _status.text = text;
    }

    private void ShowLobby(bool lobby)
    {
        _inLobby = lobby;
        _code.gameObject.SetActive(!lobby);
        _joinButton.gameObject.SetActive(!lobby);
        _hostButton.gameObject.SetActive(!lobby || _network.IsHost);
        _hostLabel.text = lobby ? "LANCER" : _hostText;
        if (!lobby) Refresh();
        if (_panel.activeInHierarchy) MenuFocus.SelectFirst(_panel);
    }

    private void Refresh()
    {
        _status.text = _network.Status;
        _hostButton.interactable = _joinButton.interactable = !_network.Connecting;
    }
}
