using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DifficultyStatsUI : MonoBehaviour
{
    public TextMeshProUGUI statsText;
    public Button resetButton;

    private DifficultyStatsTracker statsTracker;

    void Awake()
    {
        statsTracker = FindObjectOfType<DifficultyStatsTracker>();
        if (statsText == null) statsText = UITools.FindText(transform, "Score text");
        if (resetButton == null) resetButton = UITools.FindButton(transform, "Button (Legacy)");
    }

    void OnEnable()
    {
        if (resetButton != null) resetButton.onClick.AddListener(ResetStats);
        Refresh();
    }

    void OnDisable()
    {
        if (resetButton != null) resetButton.onClick.RemoveListener(ResetStats);
    }

    public void ResetStats()
    {
        if (statsTracker == null) statsTracker = FindObjectOfType<DifficultyStatsTracker>();
        if (statsTracker != null) statsTracker.ResetStats();

        Refresh();
    }

    public void Refresh()
    {
        if (statsText == null) return;
        if (statsTracker == null) statsTracker = FindObjectOfType<DifficultyStatsTracker>();
        if (statsTracker == null) return;

        string text = "";
        for (int i = 0; i < 5; i++)
        {
            float avgTime = statsTracker.GetAverageTime(i);
            float avgObjects = statsTracker.GetAverageObjectsPerRun(i);
            text += "Phase " + (i + 1) + ":\nAvg Time: " + avgTime.ToString("F2") + "s | Avg Obj: " + avgObjects.ToString("F1") + "\n\n";
        }

        statsText.text = text;
    }
}
