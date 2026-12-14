using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Страница настроек: громкость музыки и эффектов, полноэкранный режим,
/// V-Sync и сброс сохранённого прогресса.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [Header("Громкость")]
    public Slider musicSlider;
    public Slider sfxSlider;
    public Text musicValueLabel;
    public Text sfxValueLabel;

    [Header("Экран")]
    public Toggle fullscreenToggle;
    public Toggle vsyncToggle;

    [Header("Кнопки")]
    public Button resetProgressButton;
    public Button backButton;

    [Header("Прочее")]
    public ConfirmDialog confirm;
    public Toast toast;
    public MenuManager menu;

    private bool _syncing;

    private void Awake()
    {
        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(OnMusicChanged);

        if (sfxSlider != null)
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);

        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);

        if (vsyncToggle != null)
            vsyncToggle.onValueChanged.AddListener(OnVSyncChanged);

        if (resetProgressButton != null)
            resetProgressButton.onClick.AddListener(OnResetClicked);

        if (backButton != null && menu != null)
            backButton.onClick.AddListener(menu.ShowMain);
    }

    private void OnEnable()
    {
        GameSettings.Load();
        SyncControls();
    }

    private void SyncControls()
    {
        _syncing = true;

        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(Mathf.Clamp01(GameSettings.MusicVolume));

        if (sfxSlider != null)
            sfxSlider.SetValueWithoutNotify(Mathf.Clamp01(GameSettings.SfxVolume));

        if (fullscreenToggle != null)
            fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);

        if (vsyncToggle != null)
            vsyncToggle.SetIsOnWithoutNotify(GameSettings.VSync);

        UpdateValueLabels();

        _syncing = false;
    }

    private void UpdateValueLabels()
    {
        if (musicValueLabel != null)
            musicValueLabel.text = Mathf.RoundToInt(GameSettings.MusicVolume * 100f) + "%";

        if (sfxValueLabel != null)
            sfxValueLabel.text = Mathf.RoundToInt(GameSettings.SfxVolume * 100f) + "%";
    }

    private void OnMusicChanged(float value)
    {
        if (_syncing) return;

        GameSettings.SetMusicVolume(value);
        UpdateValueLabels();

        if (MenuAudio.Instance != null && value > 0f)
            MenuAudio.Instance.PlayHover();
    }

    private void OnSfxChanged(float value)
    {
        if (_syncing) return;

        GameSettings.SetSfxVolume(value);
        UpdateValueLabels();

        if (MenuAudio.Instance != null)
            MenuAudio.Instance.PlayHover();
    }

    private void OnFullscreenChanged(bool value)
    {
        if (_syncing) return;

        GameSettings.SetFullscreen(value);

        if (MenuAudio.Instance != null)
            MenuAudio.Instance.PlayClick();
    }

    private void OnVSyncChanged(bool value)
    {
        if (_syncing) return;

        GameSettings.SetVSync(value);

        if (MenuAudio.Instance != null)
            MenuAudio.Instance.PlayClick();
    }

    private void OnResetClicked()
    {
        if (confirm == null) return;

        confirm.Show(
            "СБРОС ПРОГРЕССА",
            "Открытые уровни и сохранение «Продолжить» будут удалены. Настройки останутся на месте.",
            "СБРОСИТЬ",
            "ОТМЕНА",
            () =>
            {
                ProgressStore.ResetProgress();

                if (toast != null)
                    toast.Show("Прогресс сброшен. Открыт первый уровень.");
            });
    }
}
