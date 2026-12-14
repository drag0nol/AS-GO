using UnityEngine;

/// <summary>Local +Z beam. Only controls the visual lifetime of this instance.</summary>
[DisallowMultipleComponent]
public sealed class PsybeamVfx : MonoBehaviour
{
    private static readonly int BeamState = Shader.PropertyToID("_BeamState");
    private const float ReleaseSeconds = 0.32f;

    [SerializeField] private MeshRenderer _render;
    [Tooltip("Local distance along +Z in metres. The edit-mode preview uses the default 6 m.")]
    [SerializeField, Min(0.1f)] private float _length = 6f;
    [SerializeField, Min(0f)] private float _chargeSeconds = 0.32f;
    [SerializeField, Min(0.1f)] private float _beamSeconds = 0.95f;
    [Tooltip("If disabled, the effect fades once and stays hidden until Play or reactivation.")]
    [SerializeField] private bool _loop = true;
    [SerializeField, Min(0f)] private float _repeatDelay = 0.25f;

    private MaterialPropertyBlock _properties;
    private float _elapsed;
    private float _lastLength;
    private bool _playing;

    public float Length
    {
        get => _length;
        set => _length = Mathf.Max(0.1f, value);
    }

    private void OnEnable() => Play();

    public void Play()
    {
        if (!_render)
        {
            Debug.LogError("PsybeamVfx needs its Render child assigned.", this);
            enabled = false;
            return;
        }

        _properties ??= new MaterialPropertyBlock();
        _render.GetPropertyBlock(_properties);
        _elapsed = 0f;
        _lastLength = 0f;
        _playing = true;
        ApplyFrame();
    }

    private void Update()
    {
        if (!_playing) return;
        _elapsed += Time.deltaTime;
        ApplyFrame();
    }

    private void ApplyFrame()
    {
        float duration = _chargeSeconds + _beamSeconds + ReleaseSeconds;
        if (_loop && _elapsed >= duration + _repeatDelay)
            _elapsed %= duration + _repeatDelay;

        _render.enabled = _elapsed < duration;
        if (!_render.enabled)
        {
            _playing = _loop;
            return;
        }

        if (_lastLength != _length)
        {
            // The shader moves the end cap beyond the source mesh when the length increases.
            _render.localBounds = new Bounds(Vector3.forward * (_length * 0.5f),
                new Vector3(3.6f, 3.6f, _length + 3f));
            _lastLength = _length;
        }

        float shotTime = _elapsed - _chargeSeconds;
        float charge = _chargeSeconds > 0f ? Mathf.Clamp01(_elapsed / _chargeSeconds) : 1f;
        float release = Mathf.Clamp01((shotTime - _beamSeconds) / ReleaseSeconds);
        _properties.SetVector(BeamState, new Vector4(shotTime, charge, release, _length));
        _render.SetPropertyBlock(_properties);
    }

    private void OnDisable()
    {
        _playing = false;
        if (_render) _render.enabled = false;
    }
}
