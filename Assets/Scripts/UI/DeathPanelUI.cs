using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DeathPanelUI : MonoBehaviour
{
    [Header("Parts")]
    public RectTransform popup;
    public CanvasGroup group;
    public GameObject menuButtonRoot;
    public Button continueAdButton;
    public Button continueHeartButton;
    public Button menuButton;
    public TextMeshProUGUI heartButtonText;
    public Image heartButtonIcon;

    [Header("Animation")]
    public float openDuration = 0.35f;
    public float startScale = 0.8f;
    public float menuRevealDelay = 4f;

    [Header("Colors")]
    public Color enabledTextColor = Color.white;
    public Color disabledTextColor = new Color(1f, 1f, 1f, 0.35f);

    private PlayerMediator playerMediator;
    private PlayerDataManager playerData;
    private GameMenuUIController menuController;

    private Tweener scaleTween;
    private Tweener fadeTween;
    private Coroutine menuRoutine;
    private bool visible;

    void Awake()
    {
        if (popup == null) popup = UITools.RectAt(transform, "Popup");
        if (group == null) group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();

        if (continueAdButton == null) continueAdButton = UITools.ButtonAt(transform, "Popup/Group_Buttons/Button_01_AD");
        if (continueHeartButton == null) continueHeartButton = UITools.ButtonAt(transform, "Popup/Group_Buttons/Button_03_Heart");
        if (menuButton == null) menuButton = UITools.ButtonAt(transform, "Popup/Group_Buttons/Button_02_Menu");

        if (menuButtonRoot == null && menuButton != null) menuButtonRoot = menuButton.gameObject;

        if (heartButtonText == null)
        {
            Transform found = UITools.FindPath(transform, "Popup/Group_Buttons/Button_03_Heart/Text (TMP)");
            if (found != null) heartButtonText = found.GetComponent<TextMeshProUGUI>();
        }

        if (heartButtonIcon == null)
        {
            Transform found = UITools.FindPath(transform, "Popup/Group_Buttons/Button_03_Heart/AD_Icon");
            if (found != null) heartButtonIcon = found.GetComponent<Image>();
        }

        // Панель стартует выключенной, поэтому FindObjectOfType её не видит —
        // Mediator передаёт себя явно через Register.
        if (playerMediator == null) playerMediator = FindObjectOfType<PlayerMediator>();
        if (playerData == null) playerData = FindObjectOfType<PlayerDataManager>();
        if (menuController == null) menuController = FindObjectOfType<GameMenuUIController>();

        if (continueAdButton != null)
        {
            continueAdButton.onClick.RemoveListener(ContinueWithAd);
            continueAdButton.onClick.AddListener(ContinueWithAd);
        }

        if (continueHeartButton != null)
        {
            continueHeartButton.onClick.RemoveListener(ContinueWithHeart);
            continueHeartButton.onClick.AddListener(ContinueWithHeart);
        }

        if (menuButton != null)
        {
            menuButton.onClick.RemoveListener(GoToMenu);
            menuButton.onClick.AddListener(GoToMenu);
        }

        ApplyClosedState();
    }

    // PlayerMediator создаётся раньше и не может найти выключенную панель
    // через FindObjectOfType, поэтому регистрируется сам.
    public void Register(PlayerMediator mediator)
    {
        if (mediator != null) playerMediator = mediator;
    }

    void OnDisable()
    {
        StopMenuRoutine();
        KillTweens();
    }

    public void Show()
    {
        gameObject.SetActive(true);

        visible = true;

        KillTweens();

        if (group != null)
        {
            group.alpha = 0f;
            group.blocksRaycasts = true;
            group.interactable = true;
        }

        if (popup != null) popup.localScale = Vector3.one * startScale;

        if (group != null)
            fadeTween = group.DOFade(1f, openDuration).SetEase(Ease.OutQuad).SetUpdate(true);

        if (popup != null)
            scaleTween = popup.DOScale(Vector3.one, openDuration).SetEase(Ease.OutBack).SetUpdate(true);

        RefreshHeartButton();
        HideMenuButton();
        StartMenuRoutine();
    }

    public void Hide()
    {
        visible = false;
        StopMenuRoutine();
        KillTweens();
        ApplyClosedState();
        gameObject.SetActive(false);
    }

    void ApplyClosedState()
    {
        visible = false;

        if (group != null)
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        if (popup != null) popup.localScale = Vector3.one * startScale;
    }

    void RefreshHeartButton()
    {
        bool hasHeart = playerData != null && playerData.Hearts > 0;

        if (continueHeartButton != null) continueHeartButton.interactable = hasHeart;
        if (heartButtonText != null) heartButtonText.color = hasHeart ? enabledTextColor : disabledTextColor;
        if (heartButtonIcon != null) heartButtonIcon.color = hasHeart ? Color.white : disabledTextColor;
    }

    void HideMenuButton()
    {
        if (menuButtonRoot == null) return;

        menuButtonRoot.SetActive(false);
    }

    void StartMenuRoutine()
    {
        StopMenuRoutine();
        menuRoutine = StartCoroutine(RevealMenuRoutine());
    }

    void StopMenuRoutine()
    {
        if (menuRoutine == null) return;

        StopCoroutine(menuRoutine);
        menuRoutine = null;
    }

    System.Collections.IEnumerator RevealMenuRoutine()
    {
        yield return new WaitForSecondsRealtime(menuRevealDelay);

        menuRoutine = null;
        if (!visible) yield break;

        if (menuButtonRoot != null)
        {
            menuButtonRoot.SetActive(true);

            RectTransform rect = menuButtonRoot.transform as RectTransform;
            if (rect != null)
            {
                rect.localScale = Vector3.one * 0.7f;
                rect.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);
            }
        }
    }

    void ContinueWithAd()
    {
        Resume();
    }

    void ContinueWithHeart()
    {
        if (playerData == null) playerData = FindObjectOfType<PlayerDataManager>();
        if (playerData == null || playerData.Hearts <= 0) return;

        playerData.RemoveHeart();
        Resume();
    }

    void GoToMenu()
    {
        if (menuController == null) menuController = FindObjectOfType<GameMenuUIController>();
        if (menuController != null) menuController.CommitRunWallet();

        if (playerData == null) playerData = FindObjectOfType<PlayerDataManager>();
        if (playerData != null) playerData.Save();

        PlayerPrefs.SetInt("isGameStarted", 0);
        PlayerPrefs.Save();

        // Полная перезагрузка сцены: сбрасывает весь рантайм-стейт
        // (игрок, мир, панели), а не только возвращает меню.
        Time.timeScale = 1f;
        Scene activeScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(activeScene.buildIndex, LoadSceneMode.Single);
    }

    void Resume()
    {
        if (playerMediator == null) playerMediator = FindObjectOfType<PlayerMediator>();
        if (playerMediator != null) playerMediator.Revive();

        Hide();
    }

    void KillTweens()
    {
        if (scaleTween != null && scaleTween.IsActive()) scaleTween.Kill();
        if (fadeTween != null && fadeTween.IsActive()) fadeTween.Kill();

        if (group != null) group.DOKill();
        if (popup != null) popup.DOKill();
    }
}
