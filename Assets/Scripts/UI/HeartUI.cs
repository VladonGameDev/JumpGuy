using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HeartUI : MonoBehaviour
{
    public Slider heartSlider;
    public TextMeshProUGUI heartText;

    private PlayerDataManager playerData;
    private bool subscribed;

    void Awake()
    {
        playerData = FindObjectOfType<PlayerDataManager>();

        if (heartText == null) heartText = UITools.Text(transform, "Text (TMP)");
        if (heartSlider == null) heartSlider = GetComponentInChildren<Slider>(true);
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

        playerData.OnHeartsChanged += HandleHeartsChanged;
        subscribed = true;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;

        subscribed = false;
        if (playerData == null) return;

        playerData.OnHeartsChanged -= HandleHeartsChanged;
    }

    void HandleHeartsChanged(int value) { Refresh(); }

    public void Refresh()
    {
        if (playerData == null) playerData = FindObjectOfType<PlayerDataManager>();
        if (playerData == null) return;

        if (heartText != null) heartText.text = playerData.Hearts + "/" + playerData.MaxHearts;

        if (heartSlider != null)
        {
            heartSlider.maxValue = playerData.MaxHearts;
            heartSlider.value = playerData.Hearts;
        }
    }
}
