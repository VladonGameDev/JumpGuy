using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ResourceKind
{
    Coins,
    RareCoins
}

public class ResourceBarUI : MonoBehaviour
{
    public ResourceKind kind = ResourceKind.Coins;
    public Image icon;
    public Sprite iconSprite;
    public TextMeshProUGUI valueText;

    private PlayerDataManager playerData;
    private bool subscribed;

    void Awake()
    {
        playerData = FindObjectOfType<PlayerDataManager>();

        if (icon == null) icon = UITools.ImageAt(transform, "Icon");
        if (valueText == null) valueText = UITools.Text(transform, "Icon/Text (TMP)");
        if (icon != null && iconSprite != null) icon.sprite = iconSprite;
    }

    void OnEnable()
    {
        Subscribe();
        Refresh();
    }

    void Start()
    {
        Subscribe();
        Refresh();
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void Subscribe()
    {
        if (subscribed) return;

        if (playerData == null) playerData = FindObjectOfType<PlayerDataManager>();
        if (playerData == null) return;

        playerData.OnCoinsChanged += HandleBalanceChanged;
        playerData.OnRareCoinsChanged += HandleBalanceChanged;
        subscribed = true;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;

        subscribed = false;
        if (playerData == null) return;

        playerData.OnCoinsChanged -= HandleBalanceChanged;
        playerData.OnRareCoinsChanged -= HandleBalanceChanged;
    }

    void HandleBalanceChanged(int value) { Refresh(); }

    public void Refresh()
    {
        if (valueText == null) return;

        if (playerData == null) playerData = FindObjectOfType<PlayerDataManager>();

        int balance = 0;
        if (playerData != null)
            balance = kind == ResourceKind.Coins ? playerData.Coins : playerData.RareCoins;

        valueText.text = balance.ToString();
    }
}
