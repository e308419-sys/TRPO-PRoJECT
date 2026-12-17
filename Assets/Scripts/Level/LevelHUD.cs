using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Игровой HUD уровня: сердца здоровья, счётчик желудей, подсказка по управлению
/// и всплывающие сообщения (открытые сундуки, предупреждения).
/// </summary>
public class LevelHUD : MonoBehaviour
{
    public PlayerController player;

    [Header("Здоровье и жёлуди")]
    public Image[] hearts;
    public Text acornLabel;

    [Header("Всплывающее сообщение")]
    public CanvasGroup toastGroup;
    public RectTransform toastPlate;
    public Text toastLabel;
    public float toastHold = 1.8f;
    public float toastFade = 0.15f;

    private Vector2 _toastHome;
    private Coroutine _toastRoutine;

    private void Awake()
    {
        if (toastPlate != null) _toastHome = toastPlate.anchoredPosition;
        HideToastImmediate();

        if (player != null)
        {
            player.HealthChanged += OnHealthChanged;
            player.AcornsChanged += OnAcornsChanged;
            player.Notice += OnNotice;
        }
    }

    private void Start()
    {
        if (player != null)
        {
            OnHealthChanged(player.Health, player.MaxHealth);
            OnAcornsChanged(player.Acorns);
        }

        ShowToast("Проберись через деревню вправо →", 2.4f);
    }

    private void OnDestroy()
    {
        if (player != null)
        {
            player.HealthChanged -= OnHealthChanged;
            player.AcornsChanged -= OnAcornsChanged;
            player.Notice -= OnNotice;
        }
    }

    private void OnHealthChanged(int current, int max)
    {
        if (hearts == null) return;

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;
            hearts[i].color = i < current
                ? Color.white
                : new Color(0.16f, 0.12f, 0.1f, 0.55f);
        }
    }

    private void OnAcornsChanged(int count)
    {
        if (acornLabel != null) acornLabel.text = "x " + count;
    }

    private void OnNotice(string message)
    {
        ShowToast(message);
    }

    public void ShowToast(string message, float hold = -1f)
    {
        if (toastLabel == null || toastGroup == null) return;

        toastLabel.text = message;

        if (_toastRoutine != null) StopCoroutine(_toastRoutine);
        _toastRoutine = StartCoroutine(ToastRoutine(hold > 0f ? hold : toastHold));
    }

    private void HideToastImmediate()
    {
        if (toastGroup == null) return;
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        toastGroup.interactable = false;
        if (toastPlate != null) toastPlate.anchoredPosition = _toastHome;
    }

    private IEnumerator ToastRoutine(float hold)
    {
        float time = 0f;
        while (time < toastFade)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / toastFade);
            toastGroup.alpha = k;
            if (toastPlate != null)
                toastPlate.anchoredPosition = Vector2.Lerp(_toastHome + Vector2.up * 14f, _toastHome, k);
            yield return null;
        }

        toastGroup.alpha = 1f;
        if (toastPlate != null) toastPlate.anchoredPosition = _toastHome;

        yield return new WaitForSecondsRealtime(hold);

        time = 0f;
        while (time < toastFade)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / toastFade);
            toastGroup.alpha = 1f - k;
            if (toastPlate != null)
                toastPlate.anchoredPosition = _toastHome + Vector2.up * (k * 10f);
            yield return null;
        }

        HideToastImmediate();
        _toastRoutine = null;
    }
}
