using UnityEngine;

/// <summary>
/// Лёгкое «дыхание» фона меню: медленный зум и смещение,
/// чтобы статичная картинка не выглядела мёртвой.
/// </summary>
public class MenuBackground : MonoBehaviour
{
    public RectTransform target;
    [SerializeField] private float zoomAmount = 0.018f;
    [SerializeField] private float speed = 0.035f;
    [SerializeField] private float drift = 7f;

    private Vector3 _baseScale;
    private Vector2 _basePosition;
    private float _phase;

    private void Awake()
    {
        if (target == null)
            target = transform as RectTransform;

        if (target == null) return;

        _baseScale = target.localScale;
        _basePosition = target.anchoredPosition;
        _phase = Random.value * Mathf.PI * 2f;
    }

    private void Update()
    {
        if (target == null) return;

        float t = Time.unscaledTime * speed * Mathf.PI * 2f + _phase;
        float zoom = 1f + zoomAmount * (0.5f + 0.5f * Mathf.Sin(t));

        target.localScale = _baseScale * zoom;
        target.anchoredPosition = _basePosition + new Vector2(
            Mathf.Sin(t * 0.5f) * drift,
            Mathf.Cos(t * 0.37f) * drift * 0.6f);
    }
}
