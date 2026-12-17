using UnityEngine;

/// <summary>
/// Держит спрайт закатного фона на экране камеры (небо/дальний план).
/// </summary>
public class BackgroundFollow : MonoBehaviour
{
    public Camera targetCamera;
    public Vector2 offset = new Vector2(0f, 0.15f);

    private void LateUpdate()
    {
        if (targetCamera == null) return;

        Vector3 p = targetCamera.transform.position;
        transform.position = new Vector3(p.x + offset.x, p.y + offset.y, 0f);
    }
}
