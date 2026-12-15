using UnityEngine;
using UnityEngine.UI;

public class RunButtonUI : MonoBehaviour
{
    private PlayerDataManager playerData;
    private RunProgressionManager progressionManager;
    private CameraController cameraController;
    private MainPanelAnimator mainPanelAnimator;
    private StatsManager statsManager;
    private RunWallet wallet;
    private Button button;

    void Awake()
    {
        Resolve();
    }

    void OnEnable()
    {
        Resolve();

        if (button == null) return;

        button.onClick.RemoveListener(StartRun);
        button.onClick.AddListener(StartRun);
    }

    void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(StartRun);
    }

    void Resolve()
    {
        if (playerData == null) playerData = FindObjectOfType<PlayerDataManager>();
        if (progressionManager == null) progressionManager = FindObjectOfType<RunProgressionManager>();
        if (cameraController == null) cameraController = FindObjectOfType<CameraController>();
        if (mainPanelAnimator == null) mainPanelAnimator = FindObjectOfType<MainPanelAnimator>();
        if (statsManager == null) statsManager = FindObjectOfType<StatsManager>();
        if (wallet == null) wallet = FindObjectOfType<RunWallet>();

        if (button == null) button = GetComponent<Button>();
        if (button == null) button = GetComponentInParent<Button>();
    }

    public void StartRun()
    {
        Resolve();

        if (progressionManager != null && progressionManager.IsRunning) return;

        if (statsManager != null) statsManager.ResetScore();
        if (wallet != null) wallet.ResetRun();

        if (mainPanelAnimator != null) mainPanelAnimator.SlideApart();
        if (progressionManager != null) progressionManager.StartRun();
        if (cameraController != null) cameraController.StartIntro();

        GameMenuUIController menu = FindObjectOfType<GameMenuUIController>();
        if (menu != null) menu.StartGame();
    }
}
