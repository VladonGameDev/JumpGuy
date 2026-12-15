using UnityEngine;

public class StatsManager : MonoBehaviour
{
    [Header("References")]
    public RunProgressionManager progressionManager;

    [Header("Settings")]
    public float baseScoreRate = 10f;

    private float currentScore = 0f;
    private float pendingScore = 0f;
    private int displayedScore = 0;

    private PlayerDataManager playerData;
    private float recordCheckTimer = 0f;

    void Awake()
    {
        playerData = FindObjectOfType<PlayerDataManager>();
    }

    void Start()
    {
        currentScore = 0f;
        pendingScore = 0f;
        displayedScore = 0;
    }

    public void ResetScore()
    {
        currentScore = 0f;
        pendingScore = 0f;
        displayedScore = 0;
        recordCheckTimer = 0f;
    }

    void Update()
    {
        if (progressionManager == null || !progressionManager.IsRunning) return;

        AddScore(baseScoreRate * progressionManager.CurrentPhase.scoreMultiplier * Time.deltaTime);

        recordCheckTimer += Time.deltaTime;
        if (recordCheckTimer < 1f) return;

        recordCheckTimer = 0f;
        SubmitHighScore();
    }

    public void AddScore(float amount)
    {
        float value = amount * BoosterEffects.ScoreMultiplier;
        if (BoosterEffects.BoosterActive(BoosterType.HalfScore)) value *= 0.5f;

        pendingScore += value;

        int whole = Mathf.FloorToInt(pendingScore);
        if (whole <= 0) return;

        pendingScore -= whole;
        currentScore += whole;
        displayedScore = Mathf.FloorToInt(currentScore);
    }

    public int GetCurrentScore()
    {
        return displayedScore;
    }

    public int GetHighScore()
    {
        if (playerData != null) return playerData.HighScore;

        PlayerDataManager manager = FindObjectOfType<PlayerDataManager>();
        return manager != null ? manager.HighScore : 0;
    }

    public void SubmitHighScore()
    {
        if (displayedScore <= 0) return;

        if (playerData == null) playerData = FindObjectOfType<PlayerDataManager>();
        if (playerData == null) return;

        playerData.SetHighScore(displayedScore);
    }

    public void AddCoins(int amount)
    {
        RunWallet wallet = FindObjectOfType<RunWallet>();
        if (wallet == null) return;

        wallet.AddCoins(amount);
    }
}
