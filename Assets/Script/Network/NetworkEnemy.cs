using Unity.Netcode;
using UnityEngine;

// The host simulates enemies; the other players receive their position, health, skin and shots.
public sealed class NetworkEnemy : NetworkBehaviour
{
    [SerializeField] private EnemyReferences _references;
    [SerializeField] private EnemyMotor _motor;
    [SerializeField] private AxolotlColor _appearance;
    [SerializeField] private EnemyShooter[] _shooters;

    private readonly NetworkVariable<int> _health = new();
    private readonly NetworkVariable<int> _maxHealth = new();
    private readonly NetworkVariable<int> _skinRow = new();

    private bool _listed;

    public override void OnNetworkSpawn()
    {
        LifeSystem life = _references.LifeSystem;
        if (IsServer)
        {
            _maxHealth.Value = life.MaxHealth;
            _health.Value = life.Health;
            _skinRow.Value = _appearance.Row;
            return;
        }

        _motor.enabled = false;
        foreach (var shooter in _shooters) shooter.enabled = false;
        _references.RigidBody.isKinematic = true;
        _references.RigidBody.interpolation = RigidbodyInterpolation.None;

        _appearance.SetRow(_skinRow.Value);
        life.DamageRedirect = DamageRpc;
        life.Replicate(_health.Value, _maxHealth.Value);
        _health.OnValueChanged += OnHealthChanged;
    }

    public override void OnNetworkDespawn()
    {
        _health.OnValueChanged -= OnHealthChanged;
    }

    private void Update()
    {
        if (!IsSpawned) return;
        LifeSystem life = _references.LifeSystem;
        if (IsServer)
        {
            _health.Value = life.Health;
            return;
        }

        // The minimap only listens once this player's HUD is active.
        var waves = NetSession.Instance.Waves;
        if (_listed || !waves.isActiveAndEnabled) return;
        _listed = true;
        if (!life.IsDead) waves.RegisterReplica(gameObject, life);
    }

    private void OnHealthChanged(int previous, int current)
    {
        _references.LifeSystem.Replicate(current, _maxHealth.Value);
    }

    public void BroadcastShot(EnemyShooter shooter, Vector3 origin, Quaternion aim)
    {
        if (IsSpawned && IsServer) ShotRpc((byte)System.Array.IndexOf(_shooters, shooter), origin, aim);
    }

    [Rpc(SendTo.NotServer)]
    private void ShotRpc(byte shooter, Vector3 origin, Quaternion aim)
    {
        if (shooter < _shooters.Length) _shooters[shooter].PlayShot(origin, aim);
    }

    [Rpc(SendTo.Server)]
    private void DamageRpc(int amount)
    {
        if (amount > 0) _references.LifeSystem.TakeDamage(amount);
    }
}
