using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Всплывающее сообщение в углу экрана (например, «уровень заблокирован»).
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class Toast : MonoBehaviour
{
    public CanvasGroup group;
    public Text label;
    public RectTransform plate;
    [SerializeField] private float holdTime = 2.4f;
    [SerializeField] private float fadeTime = 0.18f;

    private Coroutine _routine;
    private Vector2 _plateHome;

    private void Awake()
    {
        if (group == null)
            group = GetComponent<CanvasGroup>();

        if (plate != null)
            _plateHome = plate.anchoredPosition;

        HideImmediate();
    }

    public void Show(string message)
    {
        if (label == null) return;

        label.text = message;

        if (_routine != null)
            StopCoroutine(_routine);

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        _routine = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        group.blocksRaycasts = false;
        group.interactable = false;

        float time = 0f;
        while (time < fadeTime)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / fadeTime);
            group.alpha = k;
            if (plate != null)
                plate.anchoredPosition = Vector2.Lerp(_plateHome + Vector2.up * 20f, _plateHome, k);
            yield return null;
        }

        group.alpha = 1f;
        if (plate != null) plate.anchoredPosition = _plateHome;

        yield return new WaitForSecondsRealtime(holdTime);

        time = 0f;
        while (time < fadeTime)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / fadeTime);
            group.alpha = 1f - k;
            if (plate != null)
                plate.anchoredPosition = _plateHome + Vector2.up * (k * 14f);
            yield return null;
        }

        HideImmediate();
        _routine = null;
    }

    private void HideImmediate()
    {
        if (group == null) group = GetComponent<CanvasGroup>();

        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        if (plate != null)
            plate.anchoredPosition = _plateHome;
    }
}
