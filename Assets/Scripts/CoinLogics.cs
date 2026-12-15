using UnityEngine;

public class CoinLogics : MonoBehaviour
{
    public float animSpeed = 1.5f;
    public CoinType coinType = CoinType.Normal;
    public int value = 1;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        RunWallet wallet = FindObjectOfType<RunWallet>();
        if (wallet == null) return;

        if (coinType == CoinType.Rare) wallet.AddRareCoins(value);
        else wallet.AddCoins(value);

        Destroy(gameObject, 0.1f);
    }
}
