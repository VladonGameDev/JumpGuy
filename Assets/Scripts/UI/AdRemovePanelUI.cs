using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AdRemovePanelUI : MonoBehaviour
{
    public Button purchaseButton;
    public TextMeshProUGUI purchaseText;
    public TextMeshProUGUI descriptionText;
    public string purchaseLabel = "$4.99";
    public string disabledLabel = "ADS DISABLED";

    private PlayerDataManager playerData;

    void Awake()
    {
        playerData = FindObjectOfType<PlayerDataManager>();
        if (purchaseText == null) purchaseText = UITools.FindText(transform, "Button_02_Green");
        if (purchaseButton == null) purchaseButton = UITools.FindButton(transform, "Button_02_Green");
        if (descriptionText == null) descriptionText = UITools.FindText(transform, "Text_Description");
    }

    void OnEnable()
    {
        if (playerData != null) playerData.OnAdRemoved += HandleAdRemoved;
        if (purchaseButton != null) purchaseButton.onClick.AddListener(Purchase);
        Refresh();
    }

    void OnDisable()
    {
        if (playerData != null) playerData.OnAdRemoved -= HandleAdRemoved;
        if (purchaseButton != null) purchaseButton.onClick.RemoveListener(Purchase);
    }

    void HandleAdRemoved(bool value) { Refresh(); }

    public void Purchase()
    {
        if (playerData == null) return;
        if (playerData.IsAdRemoved) return;

        playerData.RemoveAds();
    }

    void Refresh()
    {
        bool removed = playerData != null && playerData.IsAdRemoved;

        if (purchaseButton != null) purchaseButton.interactable = !removed;
        if (purchaseText != null) purchaseText.text = removed ? disabledLabel : purchaseLabel;
        if (descriptionText != null) descriptionText.gameObject.SetActive(!removed);
    }
}
