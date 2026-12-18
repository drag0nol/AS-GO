using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(LifeSystem))]
public sealed class MaterialFlash : MonoBehaviour
{
    [SerializeField] private Transform _visualRoot;
    [SerializeField] private Material _flashMaterial;
    [SerializeField, Min(0f)] private float _flashDuration = 0.2f;

    private LifeSystem _life;
    private SkinnedMeshRenderer[] _renderers;
    private Material[][] _originalMaterials;
    private Material[][] _flashMaterials;
    private bool _isFlashing;

    private void OnEnable()
    {
        _life = GetComponent<LifeSystem>();
        _life.OnDamage += OnDamage;
    }

    private void OnDisable()
    {
        _life.OnDamage -= OnDamage;
        StopFlash();
    }

    private void Initialize()
    {
        _renderers = _visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        _originalMaterials = new Material[_renderers.Length][];
        _flashMaterials = new Material[_renderers.Length][];
        for (int i = 0; i < _renderers.Length; i++)
        {
            _originalMaterials[i] = _renderers[i].sharedMaterials;
            _flashMaterials[i] = new Material[_originalMaterials[i].Length];
            System.Array.Fill(_flashMaterials[i], _flashMaterial);
        }
    }

    private void OnDamage(int previousHealth, int newHealth)
    {
        if (newHealth >= previousHealth) return;
        if (newHealth == 0)
        {
            StopFlash();
            return;
        }

        if (!_visualRoot || !_flashMaterial || _flashDuration <= 0f) return;
        if (_renderers == null) Initialize();

        if (!_isFlashing)
        {
            for (int i = 0; i < _renderers.Length; i++)
                _renderers[i].sharedMaterials = _flashMaterials[i];
            _isFlashing = true;
        }

        CancelInvoke(nameof(StopFlash));
        Invoke(nameof(StopFlash), _flashDuration);
    }

    private void StopFlash()
    {
        if (!_isFlashing) return;

        CancelInvoke(nameof(StopFlash));
        _isFlashing = false;
        for (int i = 0; i < _renderers.Length; i++)
            if (_renderers[i]) _renderers[i].sharedMaterials = _originalMaterials[i];
    }
}
