using TMPro;
using UnityEngine;

public class HighScoreUI : MonoBehaviour
{
    public TextMeshProUGUI scoreText;
    public string prefix = "RECORD SCORE: ";

    private PlayerDataManager playerData;

    void Awake()
    {
        playerData = FindObjectOfType<PlayerDataManager>();

        if (scoreText == null) scoreText = UITools.Text(transform, "Text (TMP)");
    }

    void OnEnable()
    {
        if (playerData != null) playerData.OnHighScoreChanged += HandleHighScoreChanged;
        Refresh();
    }

    void OnDisable()
    {
        if (playerData != null) playerData.OnHighScoreChanged -= HandleHighScoreChanged;
    }

    void Update()
    {
        Refresh();
    }

    void HandleHighScoreChanged(int value) { Refresh(); }

    public void Refresh()
    {
        if (scoreText == null) return;

        if (playerData == null) playerData = FindObjectOfType<PlayerDataManager>();

        int value = playerData != null ? playerData.HighScore : 0;
        scoreText.text = prefix + value;
    }
}
