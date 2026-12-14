using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Карточка уровня на экране выбора. Сама читает прогресс и показывает
/// замок для закрытых уровней и галочку для пройденных.
/// </summary>
public class LevelCard : MonoBehaviour
{
    [Header("Данные")]
    public int level = 1;
    public MenuManager menu;

    [Header("Ссылки")]
    public Button button;
    public Image cardImage;
    public Text numberLabel;
    public GameObject lockBadge;
    public GameObject completedBadge;

    private Vector2 _home;
    private Coroutine _shake;

    private void Awake()
    {
        if (button != null)
            button.onClick.AddListener(OnClicked);

        _home = ((RectTransform)transform).anchoredPosition;
    }

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        bool unlocked = ProgressStore.IsUnlocked(level);
        bool completed = ProgressStore.IsCompleted(level);

        if (numberLabel != null)
        {
            numberLabel.text = level.ToString();
            numberLabel.color = unlocked
                ? new Color(0.14f, 0.23f, 0.09f, 1f)
                : new Color(0.30f, 0.34f, 0.27f, 1f);
        }

        if (cardImage != null)
            cardImage.color = unlocked ? Color.white : new Color(0.66f, 0.72f, 0.64f, 1f);

        if (lockBadge != null)
            lockBadge.SetActive(!unlocked);

        if (completedBadge != null)
            completedBadge.SetActive(completed && unlocked);
    }

    private void OnClicked()
    {
        if (menu == null) return;

        if (!ProgressStore.IsUnlocked(level))
        {
            if (MenuAudio.Instance != null)
                MenuAudio.Instance.PlayDenied();

            menu.ShowToast("Уровень " + level + " заблокирован. Пройдите предыдущий уровень.");
            Shake();
            return;
        }

        menu.StartLevel(level);
    }

    private void Shake()
    {
        if (_shake != null)
            StopCoroutine(_shake);

        _shake = StartCoroutine(ShakeRoutine());
    }

    private IEnumerator ShakeRoutine()
    {
        var rect = (RectTransform)transform;
        float time = 0f;
        const float duration = 0.32f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float damping = 1f - Mathf.Clamp01(time / duration);
            float offset = Mathf.Sin(time * 70f) * 7f * damping;
            rect.anchoredPosition = _home + new Vector2(offset, 0f);
            yield return null;
        }

        rect.anchoredPosition = _home;
        _shake = null;
    }
}
