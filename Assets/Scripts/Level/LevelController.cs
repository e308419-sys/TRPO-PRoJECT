using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Управляет ходом уровня: финальный рывок героя за край экрана, затемнение,
/// сохранение прогресса, экран «Уровень пройден» и экран поражения.
/// </summary>
public class LevelController : MonoBehaviour
{
    public enum LevelState
    {
        Playing,
        Completing,
        Completed,
        GameOver
    }

    public LevelState State { get; private set; } = LevelState.Playing;

    public bool IsPlaying
    {
        get { return State == LevelState.Playing; }
    }

    [Header("Ссылки")]
    public PlayerController player;
    public LevelHUD hud;
    public LevelCompletePanel completePanel;
    public GameOverPanel gameOverPanel;
    public CanvasGroup fadeGroup;
    public LevelAudio audioPlayer;

    [Header("Параметры")]
    public int levelNumber = 1;
    public float exitX = -2.9f;
    public float fadeDuration = 0.35f;
    public float deathDelay = 0.9f;

    [Header("Музыка (если уровень запущен напрямую)")]
    public AudioSource localMusic;
    public AudioClip musicClip;

    private void Awake()
    {
        State = LevelState.Playing;
        Time.timeScale = 1f;

        // Герой не толкается с врагами физически (урон — по близости),
        // враги не задевают триггеры сундуков и финиша.
        Physics2D.IgnoreLayerCollision(6, 7, true);
        Physics2D.IgnoreLayerCollision(7, 9, true);

        if (fadeGroup != null)
        {
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
            fadeGroup.interactable = false;
        }
    }

    private void Start()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (localMusic != null)
        {
            if (MenuAudio.Instance == null && musicClip != null)
            {
                GameSettings.Load();
                localMusic.clip = musicClip;
                localMusic.loop = true;
                localMusic.volume = GameSettings.MusicVolume;
                localMusic.Play();
            }
            else
            {
                localMusic.enabled = false;
            }
        }
    }

    private void OnDestroy()
    {
        // Возвращаем стандартную матрицу столкновений при перезагрузке сцены.
        Physics2D.IgnoreLayerCollision(6, 7, false);
        Physics2D.IgnoreLayerCollision(7, 9, false);
    }

    public void BeginLevelComplete()
    {
        if (State != LevelState.Playing || player == null || player.IsDead) return;

        State = LevelState.Completing;
        player.BeginEndRun();
        StartCoroutine(CompleteRoutine());
    }

    private IEnumerator CompleteRoutine()
    {
        float waited = 0f;
        while (player != null && player.transform.position.x < exitX && waited < 2.5f)
        {
            waited += Time.deltaTime;
            yield return null;
        }

        yield return FadeTo(1f, fadeDuration);

        ProgressStore.CompleteLevel(levelNumber);
        ProgressStore.SaveCurrentLevel(Mathf.Min(levelNumber + 1, ProgressStore.LevelCount));
        State = LevelState.Completed;

        if (completePanel != null)
            completePanel.Show(player != null ? player.Acorns : 0);

        if (audioPlayer != null) audioPlayer.PlayComplete();
    }

    public void OnPlayerDied()
    {
        if (State != LevelState.Playing) return;

        State = LevelState.GameOver;
        StartCoroutine(GameOverRoutine());
    }

    private IEnumerator GameOverRoutine()
    {
        yield return new WaitForSeconds(deathDelay);

        if (gameOverPanel != null)
            gameOverPanel.Show();
    }

    private IEnumerator FadeTo(float target, float duration)
    {
        if (fadeGroup == null) yield break;

        float start = fadeGroup.alpha;
        float time = 0f;
        duration = Mathf.Max(0.01f, duration);

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / duration);
            fadeGroup.alpha = Mathf.Lerp(start, target, k);
            yield return null;
        }

        fadeGroup.alpha = target;
    }
}
