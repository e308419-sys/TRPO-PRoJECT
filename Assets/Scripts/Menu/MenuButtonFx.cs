using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Небольшая анимация кнопки: увеличение при наведении, нажатие и звук.
/// Работает и с мышью, и с геймпадом/клавиатурой (через EventSystem).
/// </summary>
public class MenuButtonFx : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    ISelectHandler,
    IDeselectHandler
{
    [SerializeField] private float hoverScale = 1.045f;
    [SerializeField] private float pressScale = 0.955f;
    [SerializeField] private float speed = 16f;

    [Header("Звуки")]
    public bool playHoverSound = true;
    public bool playClickSound = true;

    private Button _button;
    private RectTransform _rect;
    private Vector3 _baseScale = Vector3.one;
    private Vector3 _targetScale = Vector3.one;
    private bool _hovered;

    private void Awake()
    {
        _rect = transform as RectTransform;
        _baseScale = transform.localScale;
        _targetScale = _baseScale;

        _button = GetComponent<Button>();
        if (_button != null)
        {
            _button.onClick.AddListener(OnClicked);
        }
    }

    private void OnDisable()
    {
        _hovered = false;
        _targetScale = _baseScale;
        transform.localScale = _baseScale;
    }

    private void Update()
    {
        if (_rect == null) return;

        float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, t);
    }

    private void OnClicked()
    {
        if (playClickSound && MenuAudio.Instance != null)
            MenuAudio.Instance.PlayClick();
    }

    private bool CanReact()
    {
        return _button == null || _button.IsInteractable();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!CanReact()) return;

        _hovered = true;
        _targetScale = _baseScale * hoverScale;

        if (playHoverSound && MenuAudio.Instance != null)
            MenuAudio.Instance.PlayHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _hovered = false;
        _targetScale = _baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanReact()) return;

        _targetScale = _baseScale * pressScale;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _targetScale = _hovered && CanReact() ? _baseScale * hoverScale : _baseScale;
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!CanReact()) return;

        _hovered = true;
        _targetScale = _baseScale * hoverScale;

        if (playHoverSound && MenuAudio.Instance != null)
            MenuAudio.Instance.PlayHover();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        _hovered = false;
        _targetScale = _baseScale;
    }
}
