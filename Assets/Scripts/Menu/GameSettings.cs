using System;
using UnityEngine;

/// <summary>
/// Настройки игры, которые меняются в меню: громкость музыки и звуков,
/// полноэкранный режим и вертикальная синхронизация.
/// Значения хранятся в PlayerPrefs и применяются ко всему проекту.
/// </summary>
public static class GameSettings
{
    private const string KeyPrefix = "game.settings.";
    private const string MusicKey = KeyPrefix + "music";
    private const string SfxKey = KeyPrefix + "sfx";
    private const string FullscreenKey = KeyPrefix + "fullscreen";
    private const string VSyncKey = KeyPrefix + "vsync";

    public const float DefaultMusicVolume = 0.65f;
    public const float DefaultSfxVolume = 0.8f;

    /// <summary>Вызывается после любого изменения настроек.</summary>
    public static event Action Changed;

    public static float MusicVolume { get; private set; } = DefaultMusicVolume;
    public static float SfxVolume { get; private set; } = DefaultSfxVolume;
    public static bool Fullscreen { get; private set; } = true;
    public static bool VSync { get; private set; } = true;

    private static bool _loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        Load();
    }

    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;

        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, DefaultMusicVolume));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, DefaultSfxVolume));
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        VSync = PlayerPrefs.GetInt(VSyncKey, 1) == 1;

        ApplyDisplay();
    }

    public static void SetMusicVolume(float value)
    {
        Load();
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicKey, MusicVolume);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static void SetSfxVolume(float value)
    {
        Load();
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxKey, SfxVolume);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static void SetFullscreen(bool value)
    {
        Load();
        Fullscreen = value;
        PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
        PlayerPrefs.Save();
        ApplyDisplay();
        Changed?.Invoke();
    }

    public static void SetVSync(bool value)
    {
        Load();
        VSync = value;
        PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0);
        PlayerPrefs.Save();
        ApplyDisplay();
        Changed?.Invoke();
    }

    public static void ResetToDefaults()
    {
        Load();
        MusicVolume = DefaultMusicVolume;
        SfxVolume = DefaultSfxVolume;
        PlayerPrefs.SetFloat(MusicKey, MusicVolume);
        PlayerPrefs.SetFloat(SfxKey, SfxVolume);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static void ApplyDisplay()
    {
        if (Screen.fullScreen != Fullscreen)
            Screen.fullScreen = Fullscreen;

        int targetVSync = VSync ? 1 : 0;
        if (QualitySettings.vSyncCount != targetVSync)
            QualitySettings.vSyncCount = targetVSync;
    }
}
