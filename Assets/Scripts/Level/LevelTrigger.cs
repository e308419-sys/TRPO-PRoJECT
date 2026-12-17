using UnityEngine;

/// <summary>
/// Триггер финиша уровня: срабатывает, когда герой добегает до выхода из деревни.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LevelTrigger : MonoBehaviour
{
    public LevelController controller;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (controller == null) return;
        if (other.GetComponentInParent<PlayerController>() == null) return;
        controller.BeginLevelComplete();
    }
}
