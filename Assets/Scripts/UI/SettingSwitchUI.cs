using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Переключатель ON/OFF в панели настроек (BGM / SFX / Haptic).
/// Кликабелен по всей площади свитча, переключает визуальные группы On/Off
/// с анимацией и сохраняет состояние в PlayerPrefs.
/// </summary>
[RequireComponent(typeof(Button))]
public class SettingSwitchUI : MonoBehaviour
{
    [Header("State")]
    public string prefsKey = "setting_switch";
    public bool defaultValue = true;

    [Header("Visuals")]
    public GameObject onVisual;
    public GameObject offVisual;

    [Header("Animation")]
    public float switchDuration = 0.18f;
    public float popScale = 0.86f;

    [Header("Audio")]
    [Tooltip("Необязательно: источник, которому выставляется mute по состоянию свитча.")]
    public AudioSource targetSource;

    public bool IsOn { get; private set; }

    private Button button;
    private Tweener popTween;
    private RectTransform popTarget;

    void Awake()
    {
        button = GetComponent<Button>();

        if (onVisual == null)
        {
            Transform on = transform.Find("On");
            if (on != null) onVisual = on.gameObject;
        }

        if (offVisual == null)
        {
            Transform off = transform.Find("Off");
            if (off != null) offVisual = off.gameObject;
        }

        if (button != null) button.onClick.AddListener(Toggle);
    }

    void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(Toggle);
    }

    void OnEnable()
    {
        IsOn = PlayerPrefs.GetInt(prefsKey, defaultValue ? 1 : 0) == 1;
        ApplyState(false);
    }

    public void Toggle()
    {
        SetState(!IsOn);
    }

    public void SetState(bool value)
    {
        IsOn = value;

        PlayerPrefs.SetInt(prefsKey, value ? 1 : 0);
        PlayerPrefs.Save();

        ApplyState(true);
    }

    void ApplyState(bool animate)
    {
        if (onVisual != null) onVisual.SetActive(IsOn);
        if (offVisual != null) offVisual.SetActive(!IsOn);
        if (targetSource != null) targetSource.mute = !IsOn;

        if (!animate) return;

        // Анимируем активную визуальную группу, а не корень:
        // масштаб корня занят UIButtonPress (анимация нажатия).
        GameObject active = IsOn ? onVisual : offVisual;
        if (active == null) return;

        popTarget = active.transform as RectTransform;
        if (popTarget == null) return;

        KillTween();

        popTarget.localScale = Vector3.one * popScale;
        popTween = popTarget.DOScale(Vector3.one, switchDuration).SetEase(Ease.OutBack).SetUpdate(true);
    }

    void KillTween()
    {
        if (popTween != null && popTween.IsActive()) popTween.Kill();
        if (popTarget != null) popTarget.DOKill();
    }
}
