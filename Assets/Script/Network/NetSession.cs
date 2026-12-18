using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

// Peer-to-peer session: one player hosts (server + client), the others connect straight to their IP.
// Solo play never starts the NetworkManager, so none of this runs.
public sealed class NetSession : MonoBehaviour
{
    public const ushort Port = 7777;
    public const int MaxPlayers = 4;
    private const string FullReason = "La partie est complète";

    [Header("Network")]
    [SerializeField] private NetworkManager _manager;
    [SerializeField] private UnityTransport _transport;
    [SerializeField] private NetworkGameState _statePrefab;

    [Header("Scene")]
    [SerializeField] private GameSession _session;
    [SerializeField] private PlayerReferences _player;
    [SerializeField] private WaveSpawner _waves;
    [SerializeField] private PauseMenu _pause;
    [SerializeField] private Menu _menu;

    [Header("Overlay")]
    [SerializeField] private TMP_Text _info;
    [SerializeField] private TMP_Text _banner;

    public static NetSession Instance { get; private set; }
    public static bool Active => Instance && Instance._manager && Instance._manager.IsListening;
    public static bool IsReplica => Active && !Instance._manager.IsServer;

    public GameSession Session => _session;
    public PlayerReferences Player => _player;
    public WaveSpawner Waves => _waves;
    public PauseMenu Pause => _pause;

    public string Status { get; private set; } = string.Empty;
    public bool Connecting { get; private set; }
    public event System.Action StatusChanged;

    private static string _pendingStatus = string.Empty;
    private string _address;
    private bool _leaving;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        _pendingStatus = string.Empty;
    }

    private void Awake()
    {
        Instance = this;
        Status = _pendingStatus;
        _pendingStatus = string.Empty;
        SetBanner(string.Empty);
        _info.text = string.Empty;
    }

    private void Start()
    {
        _manager.OnClientConnectedCallback += OnClientConnected;
        _manager.OnClientDisconnectCallback += OnClientDisconnected;
        _manager.OnTransportFailure += OnTransportFailure;
    }

    private void OnDestroy()
    {
        if (_manager)
        {
            _manager.OnClientConnectedCallback -= OnClientConnected;
            _manager.OnClientDisconnectCallback -= OnClientDisconnected;
            _manager.OnTransportFailure -= OnTransportFailure;
        }
        Shutdown();
        if (Instance == this) Instance = null;
    }

    public void Host()
    {
        if (_manager.IsListening) return;
        _transport.SetConnectionData("127.0.0.1", Port, "0.0.0.0");
        _manager.ConnectionApprovalCallback = Approve;
        if (!_manager.StartHost())
        {
            SetStatus($"Impossible d'héberger : le port {Port} est-il déjà utilisé ?");
            return;
        }

        _address = LocalAddress();
        Instantiate(_statePrefab).GetComponent<NetworkObject>().Spawn();
        SetStatus(string.Empty);
        _session.Play();
    }

    public void Join(string address)
    {
        if (_manager.IsListening) return;
        address = string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address.Trim();
        if (!IPAddress.TryParse(address, out _))
        {
            SetStatus("Adresse IP invalide");
            return;
        }

        _transport.SetConnectionData(address, Port);
        _transport.MaxConnectAttempts = 8;
        _address = address;
        Connecting = true;
        SetStatus("Connexion...");
        if (_manager.StartClient()) return;
        Connecting = false;
        SetStatus("Impossible de lancer la connexion");
    }

    public void CancelJoin()
    {
        if (!Connecting) return;
        Connecting = false;
        _manager.Shutdown();
        SetStatus(string.Empty);
    }

    public void Shutdown()
    {
        if (!_manager || !_manager.IsListening) return;
        _leaving = true;
        _manager.Shutdown();
    }

    // Run before reloading the scene, which brings its own NetworkManager. The old one must first
    // finish shutting down, otherwise the other players are never told that we left.
    public IEnumerator Close()
    {
        if (!_leaving) yield break;
        while (_manager && _manager.ShutdownInProgress) yield return null;
        if (_manager) Destroy(_manager.gameObject);
        yield return null;
    }

    public void SetBanner(string text)
    {
        if (_banner.text != text) _banner.text = text;
    }

    private void Update()
    {
        string info = string.Empty;
        if (Active && !Connecting && _player.gameObject.activeInHierarchy)
        {
            string role = _manager.IsServer ? "Hôte" : "Connecté à";
            info = $"{role} {_address}   Joueurs {NetworkPlayer.All.Count}/{MaxPlayers}";
        }
        if (_info.text != info) _info.text = info;
    }

    private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        response.Approved = _manager.ConnectedClientsIds.Count < MaxPlayers;
        response.CreatePlayerObject = response.Approved;
        response.Reason = response.Approved ? string.Empty : FullReason;
    }

    private void OnClientConnected(ulong id)
    {
        if (_manager.IsServer || id != _manager.LocalClientId) return;
        Connecting = false;
        SetStatus(string.Empty);
        _session.Play();
    }

    private void OnClientDisconnected(ulong id)
    {
        if (_leaving || _manager.IsServer) return;

        if (Connecting)
        {
            bool full = _manager.DisconnectReason == FullReason;
            Connecting = false;
            _manager.Shutdown();
            SetStatus(full ? FullReason : "Aucune partie trouvée à cette adresse");
            return;
        }

        _pendingStatus = "La connexion avec l'hôte a été perdue";
        BackToMenu();
    }

    private void OnTransportFailure()
    {
        if (_leaving) return;
        _pendingStatus = "Erreur réseau";
        BackToMenu();
    }

    private void BackToMenu()
    {
        // The HUD menu shows a loading screen, but it is inactive during the intro camera move.
        if (_menu.isActiveAndEnabled)
        {
            _menu.ReturnToMenu();
            return;
        }
        StartCoroutine(Reload());
    }

    private IEnumerator Reload()
    {
        Shutdown();
        yield return Close();
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    private void SetStatus(string status)
    {
        Status = status;
        StatusChanged?.Invoke();
    }

    // The addresses other players can type. A VPN adds its own, so the home network ones come first.
    private static string LocalAddress()
    {
        var found = new List<string>();
        foreach (var card in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (card.OperationalStatus != OperationalStatus.Up ||
                card.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            var properties = card.GetIPProperties();
            if (properties.GatewayAddresses.Count == 0) continue;
            foreach (var unicast in properties.UnicastAddresses)
                if (unicast.Address.AddressFamily == AddressFamily.InterNetwork)
                    found.Add(unicast.Address.ToString());
        }

        found.Sort((a, b) => b.StartsWith("192.168.").CompareTo(a.StartsWith("192.168.")));
        return found.Count == 0 ? "127.0.0.1" : string.Join(" ou ", found);
    }
}
