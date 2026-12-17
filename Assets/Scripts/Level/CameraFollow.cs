using UnityEngine;

/// <summary>
/// Плавное слежение камеры за героем с ограничением по границам локации
/// и небольшой тряской при попаданиях.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public PlayerController target;

    [Header("Границы")]
    public float minX = -74.5f;
    public float maxX = -13.5f;
    public float minY = 4.0f;
    public float maxY = 5.0f;

    [Header("Слежение")]
    public float yOffset = 2.8f;
    public float lookAhead = 1.0f;
    public float smoothTime = 0.16f;
    public float z = -10f;

    private Vector3 _velocity;
    private Vector3 _basePosition;
    private float _shakeTime;
    private float _shakeDuration;
    private float _shakeStrength;
    private bool _started;

    private void Start()
    {
        if (target == null) return;
        _basePosition = ComputeDesired();
        transform.position = _basePosition;
        _started = true;
    }

    private Vector3 ComputeDesired()
    {
        if (target == null) return _basePosition;

        float look = target.IsEnding ? 0f : (target.FacingRight ? lookAhead : -lookAhead);
        float x = Mathf.Clamp(target.transform.position.x + look, minX, maxX);
        float y = Mathf.Clamp(target.transform.position.y + yOffset, minY, maxY);
        return new Vector3(x, y, z);
    }

    private void LateUpdate()
    {
        if (target == null) return;

        if (!_started)
        {
            _basePosition = ComputeDesired();
            _started = true;
        }

        _basePosition = Vector3.SmoothDamp(_basePosition, ComputeDesired(), ref _velocity, smoothTime);
        _basePosition.z = z;

        Vector3 shakeOffset = Vector3.zero;
        if (_shakeTime > 0f)
        {
            _shakeTime -= Time.deltaTime;
            float k = _shakeDuration <= 0f ? 0f : Mathf.Clamp01(_shakeTime / _shakeDuration);
            Vector2 r = Random.insideUnitCircle * (_shakeStrength * k);
            shakeOffset = new Vector3(r.x, r.y, 0f);
        }

        transform.position = _basePosition + shakeOffset;
    }

    public void Shake(float strength, float duration = 0.16f)
    {
        _shakeStrength = strength;
        _shakeDuration = Mathf.Max(0.01f, duration);
        _shakeTime = _shakeDuration;
    }
}
