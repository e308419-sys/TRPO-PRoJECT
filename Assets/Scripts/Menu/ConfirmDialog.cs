using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Модальное окно подтверждения (выход, новая игра, сброс прогресса).
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class ConfirmDialog : MonoBehaviour
{
    public CanvasGroup group;
    public Text titleLabel;
    public Text messageLabel;
    public Text confirmLabel;
    public Text cancelLabel;
    public Button confirmButton;
    public Button cancelButton;
    public Button backdropButton;

    private Action _onConfirm;
    private Selectable _previousSelection;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (group == null)
            group = GetComponent<CanvasGroup>();

        if (confirmButton != null) confirmButton.onClick.AddListener(OnConfirmClicked);
        if (cancelButton != null) cancelButton.onClick.AddListener(Close);
        if (backdropButton != null) backdropButton.onClick.AddListener(Close);

        HideImmediate();
    }

    public void Show(string title, string message, string confirmText, string cancelText, Action onConfirm)
    {
        _onConfirm = onConfirm;
        IsOpen = true;

        if (titleLabel != null) titleLabel.text = title;
        if (messageLabel != null) messageLabel.text = message;
        if (confirmLabel != null) confirmLabel.text = confirmText;
        if (cancelLabel != null) cancelLabel.text = cancelText;

        if (EventSystem.current != null)
            _previousSelection = EventSystem.current.currentSelectedGameObject != null
                ? EventSystem.current.currentSelectedGameObject.GetComponent<Selectable>()
                : null;

        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;

        if (confirmButton != null) confirmButton.interactable = true;
        if (cancelButton != null) cancelButton.interactable = true;

        if (EventSystem.current != null && confirmButton != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(confirmButton.gameObject);
        }
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        _onConfirm = null;

        HideImmediate();

        if (EventSystem.current != null && _previousSelection != null && _previousSelection.IsActive())
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(_previousSelection.gameObject);
        }
    }

    private void OnConfirmClicked()
    {
        Action callback = _onConfirm;
        IsOpen = false;
        _onConfirm = null;
        HideImmediate();
        callback?.Invoke();
    }

    private void HideImmediate()
    {
        if (group == null) group = GetComponent<CanvasGroup>();

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        if (confirmButton != null) confirmButton.interactable = false;
        if (cancelButton != null) cancelButton.interactable = false;
    }
}
