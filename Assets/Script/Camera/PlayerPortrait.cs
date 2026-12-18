using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(CinemachineCamera))]
public sealed class PlayerPortrait : MonoBehaviour
{
    [SerializeField] private CinemachineBrain _brain;
    [SerializeField] private CinemachineCamera _fps;
    [SerializeField] private Transform _player;
    [SerializeField] private Animator _template;
    [SerializeField] private Material _body;
    [SerializeField] private Material _gills;
    [SerializeField] private Mesh _extraArms;
    [SerializeField] private int _deadRow;
    [SerializeField] private SkinnedMeshRenderer[] _firstPerson;
    [SerializeField] private Vector3 _modelOffset;
    [SerializeField] private Vector3 _cameraOffset;
    [SerializeField, Range(0f, .4f)] private float _screenOffset;
    [SerializeField, Min(.1f)] private float _blendSeconds;
    [SerializeField] private LayerMask _scenery;

    private static readonly float[] ViewAngles = { 0f, 60f, -45f, 100f, -90f, 180f };

    private Animator _model;
    private SkinnedMeshRenderer[] _parts;
    private CinemachineCamera _camera;
    private CinemachineBlendDefinition _previousBlend;
    private int _standbyPriority;
    private bool _showing;
    private float _hideDistanceSquared;

    private void Awake()
    {
        _camera = GetComponent<CinemachineCamera>();
        _standbyPriority = _camera.Priority.Value;
    }

    private Quaternion Heading()
    {
        return Quaternion.LookRotation(Vector3.Cross(_player.right, Vector3.up), Vector3.up);
    }

    private void LateUpdate()
    {
        if (!_player.gameObject.activeInHierarchy) return;
        if (!_showing)
        {
            SetView(Heading() * _cameraOffset);
            return;
        }

        bool inside = (_brain.transform.position - _player.position).sqrMagnitude < _hideDistanceSquared;
        foreach (var part in _parts)
            if (part.forceRenderingOff != inside) part.forceRenderingOff = inside;
    }

    private Quaternion FramePlayer(bool defeated)
    {
        var heading = Heading();
        var offset = _cameraOffset;
        if (defeated) offset.y = -offset.y;
        if (_brain.TryGetComponent<FisherStrike.Jade.JadeUnderwater>(out var lake))
            offset.y = Mathf.Min(offset.y, lake.SurfaceHeight - _player.position.y - .2f);

        float distance = offset.magnitude;
        float best = 0f;
        var bestHeading = heading;
        foreach (float angle in ViewAngles)
        {
            var candidate = Quaternion.AngleAxis(angle, Vector3.up) * heading;
            var direction = candidate * offset.normalized;
            if (!Physics.SphereCast(_player.position, .25f, direction, out var hit,
                    distance, _scenery, QueryTriggerInteraction.Ignore))
            {
                best = distance;
                bestHeading = candidate;
                break;
            }
            if (hit.distance > best)
            {
                best = hit.distance;
                bestHeading = candidate;
            }
        }

        float range = Mathf.Max(.2f, best);
        _hideDistanceSquared = range * range * .09f;
        SetView(bestHeading * offset.normalized * range);
        return bestHeading;
    }

    private void SetView(Vector3 offset)
    {
        float halfHeight = Mathf.Tan(_camera.Lens.FieldOfView * Mathf.Deg2Rad * .5f);
        float pan = Mathf.Atan(2f * _screenOffset * halfHeight * _brain.OutputCamera.aspect) * Mathf.Rad2Deg;
        var rotation = Quaternion.LookRotation(-offset) * Quaternion.Euler(0f, -pan, 0f);
        transform.SetPositionAndRotation(_player.position + offset, rotation);
    }

    public void Show(bool defeated)
    {
        _showing = true;
        var heading = FramePlayer(defeated);
        _previousBlend = _brain.DefaultBlend;
        _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, _blendSeconds);
        _camera.Priority = _fps.Priority.Value + 1;
        foreach (var part in _firstPerson) part.forceRenderingOff = true;

        if (!_model)
        {
            _model = Instantiate(_template);
            _model.updateMode = AnimatorUpdateMode.UnscaledTime;
            _parts = _model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var part in _parts)
                if (part.sharedMesh == _extraArms) part.enabled = false;
        }
        ApplySkin(defeated ? AxolotlPalette.Current.GetSkin(_deadRow) : AxolotlPalette.Current.Player);

        var rotation = defeated ? Quaternion.LookRotation(heading * Vector3.forward, Vector3.down) : heading;
        _model.transform.SetPositionAndRotation(_player.position + rotation * _modelOffset, rotation);
        _model.gameObject.SetActive(true);
        for (int i = 1; i < _model.layerCount; i++) _model.SetLayerWeight(i, 0f);
        _model.Update(0f);
        _model.speed = defeated ? 0f : 1f;
    }

    private void ApplySkin(AxolotlSkin skin)
    {
        if (_body == skin.Body) return;
        foreach (var part in _parts)
        {
            var slots = part.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == _body) slots[i] = skin.Body;
                else if (slots[i] == _gills) slots[i] = skin.Gills;
            }
            part.sharedMaterials = slots;
        }
        _body = skin.Body;
        _gills = skin.Gills;
    }

    public IEnumerator ReturnToPlayer()
    {
        _camera.Priority = _standbyPriority;
        do { yield return null; }
        while (_brain.IsBlending || !ReferenceEquals(_brain.ActiveVirtualCamera, _fps));
        _model.gameObject.SetActive(false);
        foreach (var part in _firstPerson) part.forceRenderingOff = false;
        _brain.DefaultBlend = _previousBlend;
        _showing = false;
    }
}
