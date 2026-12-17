using UnityEngine;

/// <summary>
/// Процедурные звуковые эффекты уровня (без внешних ассетов).
/// Громкость учитывает настройку «Звуки» из меню.
/// </summary>
[DisallowMultipleComponent]
public class LevelAudio : MonoBehaviour
{
    public static LevelAudio Instance { get; private set; }

    private AudioSource _source;
    private AudioClip _jump;
    private AudioClip _punch;
    private AudioClip _hit;
    private AudioClip _throw;
    private AudioClip _hurt;
    private AudioClip _death;
    private AudioClip _chest;
    private AudioClip _complete;
    private AudioClip _denied;

    private void Awake()
    {
        Instance = this;

        _source = GetComponent<AudioSource>();
        if (_source == null) _source = gameObject.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = false;
        _source.spatialBlend = 0f;

        GameSettings.Load();

        _jump = CreateTone("Jump", 0.14f, 340f, 760f, 0.5f, 0f);
        _punch = CreateTone("Punch", 0.11f, 190f, 70f, 0.75f, 0.45f);
        _hit = CreateTone("Hit", 0.12f, 140f, 55f, 0.8f, 0.5f);
        _throw = CreateTone("Throw", 0.13f, 720f, 280f, 0.45f, 0.35f);
        _hurt = CreateTone("Hurt", 0.24f, 430f, 130f, 0.7f, 0.15f);
        _death = CreateTone("Death", 0.6f, 320f, 60f, 0.75f, 0.05f);
        _chest = CreateSequence("Chest", new[] { 659.25f, 880f, 1318.5f }, 0.085f, 0.55f);
        _complete = CreateSequence("LevelComplete", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.13f, 0.6f);
        _denied = CreateTone("Denied", 0.2f, 210f, 120f, 0.55f, 0.1f);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null || _source == null) return;
        _source.PlayOneShot(clip, Mathf.Clamp01(GameSettings.SfxVolume * volume));
    }

    public void PlayJump() { Play(_jump); }
    public void PlayPunch() { Play(_punch); }
    public void PlayHit() { Play(_hit); }
    public void PlayThrow() { Play(_throw); }
    public void PlayHurt() { Play(_hurt); }
    public void PlayDeath() { Play(_death); }
    public void PlayChest() { Play(_chest); }
    public void PlayComplete() { Play(_complete); }
    public void PlayDenied() { Play(_denied); }

    private static AudioClip CreateTone(string name, float duration, float startHz, float endHz,
        float volume, float noise)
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
            float hiss = noise > 0f ? (Random.value * 2f - 1f) * noise : 0f;
            data[i] = (sine + hiss) * envelope * volume;
        }

        var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateSequence(string name, float[] freqs, float noteDuration, float volume)
    {
        const int sampleRate = 44100;
        int perNote = Mathf.Max(1, Mathf.RoundToInt(sampleRate * noteDuration));
        int total = perNote * freqs.Length;
        var data = new float[total];

        for (int n = 0; n < freqs.Length; n++)
        {
            for (int i = 0; i < perNote; i++)
            {
                float t = (float)i / perNote;
                float envelope = Mathf.Min(1f, t * 14f) * Mathf.Pow(1f - t, 1.6f);
                float phase = 2f * Mathf.PI * freqs[n] * (i / (float)sampleRate);
                float wave = Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2f);
                data[n * perNote + i] = wave * envelope * volume * 0.7f;
            }
        }

        var clip = AudioClip.Create(name, total, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
