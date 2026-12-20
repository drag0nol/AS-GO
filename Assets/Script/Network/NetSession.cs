using System.Collections;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

// One player hosts (server + client), the others join with the host's code. Traffic goes through
// Unity Relay, so nobody has to open a port or use a VPN.
// Solo play never starts the NetworkManager, so none of this runs.
public sealed class NetSession : MonoBehaviour
{
    public const int MaxPlayers = 4;
    // Format of a Relay join code, see the SDK documentation of JoinRequest.
    public const int MaxCodeLength = 12;
    private const int MinCodeLength = 6;
    private const string CodeCharacters = "6789BCDFGHJKLMNPQRTW";
    private const string BadCodeStatus = "Code invalide : vérifiez le code de la partie";
    private const string FullReason = "La partie est complète";
    private const string StartedReason = "La partie a déjà commencé";
    private const string ConnectionType = "dtls";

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

    public bool IsHost => Active && _manager.IsServer;
    public bool InLobby => Active && !Connecting && !Started;
    public string Code => _code;
    private static bool Started => NetworkGameState.Current && NetworkGameState.Current.Started;

    public string Status { get; private set; } = string.Empty;
    public bool Connecting { get; private set; }
    public event System.Action StatusChanged;

    private static string _pendingStatus = string.Empty;
    private string _code;
    private int _attempt;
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

    public async void Host()
    {
        if (_manager.IsListening || Connecting) return;
        int attempt = Begin("Création de la partie...");
        try
        {
            await SignIn();
            // The host does not count as a relay connection.
            var allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
            string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            if (Abandoned(attempt)) return;

            _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, ConnectionType));
            _manager.ConnectionApprovalCallback = Approve;
            if (!_manager.StartHost())
            {
                Fail("Impossible d'héberger la partie");
                return;
            }

            _code = code;
            GUIUtility.systemCopyBuffer = code;
            Connecting = false;
            Instantiate(_statePrefab).GetComponent<NetworkObject>().Spawn();
            SetStatus(string.Empty);
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
            if (!Abandoned(attempt)) Fail("Impossible de créer la partie : vérifiez la connexion Internet");
        }
    }

    public async void Join(string code)
    {
        if (_manager.IsListening || Connecting) return;
        code = string.IsNullOrWhiteSpace(code) ? string.Empty : code.Trim().ToUpperInvariant();
        if (code.Length == 0)
        {
            SetStatus("Entrez le code de la partie");
            return;
        }
        // A malformed code is a typing mistake: asking Relay would only get us an HTTP 400.
        if (!IsWellFormed(code))
        {
            SetStatus(BadCodeStatus);
            return;
        }

        int attempt = Begin("Connexion...");
        try
        {
            await SignIn();
            var allocation = await RelayService.Instance.JoinAllocationAsync(code);
            if (Abandoned(attempt)) return;

            _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, ConnectionType));
            _code = code;
            if (!_manager.StartClient()) Fail("Impossible de lancer la connexion");
        }
        // A wrong or expired code is expected: no LogException, which reports to the Unity dashboard.
        catch (RelayServiceException exception) when (IsBadCode(exception.Reason))
        {
            Debug.LogWarning($"Join code refused by Relay: {exception.Reason}");
            if (!Abandoned(attempt)) Fail(BadCodeStatus);
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
            if (!Abandoned(attempt)) Fail("Aucune partie trouvée : vérifiez le code et la connexion Internet");
        }
    }

    private static bool IsWellFormed(string code)
    {
        if (code.Length < MinCodeLength || code.Length > MaxCodeLength) return false;
        foreach (char character in code)
        {
            if (CodeCharacters.IndexOf(character) < 0) return false;
        }
        return true;
    }

    private static bool IsBadCode(RelayExceptionReason reason) =>
        reason == RelayExceptionReason.JoinCodeNotFound
        || reason == RelayExceptionReason.EntityNotFound
        || reason == RelayExceptionReason.InvalidArgument
        || reason == RelayExceptionReason.InvalidRequest;

    // Only the host can start, once everyone it was waiting for is in the lobby.
    public void StartGame()
    {
        if (InLobby && IsHost && NetworkGameState.Current) NetworkGameState.Current.Begin();
    }

    // Cancels a connection in progress, or leaves the lobby.
    public void Leave()
    {
        if (!Connecting && !InLobby) return;
        _attempt++;
        Connecting = false;
        SetStatus(string.Empty);
        if (!_manager.IsListening) return;
        Shutdown();
        StartCoroutine(Reload());
    }

    private int Begin(string status)
    {
        Connecting = true;
        SetStatus(status);
        return ++_attempt;
    }

    // True when the player cancelled or the scene was reloaded while we were waiting for Unity.
    private bool Abandoned(int attempt) => !this || attempt != _attempt;

    private void Fail(string status)
    {
        Connecting = false;
        SetStatus(status);
    }

    private static async Task SignIn()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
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
            info = $"Code : {_code}   Joueurs {NetworkPlayer.All.Count}/{MaxPlayers}";
        }
        if (_info.text != info) _info.text = info;
    }

    private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        string refusal = Started ? StartedReason
            : _manager.ConnectedClientsIds.Count >= MaxPlayers ? FullReason
            : string.Empty;
        response.Approved = refusal.Length == 0;
        response.CreatePlayerObject = response.Approved;
        response.Reason = refusal;
    }

    private void OnClientConnected(ulong id)
    {
        if (_manager.IsServer || id != _manager.LocalClientId) return;
        Connecting = false;
        SetStatus(string.Empty);
    }

    private void OnClientDisconnected(ulong id)
    {
        if (_leaving || _manager.IsServer) return;

        if (Connecting)
        {
            string reason = _manager.DisconnectReason;
            bool refused = reason == FullReason || reason == StartedReason;
            Connecting = false;
            _manager.Shutdown();
            SetStatus(refused ? reason : "Impossible de rejoindre la partie");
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
}
