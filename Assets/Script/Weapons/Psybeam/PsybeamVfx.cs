using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class PsybeamVfx : MonoBehaviour
{
    private static readonly int BeamState = Shader.PropertyToID("_BeamState");
    private const float ReleaseSeconds = 0.32f;

    [SerializeField] private MeshRenderer _render;
    [SerializeField, Min(0.1f)] private float _length = 6f;
    [SerializeField, Min(0f)] private float _chargeSeconds = 0.32f;
    [SerializeField, Min(0.1f)] private float _beamSeconds = 0.95f;
    [SerializeField] private bool _loop = true;
    [SerializeField, Min(0f)] private float _repeatDelay = 0.25f;

    private MaterialPropertyBlock _properties;
    private float _elapsed;
    private float _lastLength;
    private Vector3 _lastScale;
    private bool _playing;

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
        if (!_render)
        {
            Debug.LogError("PsybeamVfx needs its Render child assigned.", this);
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
            if (_render && (_lastLength != _length || _lastScale != _render.transform.lossyScale))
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
        if (!_render) return;

        Vector3 scale = _render.transform.lossyScale;
        if (_properties == null || _lastLength != _length || _lastScale != scale)
        {
            _properties ??= new MaterialPropertyBlock();
            _render.GetPropertyBlock(_properties);
            _render.localBounds = new Bounds(Vector3.forward * (_length * 0.5f),
                new Vector3(LocalPadding(3.6f, scale.x), LocalPadding(3.6f, scale.y),
                    _length + LocalPadding(3f, scale.z)));
            _lastLength = _length;
            _lastScale = scale;
        }

        if (!Application.IsPlaying(gameObject))
        {
            // Negative charge keeps the shader in its animated preview state.
            _properties.SetVector(BeamState, new Vector4(0f, -1f, 0f, _length));
            _render.SetPropertyBlock(_properties);
            return;
        }

        float duration = _chargeSeconds + _beamSeconds + ReleaseSeconds;
        if (_loop && _elapsed >= duration + _repeatDelay)
            _elapsed %= duration + _repeatDelay;

        _render.enabled = _elapsed < duration;
        if (!_render.enabled)
        {
            _playing = _loop;
            return;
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
        _lastLength = 0f;
        if (!_render) return;
        if (Application.IsPlaying(gameObject)) _render.enabled = false;
        else
        {
            _render.ResetLocalBounds();
            _render.SetPropertyBlock(null);
        }
    }
}
