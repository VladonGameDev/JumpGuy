using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class UIPanel : MonoBehaviour
{
    [Header("Type")]
    public UIPanelType panelType = UIPanelType.None;

    [Header("Animation")]
    public float openDuration = 0.25f;
    public float closeDuration = 0.2f;
    public float startScale = 0.85f;
    public bool animateScale = true;

    [Header("Parts")]
    public RectTransform popup;
    public Button closeButton;

    public event Action<UIPanel> OnOpened;
    public event Action<UIPanel> OnClosed;

    public bool IsOpen { get; private set; }

    private CanvasGroup canvasGroup;
    private Tweener scaleTween;
    private Tweener fadeTween;
    private bool initialized;

    public CanvasGroup Group
    {
        get
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            return canvasGroup;
        }
    }

    public void Initialize()
    {
        if (initialized) return;
        initialized = true;

        if (popup == null) popup = UITools.RectAt(transform, "Popup");
        if (popup == null) popup = transform as RectTransform;

        if (closeButton == null) closeButton = UITools.ButtonAt(transform, "Popup/Button_Close_02");
        if (closeButton == null) closeButton = UITools.ButtonAt(transform, "Button_Close_02");

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Close);
            closeButton.onClick.AddListener(Close);
        }

        CanvasGroup group = Group;
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        if (popup != null) popup.localScale = animateScale ? Vector3.one * startScale : Vector3.one;
        IsOpen = false;
    }

    public void Open()
    {
        Initialize();

        gameObject.SetActive(true);
        IsOpen = true;

        KillTweens();

        CanvasGroup group = Group;
        group.blocksRaycasts = true;
        group.interactable = true;
        group.alpha = 0f;

        if (popup != null) popup.localScale = animateScale ? Vector3.one * startScale : Vector3.one;

        fadeTween = group.DOFade(1f, openDuration).SetEase(Ease.OutQuad).SetUpdate(true);

        if (popup != null && animateScale)
        {
            scaleTween = popup.DOScale(Vector3.one, openDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }

        if (OnOpened != null) OnOpened(this);
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        KillTweens();

        CanvasGroup group = Group;
        fadeTween = group.DOFade(0f, closeDuration).SetEase(Ease.InQuad).SetUpdate(true);

        if (popup != null && animateScale)
        {
            scaleTween = popup.DOScale(Vector3.one * startScale, closeDuration).SetEase(Ease.InQuad).SetUpdate(true);
            scaleTween.OnComplete(FinishClose);
        }
        else
        {
            fadeTween.OnComplete(FinishClose);
        }

        if (OnClosed != null) OnClosed(this);
    }

    public void CloseImmediate()
    {
        KillTweens();

        IsOpen = false;

        CanvasGroup group = Group;
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        if (popup != null) popup.localScale = animateScale ? Vector3.one * startScale : Vector3.one;

        gameObject.SetActive(false);
    }

    void FinishClose()
    {
        if (this == null) return;

        CanvasGroup group = Group;
        group.blocksRaycasts = false;
        group.interactable = false;
        gameObject.SetActive(false);
    }

    void KillTweens()
    {
        if (scaleTween != null && scaleTween.IsActive()) scaleTween.Kill();
        if (fadeTween != null && fadeTween.IsActive()) fadeTween.Kill();

        if (canvasGroup != null) canvasGroup.DOKill();
        if (popup != null) popup.DOKill();
    }
}
