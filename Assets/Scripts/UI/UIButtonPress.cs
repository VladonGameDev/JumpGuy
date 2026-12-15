using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UIButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float pressedScale = 0.95f;
    public float pressInDuration = 0.08f;
    public float pressOutDuration = 0.12f;

    private RectTransform rect;
    private Vector3 baseScale = Vector3.one;
    private Tween tween;
    private bool captured;

    void Awake()
    {
        rect = transform as RectTransform;
        baseScale = rect != null ? rect.localScale : Vector3.one;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        captured = true;
        Play(pressedScale, pressInDuration);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!captured) return;
        captured = false;
        Play(1f, pressOutDuration);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!captured) return;
        captured = false;
        Play(1f, pressOutDuration);
    }

    void OnDisable()
    {
        captured = false;
        Kill();
        if (rect != null) rect.localScale = baseScale;
    }

    void Play(float scale, float duration)
    {
        if (rect == null) return;

        Kill();
        tween = rect.DOScale(baseScale * scale, duration).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    void Kill()
    {
        if (tween != null && tween.IsActive()) tween.Kill();
        if (rect != null) rect.DOKill();
    }
}
