using TMPro;
using UnityEngine;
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
    [SerializeField] private TMP_InputField _address;
    [SerializeField] private TMP_Text _status;

    private const string AddressKey = "multiplayer.address";

    private void Start()
    {
        _address.text = PlayerPrefs.GetString(AddressKey, "127.0.0.1");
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
        _network.CancelJoin();
        _panel.SetActive(false);
        _main.SetActive(true);
        _openButton.Select();
    }

    public void Host()
    {
        if (!_network.Connecting) _network.Host();
    }

    public void Join()
    {
        if (_network.Connecting) return;
        PlayerPrefs.SetString(AddressKey, _address.text);
        _network.Join(_address.text);
    }

    private void Refresh()
    {
        _status.text = _network.Status;
        _hostButton.interactable = _joinButton.interactable = !_network.Connecting;
    }
}
