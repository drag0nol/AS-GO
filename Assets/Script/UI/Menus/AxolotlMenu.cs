using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AxolotlMenu : MonoBehaviour
{
    [System.Serializable]
    private struct ThemedButton
    {
        public Selectable button;
        public Image border;
        public TMP_Text label;
        public int row;

        public void Apply(AxolotlPalette palette)
        {
            var skin = row < 0 ? palette.Player : palette.GetSkin(row);
            border.color = skin.Border;
            label.color = skin.Ink;
            var colors = button.colors;
            colors.normalColor = skin.Button;
            colors.highlightedColor = colors.selectedColor = Color.Lerp(skin.Button, Color.white, .28f);
            colors.pressedColor = Color.Lerp(skin.Button, skin.Border, .25f);
            colors.colorMultiplier = 1;
            button.colors = colors;
        }
    }

    [SerializeField] private AxolotlPalette _palette;
    [SerializeField] private GameObject _main;
    [SerializeField] private GameObject _credits;
    [SerializeField] private Button _creditsButton;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private ThemedButton[] _buttons;
    [SerializeField] private Graphic[] _primary;
    [SerializeField] private Graphic[] _secondary;
    [SerializeField] private Graphic[] _dark;

    [Header("Player")]
    [SerializeField] private Renderer[] _body;
    [SerializeField] private Renderer[] _gills;
    [SerializeField] private GameObject _beam;
    private Material _titleMaterial;

    private void Awake()
    {
        _titleMaterial = _title.fontMaterial;
        foreach (var view in _buttons)
        {
            int row = view.row;
            if (row >= 0 && view.button is Button choice) choice.onClick.AddListener(() => Choose(row));
        }
        ApplySkin();
    }

    public void ShowCredits()
    {
        _main.SetActive(false);
        _credits.SetActive(true);
        MenuFocus.SelectFirst(_credits);
    }

    private void Choose(int row)
    {
        _palette.Select(row);
        ApplySkin();
        _credits.SetActive(false);
        _main.SetActive(true);
        _creditsButton.Select();
    }

    private void ApplySkin()
    {
        var skin = _palette.Player;
        foreach (var part in _body)
        {
            var slots = part.sharedMaterials;
            var previous = slots[slots.Length - 1];
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == previous) slots[i] = skin.Body;
            part.sharedMaterials = slots;
        }
        foreach (var part in _gills) part.sharedMaterial = skin.Gills;
        skin.ApplyEffects(_beam);

        _title.color = skin.Skin;
        _titleMaterial.SetColor(ShaderUtilities.ID_OutlineColor, skin.Accent);
        foreach (var button in _buttons) button.Apply(_palette);
        Tint(_primary, skin.Skin);
        Tint(_secondary, skin.Accent);
        Tint(_dark, skin.Ink);
    }

    private static void Tint(Graphic[] graphics, Color color)
    {
        foreach (var graphic in graphics)
        {
            color.a = graphic.color.a;
            graphic.color = color;
        }
    }

    private void OnDestroy()
    {
        if (_titleMaterial) Destroy(_titleMaterial);
    }
}
