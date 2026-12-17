using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Главный контроллер меню: переключает канвасы-страницы, запускает уровни,
/// обновляет кнопку «Продолжить» и обрабатывает «назад» с клавиатуры/геймпада.
/// </summary>
public class MenuManager : MonoBehaviour
{
    [Header("Канвасы-страницы")]
    public MenuPage mainPage;
    public MenuPage levelsPage;
    public MenuPage settingsPage;

    [Header("Главное меню")]
    public Button continueButton;
    public Button newGameButton;
    public Button levelsButton;
    public Button settingsButton;
    public Button quitButton;

    [Header("Кнопки «назад»")]
    public Button levelsBackButton;
    public Button settingsBackButton;
    public Selectable settingsFirstControl;

    [Header("Экран уровней")]
    public LevelCard[] levelCards;
    public Text levelsProgressLabel;

    [Header("Прочее")]
    public Toast toast;
    public ConfirmDialog confirm;

    private MenuPage _currentPage;
    private Coroutine _transition;
    private bool _isTransitioning;

    private void Awake()
    {
        Time.timeScale = 1f;
        GameSettings.Load();

        if (continueButton != null) continueButton.onClick.AddListener(ContinueGame);
        if (newGameButton != null) newGameButton.onClick.AddListener(AskNewGame);
        if (levelsButton != null) levelsButton.onClick.AddListener(ShowLevels);
        if (settingsButton != null) settingsButton.onClick.AddListener(ShowSettings);
        if (quitButton != null) quitButton.onClick.AddListener(AskQuit);

        if (levelsBackButton != null) levelsBackButton.onClick.AddListener(ShowMain);
        if (settingsBackButton != null) settingsBackButton.onClick.AddListener(ShowMain);
    }

    private void OnEnable()
    {
        ProgressStore.Changed += OnProgressChanged;
    }

    private void OnDisable()
    {
        ProgressStore.Changed -= OnProgressChanged;
    }

    private void Start()
    {
        SetupInitialState();
        RefreshProgressUI();
    }

    private void SetupInitialState()
    {
        if (mainPage != null)
        {
            mainPage.SetVisibleImmediate();
            _currentPage = mainPage;
        }

        if (levelsPage != null) levelsPage.gameObject.SetActive(false);
        if (settingsPage != null) settingsPage.gameObject.SetActive(false);

        SelectFirst(MainFirstButton);
    }

    private void Update()
    {
        if (!WasBackPressed()) return;

        if (confirm != null && confirm.IsOpen)
        {
            confirm.Close();
            return;
        }

        if (_isTransitioning) return;

        if (_currentPage == settingsPage || _currentPage == levelsPage)
            ShowMain();
        else if (_currentPage == mainPage)
            AskQuit();
    }

    private static bool WasBackPressed()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            return true;

        var gamepad = Gamepad.current;
        return gamepad != null &&
               (gamepad.startButton.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame);
    }

    // ─── Навигация между канвасами ───────────────────────────────────────────

    public void ShowMain()
    {
        SwitchTo(mainPage, MainFirstButton);
    }

    public void ShowLevels()
    {
        RefreshLevelCards();
        SwitchTo(levelsPage, FirstUnlockedCardButton());
    }

    public void ShowSettings()
    {
        SwitchTo(settingsPage, settingsFirstControl != null ? settingsFirstControl : settingsBackButton);
    }

    private Button MainFirstButton
    {
        get
        {
            if (continueButton != null && continueButton.gameObject.activeInHierarchy)
                return continueButton;

            return newGameButton;
        }
    }

    private Button FirstUnlockedCardButton()
    {
        if (levelCards != null)
        {
            for (int i = 0; i < levelCards.Length; i++)
            {
                var card = levelCards[i];
                if (card != null && card.button != null && ProgressStore.IsUnlocked(card.level))
                    return card.button;
            }
        }

        return levelsBackButton;
    }

    private void SwitchTo(MenuPage target, Selectable firstSelected)
    {
        if (target == null || _isTransitioning) return;

        if (target == _currentPage)
        {
            SelectFirst(firstSelected);
            return;
        }

        if (_transition != null)
            StopCoroutine(_transition);

        _transition = StartCoroutine(TransitionRoutine(target, firstSelected));
    }

    private IEnumerator TransitionRoutine(MenuPage target, Selectable firstSelected)
    {
        _isTransitioning = true;

        MenuPage from = _currentPage;
        float duration = Mathf.Max(0.01f, target.fadeDuration);

        if (from != null)
        {
            from.SetInteractable(false);
            from.group.blocksRaycasts = false;

            float time = 0f;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(time / duration);
                from.group.alpha = 1f - k;

                if (from.content != null)
                    from.content.anchoredPosition = Vector2.Lerp(
                        from.ContentHome,
                        from.ContentHome - from.SlideOffset,
                        k);

                yield return null;
            }

            from.group.alpha = 0f;
            from.gameObject.SetActive(false);

            from.group.alpha = 1f;
            from.SetInteractable(true);
            from.group.blocksRaycasts = true;

            if (from.content != null)
                from.content.anchoredPosition = from.ContentHome;
        }

        target.gameObject.SetActive(true);
        target.group.alpha = 0f;
        target.group.blocksRaycasts = true;
        target.SetInteractable(false);

        if (target.content != null)
            target.content.anchoredPosition = target.ContentHome - target.SlideOffset;

        float appear = 0f;
        while (appear < duration)
        {
            appear += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(appear / duration);

            target.group.alpha = k;

            if (target.content != null)
                target.content.anchoredPosition = Vector2.Lerp(
                    target.ContentHome - target.SlideOffset,
                    target.ContentHome,
                    k);

            yield return null;
        }

        target.group.alpha = 1f;
        target.SetInteractable(true);

        if (target.content != null)
            target.content.anchoredPosition = target.ContentHome;

        _currentPage = target;
        _isTransitioning = false;
        _transition = null;

        SelectFirst(firstSelected);
    }

    private void SelectFirst(Selectable first)
    {
        if (EventSystem.current == null) return;

        EventSystem.current.SetSelectedGameObject(null);

        if (first != null && first.IsActive() && first.IsInteractable())
            EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    // ─── Действия ────────────────────────────────────────────────────────────

    private void AskNewGame()
    {
        if (confirm == null)
        {
            BeginNewGame();
            return;
        }

        string message = ProgressStore.HasProgress
            ? "Текущий прогресс будет сброшен. Начать новую игру с первого уровня?"
            : "Начать новую игру с первого уровня?";

        confirm.Show("НОВАЯ ИГРА", message, "НАЧАТЬ", "ОТМЕНА", BeginNewGame);
    }

    private void BeginNewGame()
    {
        ProgressStore.StartNewGame();
        StartLevel(1);
    }

    private void ContinueGame()
    {
        if (!ProgressStore.HasProgress) return;

        // Если следующий уровень ещё не добавлен в Build Settings,
        // «Продолжить» перезапускает последний доступный уровень.
        int level = Mathf.Clamp(ProgressStore.CurrentLevel, 1, ProgressStore.LevelCount);
        while (level > 1 && !IsSceneInBuild("Level" + level))
            level--;

        StartLevel(level);
    }

    public void StartLevel(int level)
    {
        level = Mathf.Clamp(level, 1, ProgressStore.LevelCount);

        if (!ProgressStore.IsUnlocked(level))
        {
            ShowToast("Уровень " + level + " заблокирован. Пройдите предыдущий уровень.");
            return;
        }

        string sceneName = "Level" + level;

        if (!IsSceneInBuild(sceneName))
        {
            ShowToast("Сцена «" + sceneName + "» ещё не добавлена. Уровень в разработке.");
            return;
        }

        ProgressStore.SaveCurrentLevel(level);
        SceneManager.LoadScene(sceneName);
    }

    private static bool IsSceneInBuild(string sceneName)
    {
        int count = SceneManager.sceneCountInBuildSettings;

        for (int i = 0; i < count; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            string name = Path.GetFileNameWithoutExtension(path);

            if (string.Equals(name, sceneName, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private void AskQuit()
    {
        if (confirm == null)
        {
            QuitGame();
            return;
        }

        confirm.Show("ВЫХОД ИЗ ИГРЫ", "Закрыть игру? Весь прогресс уже сохранён.", "ВЫЙТИ", "ОТМЕНА", QuitGame);
    }

    private void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void ShowToast(string message)
    {
        if (toast != null)
            toast.Show(message);
    }

    // ─── Обновление состояния прогресса ──────────────────────────────────────

    private void OnProgressChanged()
    {
        RefreshProgressUI();
    }

    private void RefreshProgressUI()
    {
        if (continueButton != null)
            continueButton.gameObject.SetActive(ProgressStore.HasProgress);

        RefreshLevelCards();

        if (levelsProgressLabel != null)
        {
            levelsProgressLabel.text = "ПРОЙДЕНО " + ProgressStore.CompletedCount +
                                      " ИЗ " + ProgressStore.LevelCount;
        }

        if (_currentPage == mainPage)
            SelectFirst(MainFirstButton);
    }

    private void RefreshLevelCards()
    {
        if (levelCards == null) return;

        for (int i = 0; i < levelCards.Length; i++)
        {
            if (levelCards[i] != null)
                levelCards[i].Refresh();
        }
    }
}
