using TMPro;
using UnityEngine;

public class GameMenuUIController : MonoBehaviour
{
    [Header("HUD")]
    public GameObject hudPanel;
    public TextMeshProUGUI hudScoreText;
    public TextMeshProUGUI hudCoinsText;
    public TextMeshProUGUI hudRareCoinsText;

    [Header("Menu Panels")]
    public MainPanelAnimator mainPanelAnimator;

    private StatsManager statsManager;
    private RunProgressionManager progressionManager;
    private RunWallet wallet;
    private PlayerDataManager playerData;
    private bool hudVisible;
    private bool panelsHidden;

    void Awake()
    {
        statsManager = FindObjectOfType<StatsManager>();
        progressionManager = FindObjectOfType<RunProgressionManager>();
        wallet = FindObjectOfType<RunWallet>();
        playerData = FindObjectOfType<PlayerDataManager>();

        if (mainPanelAnimator == null) mainPanelAnimator = GetComponent<MainPanelAnimator>();
        if (mainPanelAnimator == null) mainPanelAnimator = FindObjectOfType<MainPanelAnimator>();

        if (hudPanel == null) hudPanel = UITools.FindRect(transform, "HUDPanel") != null ? UITools.FindRect(transform, "HUDPanel").gameObject : null;
        if (hudScoreText == null) hudScoreText = UITools.Text(transform, "HUDPanel/ScoreBar/Text (TMP)");
        if (hudCoinsText == null) hudCoinsText = UITools.Text(transform, "HUDPanel/CoinsBar/Text (TMP)");
        if (hudRareCoinsText == null) hudRareCoinsText = UITools.Text(transform, "HUDPanel/RareCoinsBar/Text (TMP)");
    }

    void Start()
    {
        SetHudVisible(false);
        SetPanelsHidden(false);
        if (mainPanelAnimator != null) mainPanelAnimator.SnapHome();
    }

    void OnEnable()
    {
        if (wallet != null)
        {
            wallet.OnCoinsChanged += HandleWalletChanged;
            wallet.OnRareCoinsChanged += HandleWalletChanged;
        }
    }

    void OnDisable()
    {
        if (wallet != null)
        {
            wallet.OnCoinsChanged -= HandleWalletChanged;
            wallet.OnRareCoinsChanged -= HandleWalletChanged;
        }
    }

    void Update()
    {
        bool running = progressionManager != null && progressionManager.IsRunning;

        SetHudVisible(running);
        if (running) UpdateHUD();
    }

    void SetHudVisible(bool visible)
    {
        if (hudVisible == visible) return;
        hudVisible = visible;

        if (hudPanel != null) hudPanel.SetActive(visible);
        if (panelsHidden) return;
        if (mainPanelAnimator == null) return;

        if (visible) mainPanelAnimator.SlideApart();
        else mainPanelAnimator.SlideTogether();
    }

    // После смерти на экране должна остаться только панель смерти:
    // левая и правая панели интерфейса прячутся и больше не появляются
    // до перезагрузки сцены. Флаг снимается только в Start(), то есть
    // при загрузке сцены заново.
    void SetPanelsHidden(bool hidden)
    {
        if (panelsHidden == hidden) return;
        panelsHidden = hidden;

        if (mainPanelAnimator == null) return;

        if (hidden) mainPanelAnimator.HidePanels();
        else mainPanelAnimator.SnapHome();
    }

    void HandleWalletChanged(int value) { UpdateHUD(); }

    void UpdateHUD()
    {
        if (hudScoreText != null && statsManager != null)
            hudScoreText.text = statsManager.GetCurrentScore().ToString();

        if (hudCoinsText != null)
            hudCoinsText.text = (wallet != null ? wallet.Coins : 0).ToString();

        if (hudRareCoinsText != null)
            hudRareCoinsText.text = (wallet != null ? wallet.RareCoins : 0).ToString();
    }

    public void OnPlayerDeath()
    {
        SetHudVisible(false);
        SetPanelsHidden(true);
    }

    public void StartGame()
    {
        SetHudVisible(true);
    }

    public void CommitRunWallet()
    {
        if (wallet != null) wallet.Commit();
        if (playerData != null) playerData.Save();
    }
}
