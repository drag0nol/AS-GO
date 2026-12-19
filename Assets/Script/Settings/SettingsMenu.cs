using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The "Options" screen of the home and pause menus. Its objects are in the Game scene and the UI prefab.
public sealed class SettingsMenu : MonoBehaviour
{
    [Serializable]
    public struct KeyRow
    {
        public Button button;
        public string label;
        public string action;
        [Tooltip("Direction of a keyboard movement binding (up, down, left, right).")]
        public string part;
        public bool gamepad;
    }

    [Serializable]
    public struct SliderRow
    {
        public Slider slider;
        public TMP_Text text;
    }

    public static bool IsOpen { get; private set; }

    [Header("Menu underneath")]
    [SerializeField] private CanvasGroup _below;
    [SerializeField] private Button _opener;
    [SerializeField] private Button _template;

    [Header("Pages: display, keyboard, gamepad")]
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _hint;
    [SerializeField] private Button[] _tabs;
    [SerializeField] private GameObject[] _pages;

    [Header("Controls")]
    [SerializeField] private Button _fullScreen;
    [SerializeField] private Button _resolution;
    [SerializeField] private SliderRow _mouse;
    [SerializeField] private SliderRow _gamepadSensitivity;
    [SerializeField] private SliderRow _volume;
    [SerializeField] private KeyRow[] _keys;
    [SerializeField] private Button _reset;
    [SerializeField] private Button _back;

    private readonly List<Action> _refresh = new();
    private InputActionRebindingExtensions.RebindingOperation _rebind;
    private bool _waiting;
    private int _rebindFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => IsOpen = false;

    private void Awake()
    {
        for (int i = 0; i < _tabs.Length; i++)
        {
            int page = i;
            _tabs[i].onClick.AddListener(() => Show(page));
        }

        Label(_fullScreen, () => Pair("Affichage", Screen.fullScreen ? "Plein écran" : "Fenêtré"));
        _fullScreen.onClick.AddListener(ToggleFullScreen);
        Label(_resolution, () => Pair("Résolution", $"{Screen.width} x {Screen.height}"));
        _resolution.onClick.AddListener(NextResolution);

        Bind(_mouse, "Souris", () => GameSettings.MouseSensitivity, GameSettings.SetMouseSensitivity, value => $"{value:0.00}");
        Bind(_gamepadSensitivity, "Manette", () => GameSettings.GamepadSensitivity, GameSettings.SetGamepadSensitivity, value => $"{value:0.00}");
        Bind(_volume, "Volume", () => GameSettings.Volume, GameSettings.SetVolume, value => $"{Mathf.RoundToInt(value * 100)} %");

        BindKeys(false);
        BindKeys(true);

        _reset.onClick.AddListener(() => { GameSettings.Reset(); Refresh(); });
        _back.onClick.AddListener(Close);
    }

    public void Open()
    {
        IsOpen = true;
        _below.alpha = 0f;
        _below.interactable = _below.blocksRaycasts = false;
        gameObject.SetActive(true);
        Paint();
        Show(0);
        _tabs[0].Select();
    }

    private void Close()
    {
        gameObject.SetActive(false);
        _below.alpha = 1f;
        _below.interactable = _below.blocksRaycasts = true;
        _opener.Select();
    }

    private void Update()
    {
        bool escape = Keyboard.current?.escapeKey.wasPressedThisFrame ?? false;
        if (_rebind != null)
        {
            if (escape || (Gamepad.current?.startButton.wasPressedThisFrame ?? false)) _rebind.Cancel();
            return;
        }
        if (_waiting || Time.frameCount <= _rebindFrame + 1) return;
        // Read here, after the input callbacks, so the pause menu still sees us open this frame.
        if (escape || (Gamepad.current?.buttonEast.wasPressedThisFrame ?? false)) Close();
    }

    private void OnDisable()
    {
        _rebind?.Cancel();
        _waiting = false;
        IsOpen = false;
        PlayerPrefs.Save();
    }

    private void Refresh()
    {
        foreach (var refresh in _refresh) refresh();
    }

    private void Show(int page)
    {
        for (int i = 0; i < _pages.Length; i++)
        {
            _pages[i].SetActive(i == page);
            _tabs[i].transform.localScale = Vector3.one * (i == page ? 0.65f : 0.52f);
        }
        _hint.text = page switch
        {
            1 => "Choisissez une action puis appuyez sur une touche (Échap annule)",
            2 => "Choisissez une action puis appuyez sur la manette (Start annule)",
            _ => string.Empty,
        };
        Refresh();
    }

    // Same colours as the menu buttons, which follow the chosen axolotl.
    private void Paint()
    {
        var graphics = _template.GetComponentsInChildren<Graphic>(true);
        var body = _template.colors.normalColor;
        var border = graphics.Length > 2 ? graphics[1].color : _template.GetComponentInChildren<TMP_Text>(true).color;
        _title.color = body;
        _title.fontMaterial.EnableKeyword("OUTLINE_ON");
        _title.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f);
        _title.fontMaterial.SetColor(ShaderUtilities.ID_OutlineColor, border);
        _title.fontMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
        _title.UpdateMeshPadding();
        _hint.color = body;
        foreach (var slider in GetComponentsInChildren<Slider>(true))
        {
            slider.transform.Find("Background").GetComponent<Image>().color = Color.Lerp(body, border, 0.35f);
            slider.fillRect.GetComponent<Image>().color = border;
            var colors = slider.colors;
            colors.normalColor = _template.GetComponentInChildren<TMP_Text>(true).color;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = border;
            slider.colors = colors;
        }
    }

    private void Label(Button button, Func<string> content)
    {
        var text = button.GetComponentInChildren<TMP_Text>(true);
        _refresh.Add(() => text.text = content());
    }

    private void Bind(SliderRow row, string label, Func<float> get, Action<float> set, Func<float, string> format)
    {
        row.slider.onValueChanged.AddListener(value =>
        {
            set(value);
            row.text.text = Pair(label, format(value));
        });
        _refresh.Add(() =>
        {
            row.slider.SetValueWithoutNotify(get());
            row.text.text = Pair(label, format(get()));
        });
    }

    private void BindKeys(bool gamepad)
    {
        var rows = new List<(InputAction action, int index)>();
        foreach (var key in _keys)
        {
            if (key.gamepad != gamepad) continue;
            var action = GameSettings.Actions ? GameSettings.Actions.FindAction(key.action) : null;
            int index = BindingIndex(action, key.part, gamepad);
            if (index < 0) continue;
            rows.Add((action, index));

            var button = key.button;
            string label = key.label;
            Label(button, () => Pair(label, Short(action.GetBindingDisplayString(index))));
            button.onClick.AddListener(() => StartCoroutine(Rebind(action, index, button, rows, gamepad)));
        }
    }

    private static string Short(string control) => control
        .Replace("Left Stick Press", "L3").Replace("Right Stick Press", "R3")
        .Replace("D-Pad/Left", "Croix gauche").Replace("D-Pad/Right", "Croix droite")
        .Replace("D-Pad/Up", "Croix haut").Replace("D-Pad/Down", "Croix bas")
        .Replace("Scroll Up", "Molette +").Replace("Scroll Down", "Molette -")
        .Replace("LMB", "Clic gauche").Replace("RMB", "Clic droit");

    private static string Pair(string label, string value) =>
        $"<size=75%>{label.ToUpperInvariant()}</size>\n{value}";

    private void ToggleFullScreen()
    {
        var desktop = Screen.currentResolution;
        if (Screen.fullScreen) Screen.SetResolution(desktop.width * 2 / 3, desktop.height * 2 / 3, FullScreenMode.Windowed);
        else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        StartCoroutine(RefreshNextFrame());
    }

    private void NextResolution()
    {
        var sizes = new List<Vector2Int>();
        foreach (var resolution in Screen.resolutions)
        {
            var size = new Vector2Int(resolution.width, resolution.height);
            if (size.y >= 600 && !sizes.Contains(size)) sizes.Add(size);
        }
        if (sizes.Count == 0) return;
        int current = sizes.IndexOf(new Vector2Int(Screen.width, Screen.height));
        var next = sizes[(current + 1) % sizes.Count];
        Screen.SetResolution(next.x, next.y, Screen.fullScreenMode);
        StartCoroutine(RefreshNextFrame());
    }

    // A new resolution only applies at the end of the frame.
    private System.Collections.IEnumerator RefreshNextFrame()
    {
        yield return null;
        yield return null;
        Refresh();
    }

    // The keyboard/mouse or the gamepad binding of an action.
    private static int BindingIndex(InputAction action, string part, bool gamepad)
    {
        if (action == null) return -1;
        for (int i = 0; i < action.bindings.Count; i++)
        {
            var binding = action.bindings[i];
            if (part.Length > 0 && !string.Equals(binding.name, part, StringComparison.OrdinalIgnoreCase)) continue;
            bool match = gamepad
                ? binding.path.StartsWith("<Gamepad>")
                : binding.path.StartsWith("<Keyboard>") || binding.path.StartsWith("<Mouse>");
            if (match) return i;
        }
        return -1;
    }

    private System.Collections.IEnumerator Rebind(InputAction action, int index, Button button,
        List<(InputAction action, int index)> rows, bool gamepad)
    {
        if (_waiting || _rebind != null) yield break;
        _waiting = true;
        var events = UnityEngine.EventSystems.EventSystem.current;
        events.sendNavigationEvents = false;
        button.GetComponentInChildren<TMP_Text>().text = "...";

        // The press that chose this button must not become the new binding.
        while ((Gamepad.current?.buttonSouth.isPressed ?? false) || (Keyboard.current?.enterKey.isPressed ?? false)
               || (Mouse.current?.leftButton.isPressed ?? false))
            yield return null;

        bool enabled = action.enabled;
        action.Disable();
        string previous = action.bindings[index].effectivePath;

        void Done(bool changed)
        {
            _rebind.Dispose();
            _rebind = null;
            _waiting = false;
            _rebindFrame = Time.frameCount;
            if (enabled) action.Enable();
            if (changed) Swap(action, index, previous, rows);
            events.sendNavigationEvents = true;
            GameSettings.SaveBindings();
            Refresh();
        }

        _rebind = action.PerformInteractiveRebinding(index)
            .WithControlsHavingToMatchPath(gamepad ? "<Gamepad>" : "<Keyboard>")
            .WithControlsExcluding("<Gamepad>/start")
            .WithControlsExcluding("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(_ => Done(true))
            .OnCancel(_ => Done(false));
        if (!gamepad) _rebind.WithControlsHavingToMatchPath("<Mouse>")
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Mouse>/delta");
        _rebind.Start();
    }

    // A control already used by another action is exchanged, so nothing ends up doubled.
    private static void Swap(InputAction changed, int changedIndex, string previous,
        List<(InputAction action, int index)> rows)
    {
        var chosen = InputControlPath.ToHumanReadableString(changed.bindings[changedIndex].effectivePath);
        foreach (var (action, index) in rows)
        {
            if (action == changed && index == changedIndex) continue;
            if (InputControlPath.ToHumanReadableString(action.bindings[index].effectivePath) == chosen)
                action.ApplyBindingOverride(index, previous);
        }
    }
}
