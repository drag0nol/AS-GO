using UnityEngine;

[DisallowMultipleComponent]
public sealed class AxolotlColor : MonoBehaviour
{
    [SerializeField] private Material _grayBody;
    [SerializeField] private Material _grayGills;
    [SerializeField] private Renderer _head;
    [SerializeField] private Renderer _body;
    [SerializeField] private Renderer _arms;
    [SerializeField] private Renderer[] _gills;

    private LifeSystem _life;
    public AxolotlSkin Skin { get; private set; }

    private void Awake()
    {
        _life = GetComponent<EnemyReferences>().LifeSystem;
        _life.OnDeath += TurnGray;

        if (!AxolotlPalette.Current) return;
        Apply(AxolotlPalette.Current.PickEnemy());
    }

    public int Row => Skin != null && AxolotlPalette.Current ? AxolotlPalette.Current.RowOf(Skin) : 0;

    public void SetRow(int row)
    {
        if (AxolotlPalette.Current) Apply(AxolotlPalette.Current.GetSkin(row));
    }

    private void Apply(AxolotlSkin skin)
    {
        Skin = skin;
        ApplyMaterials(skin.Body, skin.Gills);
    }

    private void OnDestroy()
    {
        if (_life) _life.OnDeath -= TurnGray;
    }

    private void TurnGray()
    {
        ApplyMaterials(_grayBody, _grayGills);
    }

    private void ApplyMaterials(Material body, Material gills)
    {
        Material[] head = _head.sharedMaterials;
        head[1] = body;
        _head.sharedMaterials = head;
        _body.sharedMaterial = body;
        _arms.sharedMaterial = body;
        foreach (Renderer gill in _gills)
            gill.sharedMaterial = gills;
    }
}
