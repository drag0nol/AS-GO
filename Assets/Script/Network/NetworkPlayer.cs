using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public enum SHOT_TYPE : byte { AKIMBO, SMG }

// What the other players see of someone. The owner keeps playing with the scene's first person rig
// and this object only mirrors it over the network.
[RequireComponent(typeof(NetworkTransform))]
public sealed class NetworkPlayer : NetworkBehaviour
{
    [Header("Model")]
    [SerializeField] private GameObject _visual;
    [SerializeField] private Animator _animator;
    [SerializeField] private Collider _collider;
    [SerializeField] private Material _bodyMaterial;
    [SerializeField] private Material _gillMaterial;
    [SerializeField] private Mesh _extraArms;

    [Header("Effects")]
    [SerializeField] private GameObject _akimboBullet;
    [SerializeField] private GameObject _smgBullet;
    [SerializeField] private PsybeamVfx _beam;
    [SerializeField] private Vector3 _beamOffset = new(0f, -0.45f, 0.74f);
    [SerializeField] private float _beamRange = 50f;

    private readonly NetworkVariable<int> _health = new(100, writePerm: NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<bool> _ready = new(writePerm: NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<int> _skin = new(-1, writePerm: NetworkVariableWritePermission.Owner);

    public static readonly List<NetworkPlayer> All = new();

    public static NetworkPlayer Local { get; private set; }
    public bool Ready => _ready.Value;
    public bool Alive => _ready.Value && _health.Value > 0;

    private PlayerMotor _motor;
    private WeaponBrain _weapons;
    private bool _wasDead;
    private int _deathWave;
    private bool _beamFiring;
    private float _beamStart;
    private int _shownSkin = -1;
    private Material _shownBody, _shownGills;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
        Local = null;
    }

    // Where enemies should go: the closest living player, or the only player when playing solo.
    public static Transform NearestTarget(Vector3 from)
    {
        var session = NetSession.Instance;
        if (!session) return null;
        Transform local = session.Player.transform;
        if (!NetSession.Active) return local.gameObject.activeInHierarchy ? local : null;

        Transform best = null;
        float bestDistance = float.MaxValue;
        foreach (var player in All)
        {
            if (!player.Alive) continue;
            Transform target = player.IsOwner ? local : player.transform;
            float distance = (target.position - from).sqrMagnitude;
            if (distance >= bestDistance) continue;
            best = target;
            bestDistance = distance;
        }
        return best;
    }

    public override void OnNetworkSpawn()
    {
        All.Add(this);
        _visual.SetActive(false);
        _collider.enabled = false;
        _beam.gameObject.SetActive(false);
        foreach (var part in _visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (part.sharedMesh == _extraArms) part.enabled = false;
        _shownBody = _bodyMaterial;
        _shownGills = _gillMaterial;

        if (!IsOwner) return;
        Local = this;
        var player = NetSession.Instance.Player;
        _motor = player.GetComponentInChildren<PlayerMotor>(true);
        _weapons = player.GetComponentInChildren<WeaponBrain>(true);
    }

    public override void OnNetworkDespawn()
    {
        All.Remove(this);
        if (Local == this) Local = null;
    }

    private void Update()
    {
        if (!IsSpawned) return;
        if (IsOwner) Publish();
        else Display();
    }

    private void Publish()
    {
        var player = NetSession.Instance.Player;
        if (!player.gameObject.activeInHierarchy) return;

        Transform source = player.transform;
        transform.SetPositionAndRotation(source.position, source.rotation);
        _health.Value = player.LifeSystem.Health;
        if (AxolotlPalette.Current) _skin.Value = AxolotlPalette.Current.PlayerRow;

        if (_ready.Value) return;
        GetComponent<NetworkTransform>().Teleport(source.position, source.rotation, transform.localScale);
        _ready.Value = true;
    }

    private void Display()
    {
        bool ready = _ready.Value;
        if (_visual.activeSelf != ready) _visual.SetActive(ready);
        _collider.enabled = Alive;
        if (!ready) return;

        ApplySkin();
        bool dead = _health.Value <= 0;
        _animator.speed = dead ? 0f : 1f;
        // Knocked out players float belly up.
        _visual.transform.localRotation = Quaternion.Euler(0f, 0f, dead ? 180f : 0f);
    }

    private void ApplySkin()
    {
        if (_skin.Value == _shownSkin || _skin.Value < 0 || !AxolotlPalette.Current) return;
        _shownSkin = _skin.Value;
        AxolotlSkin skin = AxolotlPalette.Current.GetSkin(_shownSkin);
        foreach (var part in _visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var slots = part.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == _shownBody) slots[i] = skin.Body;
                else if (slots[i] == _shownGills) slots[i] = skin.Gills;
            }
            part.sharedMaterials = slots;
        }
        _shownBody = skin.Body;
        _shownGills = skin.Gills;
    }

    // Owner side: death, respawn at the next wave and input locking (the world never pauses online).
    private void LateUpdate()
    {
        if (!IsSpawned) return;
        if (!IsOwner)
        {
            DrawBeam();
            return;
        }

        var session = NetSession.Instance;
        var player = session.Player;
        if (!player.gameObject.activeInHierarchy) return;

        var state = NetworkGameState.Current;
        bool over = state && state.IsOver;
        var life = player.LifeSystem;

        if (life.IsDead && !_wasDead)
        {
            _deathWave = session.Waves.CurrentWave;
            player.Rigidbody.linearVelocity = Vector3.zero;
        }
        else if (life.IsDead && !over && session.Waves.CurrentWave > _deathWave)
        {
            life.Revive();
            session.Session.PlaceAtStart();
        }
        _wasDead = life.IsDead;
        session.SetBanner(life.IsDead && !over ? "K.O. !\nRetour à la prochaine vague" : string.Empty);

        bool locked = life.IsDead || over || session.Pause.IsOpen;
        _motor.InputLocked = locked;
        if (!session.Pause.IsResuming && _weapons.enabled == locked) _weapons.enabled = !locked;
    }

    public void ReportShot(SHOT_TYPE type, Transform muzzle, bool leftHand)
    {
        if (IsSpawned && IsOwner) ShotRpc(type, muzzle.position, muzzle.rotation, leftHand);
    }

    public void ReportSwing(bool leftHand)
    {
        if (IsSpawned && IsOwner) SwingRpc(leftHand);
    }

    public void ReportBeam(bool firing)
    {
        if (IsSpawned && IsOwner) BeamRpc(firing);
    }

    [Rpc(SendTo.NotMe)]
    private void ShotRpc(SHOT_TYPE type, Vector3 position, Quaternion rotation, bool leftHand)
    {
        var bullet = Instantiate(type == SHOT_TYPE.SMG ? _smgBullet : _akimboBullet, position, rotation);
        if (bullet.TryGetComponent(out AkimboBulletBehaviour akimbo)) akimbo.Cosmetic = true;
        if (bullet.TryGetComponent(out SMGBulletBehaviour smg)) smg.Cosmetic = true;
        if (AxolotlPalette.Current && _shownSkin >= 0) AxolotlPalette.Current.GetSkin(_shownSkin).ApplyEffects(bullet);
        PlayShoot(leftHand);
    }

    [Rpc(SendTo.NotMe)]
    private void SwingRpc(bool leftHand) => PlayShoot(leftHand);

    [Rpc(SendTo.NotMe)]
    private void BeamRpc(bool firing)
    {
        _beamFiring = firing;
        _beamStart = Time.time;
        if (!firing) _beam.gameObject.SetActive(false);
        else if (AxolotlPalette.Current && _shownSkin >= 0)
            AxolotlPalette.Current.GetSkin(_shownSkin).ApplyEffects(_beam.gameObject);
    }

    private void PlayShoot(bool leftHand)
    {
        if (_animator.isActiveAndEnabled) _animator.SetTrigger(leftHand ? "shoot_G" : "shoot_D");
    }

    private void DrawBeam()
    {
        if (!_beamFiring) return;
        float elapsed = Time.time - _beamStart;
        if (elapsed >= _beam.ChargeSeconds + _beam.BeamSeconds)
        {
            _beamFiring = false;
            _beam.gameObject.SetActive(false);
            return;
        }

        Vector3 origin = transform.TransformPoint(_beamOffset);
        float distance = _beamRange;
        foreach (var hit in Physics.RaycastAll(origin, transform.forward, _beamRange,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(transform)) distance = Mathf.Min(distance, hit.distance);
        }

        _beam.gameObject.SetActive(true);
        _beam.transform.SetPositionAndRotation(origin, transform.rotation);
        _beam.SampleFrame(elapsed, distance);
    }
}
