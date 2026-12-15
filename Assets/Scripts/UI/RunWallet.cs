using System;
using UnityEngine;

public class RunWallet : MonoBehaviour
{
    public event Action<int> OnCoinsChanged;
    public event Action<int> OnRareCoinsChanged;

    public int Coins { get; private set; }
    public int RareCoins { get; private set; }

    private PlayerDataManager playerData;
    private bool committed;

    void Awake()
    {
        playerData = FindObjectOfType<PlayerDataManager>();
    }

    void OnEnable()
    {
        ResetRun();
    }

    public void ResetRun()
    {
        Coins = 0;
        RareCoins = 0;
        committed = false;

        if (OnCoinsChanged != null) OnCoinsChanged(Coins);
        if (OnRareCoinsChanged != null) OnRareCoinsChanged(RareCoins);
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;

        Coins += amount;
        if (OnCoinsChanged != null) OnCoinsChanged(Coins);
    }

    public void AddRareCoins(int amount)
    {
        if (amount <= 0) return;

        RareCoins += amount;
        if (OnRareCoinsChanged != null) OnRareCoinsChanged(RareCoins);
    }

    public void Commit()
    {
        if (committed) return;
        committed = true;

        if (playerData == null) playerData = FindObjectOfType<PlayerDataManager>();

        if (playerData != null)
        {
            playerData.AddCoins(Coins);
            playerData.AddRareCoins(RareCoins);
            playerData.Save();
        }

        Coins = 0;
        RareCoins = 0;

        if (OnCoinsChanged != null) OnCoinsChanged(Coins);
        if (OnRareCoinsChanged != null) OnRareCoinsChanged(RareCoins);
    }

    void OnApplicationQuit()
    {
        Commit();
    }

    void OnDestroy()
    {
        Commit();
    }
}
