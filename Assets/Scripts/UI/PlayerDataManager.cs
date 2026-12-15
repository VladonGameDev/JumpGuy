using System;
using UnityEngine;

public class PlayerDataManager : MonoBehaviour
{
    public const string PlayerLevelKey = "PlayerLevel";
    public const string PlayerXPKey = "PlayerXP";
    public const string CoinsKey = "Coins";
    public const string RareCoinsKey = "RareCoins";
    public const string HeartsKey = "Hearts";
    public const string MaxHeartsKey = "MaxHearts";
    public const string HighScoreKey = "HighScore";
    public const string AdRemovedKey = "IsAdRemoved";
    public const string DevModeKey = "DevMode";
    public const string HeartRefillKey = "HeartsNextRefillUtc";

    public event Action<int> OnCoinsChanged;
    public event Action<int> OnRareCoinsChanged;
    public event Action<float> OnXPChanged;
    public event Action<int> OnHeartsChanged;
    public event Action<int> OnHighScoreChanged;
    public event Action<bool> OnAdRemoved;
    public event Action<int> OnLevelChanged;
    public event Action<bool> OnDevModeChanged;

    [Header("Progression")]
    public float baseXpPerLevel = 100f;

    [Header("Hearts")]
    public int defaultMaxHearts = 3;
    public float heartRegenerationSeconds = 3600f;

    public int PlayerLevel { get; private set; }
    public float PlayerXP { get; private set; }
    public int Coins { get; private set; }
    public int RareCoins { get; private set; }
    public int Hearts { get; private set; }
    public int MaxHearts { get; private set; }
    public int HighScore { get; private set; }
    public bool IsAdRemoved { get; private set; }
    public bool DevMode { get; private set; }

    private long heartRefillUtcTicks;

    public float XPForNextLevel
    {
        get { return Mathf.Max(1f, baseXpPerLevel * Mathf.Max(1, PlayerLevel)); }
    }

    public float LevelProgress
    {
        get { return Mathf.Clamp01(PlayerXP / XPForNextLevel); }
    }

    public float HeartRefillRemainingSeconds
    {
        get
        {
            if (Hearts >= MaxHearts || heartRefillUtcTicks <= 0L) return 0f;

            double remaining = new DateTime(heartRefillUtcTicks, DateTimeKind.Utc).Subtract(DateTime.UtcNow).TotalSeconds;
            return remaining > 0d ? (float)remaining : 0f;
        }
    }

    public float HeartRefillProgress
    {
        get
        {
            if (heartRegenerationSeconds <= 0f) return 0f;
            return Mathf.Clamp01(1f - HeartRefillRemainingSeconds / heartRegenerationSeconds);
        }
    }

    void Awake()
    {
        Load();
    }

    void Update()
    {
        UpdateHeartRegeneration();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    void OnApplicationQuit()
    {
        Save();
    }

    public void AddCoins(int amount)
    {
        if (amount == 0) return;

        Coins = Mathf.Max(0, Coins + amount);
        PlayerPrefs.SetInt(CoinsKey, Coins);
        if (OnCoinsChanged != null) OnCoinsChanged(Coins);
    }

    public void AddRareCoins(int amount)
    {
        if (amount == 0) return;

        RareCoins = Mathf.Max(0, RareCoins + amount);
        PlayerPrefs.SetInt(RareCoinsKey, RareCoins);
        if (OnRareCoinsChanged != null) OnRareCoinsChanged(RareCoins);
    }

    public void AddXP(float amount)
    {
        if (amount <= 0f) return;

        PlayerXP += amount;

        while (PlayerXP >= XPForNextLevel)
        {
            PlayerXP -= XPForNextLevel;
            PlayerLevel++;
            PlayerPrefs.SetInt(PlayerLevelKey, PlayerLevel);
            if (OnLevelChanged != null) OnLevelChanged(PlayerLevel);
        }

        PlayerPrefs.SetFloat(PlayerXPKey, PlayerXP);
        if (OnXPChanged != null) OnXPChanged(PlayerXP);
    }

    public void AddHearts(int amount)
    {
        if (amount <= 0) return;
        if (Hearts >= MaxHearts) return;

        Hearts = Mathf.Min(MaxHearts, Hearts + amount);
        PlayerPrefs.SetInt(HeartsKey, Hearts);
        ResetHeartRefillIfFull();
        if (OnHeartsChanged != null) OnHeartsChanged(Hearts);
    }

    public void RemoveHeart()
    {
        if (Hearts <= 0) return;

        bool wasFull = Hearts >= MaxHearts;
        Hearts--;
        PlayerPrefs.SetInt(HeartsKey, Hearts);

        if (wasFull || heartRefillUtcTicks <= 0L) StartHeartRefill();

        if (OnHeartsChanged != null) OnHeartsChanged(Hearts);
    }

    public void SetHighScore(int value)
    {
        if (value <= HighScore) return;

        HighScore = value;
        PlayerPrefs.SetInt(HighScoreKey, HighScore);
        if (OnHighScoreChanged != null) OnHighScoreChanged(HighScore);
    }

    public void RemoveAds()
    {
        if (IsAdRemoved) return;

        IsAdRemoved = true;
        PlayerPrefs.SetInt(AdRemovedKey, 1);
        if (OnAdRemoved != null) OnAdRemoved(true);
        Save();
    }

    public void SetDevMode(bool value)
    {
        DevMode = value;
        PlayerPrefs.SetInt(DevModeKey, value ? 1 : 0);
        if (OnDevModeChanged != null) OnDevModeChanged(DevMode);
        Save();
    }

    public void ToggleDevMode()
    {
        SetDevMode(!DevMode);
    }

    public void Save()
    {
        PlayerPrefs.SetInt(PlayerLevelKey, PlayerLevel);
        PlayerPrefs.SetFloat(PlayerXPKey, PlayerXP);
        PlayerPrefs.SetInt(CoinsKey, Coins);
        PlayerPrefs.SetInt(RareCoinsKey, RareCoins);
        PlayerPrefs.SetInt(HeartsKey, Hearts);
        PlayerPrefs.SetInt(MaxHeartsKey, MaxHearts);
        PlayerPrefs.SetInt(HighScoreKey, HighScore);
        PlayerPrefs.SetInt(AdRemovedKey, IsAdRemoved ? 1 : 0);
        PlayerPrefs.SetInt(DevModeKey, DevMode ? 1 : 0);
        PlayerPrefs.SetString(HeartRefillKey, heartRefillUtcTicks.ToString());
        PlayerPrefs.Save();
    }

    public void Load()
    {
        MaxHearts = PlayerPrefs.GetInt(MaxHeartsKey, defaultMaxHearts);
        if (MaxHearts <= 0) MaxHearts = defaultMaxHearts;

        PlayerLevel = Mathf.Max(1, PlayerPrefs.GetInt(PlayerLevelKey, 1));
        PlayerXP = Mathf.Max(0f, PlayerPrefs.GetFloat(PlayerXPKey, 0f));
        Coins = Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0));
        RareCoins = Mathf.Max(0, PlayerPrefs.GetInt(RareCoinsKey, 0));
        Hearts = Mathf.Clamp(PlayerPrefs.GetInt(HeartsKey, MaxHearts), 0, MaxHearts);
        HighScore = Mathf.Max(0, PlayerPrefs.GetInt(HighScoreKey, 0));
        IsAdRemoved = PlayerPrefs.GetInt(AdRemovedKey, 0) == 1;
        DevMode = PlayerPrefs.GetInt(DevModeKey, 0) == 1;

        long ticks = 0L;
        long.TryParse(PlayerPrefs.GetString(HeartRefillKey, "0"), out ticks);
        heartRefillUtcTicks = ticks;

        UpdateHeartRegeneration();
        BroadcastAll();
    }

    public void BroadcastAll()
    {
        if (OnCoinsChanged != null) OnCoinsChanged(Coins);
        if (OnRareCoinsChanged != null) OnRareCoinsChanged(RareCoins);
        if (OnXPChanged != null) OnXPChanged(PlayerXP);
        if (OnHeartsChanged != null) OnHeartsChanged(Hearts);
        if (OnHighScoreChanged != null) OnHighScoreChanged(HighScore);
        if (OnAdRemoved != null) OnAdRemoved(IsAdRemoved);
        if (OnLevelChanged != null) OnLevelChanged(PlayerLevel);
        if (OnDevModeChanged != null) OnDevModeChanged(DevMode);
    }

    void UpdateHeartRegeneration()
    {
        if (Hearts >= MaxHearts)
        {
            ResetHeartRefillIfFull();
            return;
        }

        if (heartRefillUtcTicks <= 0L)
        {
            StartHeartRefill();
            return;
        }

        DateTime target = new DateTime(heartRefillUtcTicks, DateTimeKind.Utc);
        if (DateTime.UtcNow < target) return;

        Hearts++;
        heartRefillUtcTicks = Hearts >= MaxHearts ? 0L : target.AddSeconds(heartRegenerationSeconds).Ticks;

        PlayerPrefs.SetInt(HeartsKey, Hearts);
        PlayerPrefs.SetString(HeartRefillKey, heartRefillUtcTicks.ToString());
        if (OnHeartsChanged != null) OnHeartsChanged(Hearts);
    }

    void StartHeartRefill()
    {
        heartRefillUtcTicks = DateTime.UtcNow.AddSeconds(heartRegenerationSeconds).Ticks;
        PlayerPrefs.SetString(HeartRefillKey, heartRefillUtcTicks.ToString());
    }

    void ResetHeartRefillIfFull()
    {
        if (Hearts < MaxHearts || heartRefillUtcTicks == 0L) return;

        heartRefillUtcTicks = 0L;
        PlayerPrefs.SetString(HeartRefillKey, "0");
    }
}
