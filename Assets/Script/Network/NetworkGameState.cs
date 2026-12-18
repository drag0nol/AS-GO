using Unity.Netcode;
using UnityEngine;

// Spawned by the host: wave counter, timer, remaining enemies and end of game for everyone.
public sealed class NetworkGameState : NetworkBehaviour
{
    private enum Outcome : byte { Running, Victory, Defeat }

    private readonly NetworkVariable<int> _wave = new();
    private readonly NetworkVariable<int> _seconds = new();
    private readonly NetworkVariable<int> _alive = new();
    private readonly NetworkVariable<Outcome> _outcome = new();

    public static NetworkGameState Current { get; private set; }
    public bool IsOver => _outcome.Value != Outcome.Running;

    private bool _shown;

    public override void OnNetworkSpawn()
    {
        Current = this;
        if (IsServer) NetSession.Instance.Waves.OnVictory += Win;
    }

    public override void OnNetworkDespawn()
    {
        if (Current == this) Current = null;
        if (IsServer && NetSession.Instance && NetSession.Instance.Waves) NetSession.Instance.Waves.OnVictory -= Win;
    }

    private void Win()
    {
        if (!IsOver) _outcome.Value = Outcome.Victory;
    }

    private void Update()
    {
        if (!IsSpawned) return;
        var session = NetSession.Instance;
        var waves = session.Waves;

        if (IsServer)
        {
            _wave.Value = waves.CurrentWave;
            _seconds.Value = Mathf.CeilToInt(waves.TimeBeforeNextWave);
            _alive.Value = waves.AliveEnemies;
            if (!IsOver && EveryoneDown()) _outcome.Value = Outcome.Defeat;
        }
        else if (waves.isActiveAndEnabled)
        {
            waves.Replicate(_wave.Value, _seconds.Value, _alive.Value);
        }

        if (_shown || !IsOver || !session.Player.gameObject.activeInHierarchy) return;
        _shown = true;
        session.SetBanner(string.Empty);
        session.Session.ShowNetworkResult(_outcome.Value == Outcome.Victory);
    }

    private static bool EveryoneDown()
    {
        bool anyReady = false;
        foreach (var player in NetworkPlayer.All)
        {
            if (player.Alive) return false;
            anyReady |= player.Ready;
        }
        return anyReady;
    }
}
