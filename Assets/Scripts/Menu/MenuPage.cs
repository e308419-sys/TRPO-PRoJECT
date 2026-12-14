using UnityEngine;

/// <summary>
/// Одна страница-канвас меню (главное меню, уровни, настройки).
/// Хранит параметры появления, чтобы MenuManager плавно переключал канвасы.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class MenuPage : MonoBehaviour
{
    [Tooltip("Группа, которой управляет MenuManager при переключении канваса.")]
    public CanvasGroup group;

    [Tooltip("Контент, который слегка подъезжает при появлении страницы.")]
    public RectTransform content;

    [Tooltip("Длительность плавного появления/исчезновения, сек.")]
    public float fadeDuration = 0.18f;

    [Tooltip("Насколько контент смещён при появлении.")]
    public float slideDistance = 36f;

    [Tooltip("Направление, откуда выезжает контент.")]
    public Vector2 slideDirection = Vector2.down;

    [SerializeField] private Vector2 contentHome;

    private void Awake()
    {
        if (group == null)
            group = GetComponent<CanvasGroup>();

        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;

        if (content != null)
            contentHome = content.anchoredPosition;
    }

    public Vector2 ContentHome
    {
        get { return contentHome; }
    }

    public Vector2 SlideOffset
    {
        get { return slideDirection.normalized * slideDistance; }
    }

    public void SetVisibleImmediate()
    {
        gameObject.SetActive(true);

        if (group == null) group = GetComponent<CanvasGroup>();
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;

        if (content != null)
            content.anchoredPosition = ContentHome;
    }

    public void SetInteractable(bool value)
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        group.interactable = value;
    }
}
