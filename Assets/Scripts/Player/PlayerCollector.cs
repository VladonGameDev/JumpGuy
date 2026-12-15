using UnityEngine;

public class PlayerCollector : MonoBehaviour
{
    private RunWallet wallet;

    void Awake()
    {
        wallet = FindObjectOfType<RunWallet>();
    }

    public void CollectCoin(int amount, CoinType type)
    {
        float value = amount * BoosterEffects.CoinMultiplier;

        bool halve = BoosterEffects.BoosterActive(BoosterType.HalfCoins);

        int total = Mathf.FloorToInt(halve ? value * 0.5f : value);
        if (total <= 0) return;

        if (wallet == null) wallet = FindObjectOfType<RunWallet>();
        if (wallet == null) return;

        if (type == CoinType.Rare) wallet.AddRareCoins(total);
        else wallet.AddCoins(total);
    }

    public void CollectBooster(BoosterType type)
    {
        BoosterManager boosterManager = FindObjectOfType<BoosterManager>();
        if (boosterManager == null) return;

        boosterManager.ActivateBooster(type);
    }
}
