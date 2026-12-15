using DG.Tweening;
using UnityEngine;

public class MainPanelAnimator : MonoBehaviour
{
    public float slideDuration = 0.45f;
    public float slideDelay = 0.05f;

    private RectTransform leftPanel;
    private RectTransform rightPanel;
    private Vector2 leftHome;
    private Vector2 rightHome;
    private bool cached;

    void Awake()
    {
        leftPanel = UITools.RectAt(transform, "LeftMainPanel");
        rightPanel = UITools.RectAt(transform, "RightMainPanel");

        if (leftPanel != null) leftHome = leftPanel.anchoredPosition;
        if (rightPanel != null) rightHome = rightPanel.anchoredPosition;

        cached = leftPanel != null && rightPanel != null;
    }

    public void SlideApart()
    {
        if (!cached) return;

        Kill();

        float leftWidth = leftPanel.rect.width;
        float rightWidth = rightPanel.rect.width;

        leftPanel.DOAnchorPos(leftHome + new Vector2(-leftWidth, 0f), slideDuration)
            .SetDelay(slideDelay).SetEase(Ease.InCubic).SetUpdate(true);

        rightPanel.DOAnchorPos(rightHome + new Vector2(rightWidth, 0f), slideDuration)
            .SetDelay(slideDelay).SetEase(Ease.InCubic).SetUpdate(true);
    }

    public void SlideTogether()
    {
        if (!cached) return;

        Kill();

        leftPanel.DOAnchorPos(leftHome, slideDuration).SetEase(Ease.OutCubic).SetUpdate(true);
        rightPanel.DOAnchorPos(rightHome, slideDuration).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    public void SnapHome()
    {
        if (!cached) return;

        Kill();

        leftPanel.gameObject.SetActive(true);
        rightPanel.gameObject.SetActive(true);

        leftPanel.anchoredPosition = leftHome;
        rightPanel.anchoredPosition = rightHome;
    }

    // Панели уезжают за край и выключаются, чтобы после смерти
    // на экране не оставалось ничего, кроме панели смерти.
    public void HidePanels()
    {
        if (!cached) return;

        Kill();

        float leftWidth = leftPanel.rect.width;
        float rightWidth = rightPanel.rect.width;

        leftPanel.DOAnchorPos(leftHome + new Vector2(-leftWidth, 0f), slideDuration)
            .SetEase(Ease.InCubic).SetUpdate(true)
            .OnComplete(() => leftPanel.gameObject.SetActive(false));

        rightPanel.DOAnchorPos(rightHome + new Vector2(rightWidth, 0f), slideDuration)
            .SetEase(Ease.InCubic).SetUpdate(true)
            .OnComplete(() => rightPanel.gameObject.SetActive(false));
    }

    public void ShowPanelsImmediate()
    {
        if (!cached) return;

        Kill();

        leftPanel.gameObject.SetActive(true);
        rightPanel.gameObject.SetActive(true);

        leftPanel.anchoredPosition = leftHome;
        rightPanel.anchoredPosition = rightHome;
    }

    void Kill()
    {
        leftPanel.DOKill();
        rightPanel.DOKill();
    }
}
