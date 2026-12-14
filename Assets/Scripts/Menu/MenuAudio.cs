using System.Collections;
using UnityEngine;

/// <summary>
/// Музыка меню и короткие звуки интерфейса. Живёт между сценами,
/// чтобы мелодия не обрывалась при переходе на уровень.
/// </summary>
[DisallowMultipleComponent]
public class MenuAudio : MonoBehaviour
{
    public static MenuAudio Instance { get; private set; }

    [Header("Источники")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Музыка меню")]
    public AudioClip menuMusic;
    [SerializeField, Range(0f, 1f)] private float musicFadeIn = 1.2f;

    [Header("Громкость эффектов")]
    [SerializeField, Range(0f, 1f)] private float hoverVolume = 0.16f;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float deniedVolume = 0.4f;

    private AudioClip _hoverClip;
    private AudioClip _clickClip;
    private AudioClip _deniedClip;
    private Coroutine _musicFade;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureSources();
        BuildSfxClips();
    }

    private void OnEnable()
    {
        GameSettings.Changed += ApplyVolumes;
    }

    private void OnDisable()
    {
        GameSettings.Changed -= ApplyVolumes;
    }

    private void Start()
    {
        GameSettings.Load();
        PlayMusic(menuMusic);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying)
        {
            ApplyVolumes();
            return;
        }

        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.volume = 0f;
        musicSource.Play();

        if (_musicFade != null) StopCoroutine(_musicFade);
        _musicFade = StartCoroutine(FadeMusicIn());
    }

    public void PlayHover()
    {
        PlaySfx(_hoverClip, hoverVolume);
    }

    public void PlayClick()
    {
        PlaySfx(_clickClip, clickVolume);
    }

    public void PlayDenied()
    {
        PlaySfx(_deniedClip, deniedVolume);
    }

    private void PlaySfx(AudioClip clip, float volumeScale)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(GameSettings.SfxVolume * volumeScale));
    }

    private IEnumerator FadeMusicIn()
    {
        float target = GameSettings.MusicVolume;
        float duration = Mathf.Max(0.01f, musicFadeIn);
        float time = 0f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(0f, target, Mathf.Clamp01(time / duration));
            yield return null;
        }

        musicSource.volume = target;
        _musicFade = null;
    }

    private void ApplyVolumes()
    {
        if (musicSource != null && _musicFade == null)
            musicSource.volume = GameSettings.MusicVolume;

        if (sfxSource != null)
            sfxSource.volume = 1f;
    }

    private void EnsureSources()
    {
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
        }
    }

    private void BuildSfxClips()
    {
        _hoverClip = CreateTone("UI_Hover", 0.045f, 1180f, 1580f, 0.30f, 0f);
        _clickClip = CreateTone("UI_Click", 0.09f, 760f, 340f, 0.85f, 0.12f);
        _deniedClip = CreateTone("UI_Denied", 0.16f, 220f, 150f, 0.8f, 0.18f);
    }

    private static AudioClip CreateTone(string name, float duration, float startHz, float endHz, float volume, float noise)
    {
        const int sampleRate = 44100;
        int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        var data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float frequency = Mathf.Lerp(startHz, endHz, t);
            float envelope = Mathf.Pow(1f - t, 2.2f);
            float sine = Mathf.Sin(2f * Mathf.PI * frequency * (i / (float)sampleRate));
            float hiss = noise > 0f ? (UnityEngine.Random.value * 2f - 1f) * noise : 0f;
            data[i] = (sine + hiss) * envelope * volume;
        }

        var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
