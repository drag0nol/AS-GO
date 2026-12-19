using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Player preferences (display, look sensitivity, volume, key bindings), saved on this computer.
public static class GameSettings
{
    private const string MouseKey = "settings.mouse";
    private const string GamepadKey = "settings.gamepad";
    private const string VolumeKey = "settings.volume";
    private const string BindingsKey = "settings.bindings";
    private const string ActionsName = "InputSystem_Actions";

    // Multipliers on top of the speeds set on the player.
    public static float MouseSensitivity { get; private set; } = 1f;
    public static float GamepadSensitivity { get; private set; } = 1f;
    public static float Volume { get; private set; } = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Load()
    {
        MouseSensitivity = PlayerPrefs.GetFloat(MouseKey, 1f);
        GamepadSensitivity = PlayerPrefs.GetFloat(GamepadKey, 1f);
        SetVolume(PlayerPrefs.GetFloat(VolumeKey, 1f));
        string bindings = PlayerPrefs.GetString(BindingsKey, string.Empty);
        if (bindings.Length > 0 && Actions) Actions.LoadBindingOverridesFromJson(bindings);

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        FitInterfaces();
    }

    public static InputActionAsset Actions
    {
        get
        {
            if (InputSystem.actions && InputSystem.actions.name == ActionsName) return InputSystem.actions;
            return Array.Find(Resources.FindObjectsOfTypeAll<InputActionAsset>(), asset => asset.name == ActionsName);
        }
    }

    public static void SetMouseSensitivity(float value)
    {
        MouseSensitivity = value;
        PlayerPrefs.SetFloat(MouseKey, value);
    }

    public static void SetGamepadSensitivity(float value)
    {
        GamepadSensitivity = value;
        PlayerPrefs.SetFloat(GamepadKey, value);
    }

    public static void SetVolume(float value)
    {
        Volume = Mathf.Clamp01(value);
        AudioListener.volume = Volume;
        PlayerPrefs.SetFloat(VolumeKey, Volume);
    }

    public static void SaveBindings()
    {
        if (Actions) PlayerPrefs.SetString(BindingsKey, Actions.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        SetMouseSensitivity(1f);
        SetGamepadSensitivity(1f);
        SetVolume(1f);
        if (Actions) Actions.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(BindingsKey);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FitInterfaces();

    // Every interface grows with the screen instead of being cropped on narrow or wide ones.
    private static void FitInterfaces()
    {
        foreach (var scaler in UnityEngine.Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }
}
