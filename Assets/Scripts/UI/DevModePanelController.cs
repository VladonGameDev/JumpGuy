using UnityEngine;
using UnityEngine.UI;

public class DevModePanelController : MonoBehaviour
{
    public GameObject difficultyStatsPanel;
    public GameObject devStatsPanel;
    public Button devModeButton;

    private PlayerDataManager playerData;
    private RunProgressionManager progressionManager;
    private PlayerMediator playerMediator;
    private ColliderVisualizer colliderVisualizer;
    private PlayerTrailDebug playerTrailDebug;

    // Apply() вызывается каждый кадр, поэтому FindObjectOfType здесь недопустим.
    // Если медиатор появился позже, ищем его не чаще раза в секунду.
    private const float MediatorRetryInterval = 1f;
    private float mediatorRetryTimer;

    void Awake()
    {
        playerData = FindObjectOfType<PlayerDataManager>();
        progressionManager = FindObjectOfType<RunProgressionManager>();
        playerMediator = FindObjectOfType<PlayerMediator>();
        colliderVisualizer = FindObjectOfType<ColliderVisualizer>();
        playerTrailDebug = FindObjectOfType<PlayerTrailDebug>();

        if (devModeButton == null) devModeButton = UITools.ButtonAt(transform, "Settings/Popup/Group/Group_Button_1/Button_02_Red (1)");
    }

    void OnEnable()
    {
        if (playerData != null) playerData.OnDevModeChanged += HandleDevModeChanged;
        if (devModeButton != null) devModeButton.onClick.AddListener(ToggleDevMode);

        Apply();
    }

    void OnDisable()
    {
        if (playerData != null) playerData.OnDevModeChanged -= HandleDevModeChanged;
        if (devModeButton != null) devModeButton.onClick.RemoveListener(ToggleDevMode);
    }

    void Update()
    {
        Apply();
    }

    void HandleDevModeChanged(bool value) { Apply(); }

    public void ToggleDevMode()
    {
        if (playerData == null) return;

        playerData.ToggleDevMode();
    }

    void Apply()
    {
        bool devMode = playerData != null && playerData.DevMode;
        bool running = progressionManager != null && progressionManager.IsRunning;

        // После смерти RunProgressionManager.StopRun() снимает IsRunning,
        // из-за чего условие "devMode && !running" ошибочно показывало панель
        // статов на экране смерти. На экране смерти не должно быть ни одной
        // из dev-панелей.
        if (playerMediator == null && Time.unscaledTime >= mediatorRetryTimer)
        {
            mediatorRetryTimer = Time.unscaledTime + MediatorRetryInterval;
            playerMediator = FindObjectOfType<PlayerMediator>();
        }

        bool dead = playerMediator != null && playerMediator.IsDead;

        if (difficultyStatsPanel != null) difficultyStatsPanel.SetActive(devMode && !running && !dead);
        if (devStatsPanel != null) devStatsPanel.SetActive(devMode && running && !dead);

        if (colliderVisualizer != null) colliderVisualizer.showColliders = devMode;
        if (playerTrailDebug != null) playerTrailDebug.enabled = devMode;
    }
}
