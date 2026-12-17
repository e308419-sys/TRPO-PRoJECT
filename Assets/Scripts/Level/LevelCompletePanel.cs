using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Экран «Уровень пройден!» с кнопками «Далее» и «В меню».
/// «Далее» запускает Level2, если он добавлен в Build Settings,
/// иначе показывает сообщение, что уровень ещё в разработке.
/// </summary>
public class LevelCompletePanel : MonoBehaviour
{
    public CanvasGroup group;
    public Text statsLabel;
    public Text hintLabel;
    public Button nextButton;
    public Button menuButton;

    private Coroutine _fadeRoutine;

    private void Awake()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        if (nextButton != null) nextButton.onClick.AddListener(OnNext);
        if (menuButton != null) menuButton.onClick.AddListener(OnMenu);
        if (group != null)
        {
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }
    }

    public void Show(int acorns)
    {
        gameObject.SetActive(true);
        Time.timeScale = 0f;

        if (statsLabel != null) statsLabel.text = "Собрано желудей: " + acorns;
        if (hintLabel != null) hintLabel.text = "";

        if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
        _fadeRoutine = StartCoroutine(FadeIn());
    }

    private IEnumerator FadeIn()
    {
        const float duration = 0.25f;
        group.blocksRaycasts = true;
        group.interactable = false;

        float time = 0f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(time / duration);
            yield return null;
        }

        group.alpha = 1f;
        group.interactable = true;

        if (EventSystem.current != null && nextButton != null)
            EventSystem.current.SetSelectedGameObject(nextButton.gameObject);

        _fadeRoutine = null;
    }

    private void OnNext()
    {
        if (SceneExists("Level2"))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Level2");
            return;
        }

        if (hintLabel != null)
            hintLabel.text = "Второй уровень уже в разработке — скоро!";

        if (LevelAudio.Instance != null) LevelAudio.Instance.PlayDenied();
    }

    private void OnMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private static bool SceneExists(string sceneName)
    {
        int count = SceneManager.sceneCountInBuildSettings;
        for (int i = 0; i < count; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (string.Equals(Path.GetFileNameWithoutExtension(path), sceneName,
                    System.StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
