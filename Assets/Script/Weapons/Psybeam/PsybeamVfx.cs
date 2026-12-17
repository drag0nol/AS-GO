using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class PsybeamVfx : MonoBehaviour
{
    private static readonly int BeamState = Shader.PropertyToID("_BeamState");
    private const float ReleaseSeconds = 0.32f;
    // PsybeamRays extends the tip from the emitter to the hit point over 90 ms.
    private const float BeamTravelSeconds = 0.09f;

    [SerializeField] private MeshRenderer[] _renderers;
    [SerializeField] private MeshRenderer _impactRays;
    [SerializeField] private MeshRenderer[] _fpsChargeOnly = System.Array.Empty<MeshRenderer>();
    [SerializeField, Min(0.01f)] private float _fpsBeamRadius = 0.405f;
    [SerializeField, Min(0.1f)] private float _length = 6f;
    [SerializeField, Min(0f)] private float _chargeSeconds = 1.5f;
    [SerializeField, Min(0.1f)] private float _beamSeconds = 3f;
    [SerializeField] private bool _loop = true;
    [SerializeField, Min(0f)] private float _repeatDelay = 0.25f;

    private MaterialPropertyBlock _properties;
    private float _elapsed;
    private float _lastLength;
    private Vector3 _lastScale;
    private bool _playing;

    public float ChargeSeconds => _chargeSeconds;
    public float BeamSeconds => _beamSeconds;

    public void SampleFrame(float elapsed, float distance)
    {
        _playing = false;
        _elapsed = elapsed;
        _length = Mathf.Max(0.001f, distance);
        ApplyFrame();
    }

    public float Length
    {
        get => _length;
        set => _length = Mathf.Max(0.1f, value);
    }

    private void OnEnable()
    {
        if (Application.IsPlaying(gameObject)) Play();
        else ApplyFrame();
    }

    public void Play()
    {
        if (_renderers == null || _renderers.Length == 0)
        {
            Debug.LogError("PsybeamVfx needs its effect renderers assigned.", this);
            enabled = false;
            return;
        }

        _elapsed = 0f;
        _lastLength = 0f;
        _playing = true;
        ApplyFrame();
    }

    private void Update()
    {
        if (!Application.IsPlaying(gameObject))
        {
            if (_lastLength != _length || _lastScale != transform.lossyScale)
                ApplyFrame();
            return;
        }

        if (!_playing) return;
        _elapsed += Time.deltaTime;
        ApplyFrame();
    }

    // The emitter keeps its world size even when the beam is scaled down.
    private static float LocalPadding(float size, float scale) =>
        size / Mathf.Clamp(Mathf.Abs(scale), 0.00001f, 1f);

    [ContextMenu("ApplyFrame")]
    private void ApplyFrame()
    {
        if (_renderers == null || _renderers.Length == 0) return;

        Vector3 scale = transform.lossyScale;
        if (_lastLength != _length || _lastScale != scale)
        {
            var bounds = new Bounds(Vector3.forward * (_length * 0.5f),
                new Vector3(LocalPadding(3.6f, scale.x), LocalPadding(3.6f, scale.y),
                    _length + LocalPadding(3f, scale.z)));
            foreach (var part in _renderers)
                if (part) part.localBounds = bounds;
            _lastLength = _length;
            _lastScale = scale;
        }

        if (!Application.IsPlaying(gameObject))
        {
            // Negative charge keeps the shader in its animated preview state.
            SetFrame(new Vector4(0f, -1f, 0f, _length));
            return;
        }

        float duration = _chargeSeconds + _beamSeconds + ReleaseSeconds;
        if (_loop && _elapsed >= duration + _repeatDelay)
            _elapsed %= duration + _repeatDelay;

        if (_elapsed >= duration)
        {
            foreach (var part in _renderers)
                if (part) part.forceRenderingOff = true;
            _playing = _loop;
            return;
        }

        float shotTime = _elapsed - _chargeSeconds;
        float charge = _chargeSeconds > 0f ? Mathf.Clamp01(_elapsed / _chargeSeconds) : 1f;
        float release = Mathf.Clamp01((shotTime - _beamSeconds) / ReleaseSeconds);
        SetFrame(new Vector4(shotTime, charge, release, _length));
    }

    private void SetFrame(Vector4 state)
    {
        _properties ??= new MaterialPropertyBlock();
        // Keep inactive parts in sync without changing their active or enabled state.
        foreach (var part in _renderers)
        {
            if (!part) continue;
            bool hide = part == _impactRays && state.y >= 0f && state.x < BeamTravelSeconds;
            part.GetPropertyBlock(_properties);
            // In first person the emitter is just in front of the camera.
            if (!_playing && Application.IsPlaying(gameObject))
            {
                _properties.SetFloat("_Radius", state.x < 0f ? 0.045f : _fpsBeamRadius);
                _properties.SetFloat("_Spread", 0.19f);
                _properties.SetFloat("_Glow", 0.22f);
                // Large effects at the source obscure the beam when seen along its axis.
                hide |= state.x >= 0f && System.Array.IndexOf(_fpsChargeOnly, part) >= 0;
            }
            part.forceRenderingOff = hide;
            _properties.SetVector(BeamState, state);
            part.SetPropertyBlock(_properties);
        }
    }

    private void OnDisable()
    {
        _playing = false;
        _lastLength = 0f;
        if (_renderers == null) return;
        bool playing = Application.IsPlaying(gameObject);
        foreach (var part in _renderers)
        {
            if (!part) continue;
            part.forceRenderingOff = playing;
            if (playing) continue;
            part.ResetLocalBounds();
            part.SetPropertyBlock(null);
        }
    }
}
