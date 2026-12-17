using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Экран поражения с кнопками «Заново» и «В меню».
/// </summary>
public class GameOverPanel : MonoBehaviour
{
    public CanvasGroup group;
    public Button retryButton;
    public Button menuButton;

    private Coroutine _fadeRoutine;

    private void Awake()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        if (retryButton != null) retryButton.onClick.AddListener(OnRetry);
        if (menuButton != null) menuButton.onClick.AddListener(OnMenu);
        if (group != null)
        {
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }
    }

    public void Show()
    {
        gameObject.SetActive(true);
        Time.timeScale = 0f;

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

        if (EventSystem.current != null && retryButton != null)
            EventSystem.current.SetSelectedGameObject(retryButton.gameObject);

        _fadeRoutine = null;
    }

    private void OnRetry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
