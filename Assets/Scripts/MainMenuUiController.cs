using UnityEngine;

public class MainMenuUiController : MonoBehaviour
{
    public MainPanelAnimator mainPanelAnimator;

    private RunProgressionManager progressionManager;

    void Awake()
    {
        progressionManager = FindObjectOfType<RunProgressionManager>();
        if (mainPanelAnimator == null) mainPanelAnimator = GetComponent<MainPanelAnimator>();
        if (mainPanelAnimator == null) mainPanelAnimator = FindObjectOfType<MainPanelAnimator>();
    }

    public void StartGame()
    {
        if (mainPanelAnimator != null) mainPanelAnimator.SlideApart();

        if (progressionManager == null) progressionManager = FindObjectOfType<RunProgressionManager>();
        if (progressionManager != null && !progressionManager.IsRunning) progressionManager.StartRun();
    }
}
