using System.Collections.Generic;
using UnityEngine;

public sealed class AxolotlSkin
{
    private enum Column { Body, Gills, Highlight, Button, Border, Ink, Crest }

    public readonly Material Body, Gills;
    public readonly Color Skin, Accent, Highlight, Button, Border, Ink;
    private readonly Color _crest, _depth, _glint;
    private readonly MaterialPropertyBlock _block = new();
    private readonly List<Renderer> _parts = new();

    private static readonly int CrestId = Shader.PropertyToID("_Crest");
    private static readonly int DepthId = Shader.PropertyToID("_Depth");
    private static readonly int GlintId = Shader.PropertyToID("_Glint");
    private static readonly int TintId = Shader.PropertyToID("_Tint");

    public AxolotlSkin(Texture2D atlas, int row, Material template)
    {
        Color Swatch(Column column) => atlas.GetPixel((int)column, row);
        Material Surface(Column column)
        {
            var mat = new Material(template) { color = Color.white, mainTexture = atlas };
            mat.mainTextureScale = Vector2.zero;
            mat.mainTextureOffset = new Vector2(((int)column + .5f) / atlas.width, (row + .5f) / atlas.height);
            return mat;
        }

        Body = Surface(Column.Body);
        Gills = Surface(Column.Gills);
        Skin = Swatch(Column.Body);
        Accent = Swatch(Column.Gills);
        Highlight = Swatch(Column.Highlight);
        Button = Swatch(Column.Button);
        Border = Swatch(Column.Border);
        Ink = Swatch(Column.Ink);
        _crest = Swatch(Column.Crest).linear;
        _depth = Accent.linear;
        _glint = Highlight.linear;
    }

    public void ApplyEffects(GameObject effect)
    {
        effect.GetComponentsInChildren(true, _parts);
        foreach (var part in _parts)
        {
            part.GetPropertyBlock(_block);
            _block.SetVector(CrestId, _crest);
            _block.SetVector(DepthId, _depth);
            _block.SetVector(GlintId, _glint);
            _block.SetVector(TintId, _glint);
            part.SetPropertyBlock(_block);
        }
        _parts.Clear();
    }
}

[DefaultExecutionOrder(-200)]
public sealed class AxolotlPalette : MonoBehaviour
{
    [SerializeField] private Texture2D _atlas;
    [SerializeField] private Material _template;
    [SerializeField] private int _defaultRow;
    [SerializeField] private int[] _enemyRows;

    private static int _selection;
    private AxolotlSkin[] _skins;
    private readonly List<AxolotlSkin> _available = new();
    public static AxolotlPalette Current { get; private set; }
    public AxolotlSkin Player => _skins[_selection];
    public AxolotlSkin GetSkin(int row) => _skins[row];
    public int PlayerRow => _selection;
    public int RowOf(AxolotlSkin skin) => System.Array.IndexOf(_skins, skin);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSelection()
    {
        Current = null;
        _selection = -1;
    }

    private void Awake()
    {
        _skins = new AxolotlSkin[_atlas.height];
        for (int i = 0; i < _skins.Length; i++)
            _skins[i] = new AxolotlSkin(_atlas, i, _template);
        Select(_selection >= 0 && _selection < _skins.Length ? _selection : _defaultRow);
        Current = this;
    }

    public void Select(int row)
    {
        _selection = row;
        _available.Clear();
        foreach (int i in _enemyRows)
            if (i != row && i >= 0 && i < _skins.Length && !_available.Contains(_skins[i]))
                _available.Add(_skins[i]);

        if (_available.Count == 0)
            throw new System.InvalidOperationException("The enemy palette needs at least two distinct rows.");
    }

    public AxolotlSkin PickEnemy() => _available[Random.Range(0, _available.Count)];

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (_skins == null) return;
        foreach (var skin in _skins)
        {
            Destroy(skin.Body);
            Destroy(skin.Gills);
        }
    }
}
