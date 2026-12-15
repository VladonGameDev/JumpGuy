using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileUI : MonoBehaviour
{
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI nameText;
    public Slider levelSlider;
    public TextMeshProUGUI xpText;

    private PlayerDataManager playerData;

    void Awake()
    {
        playerData = FindObjectOfType<PlayerDataManager>();

        if (levelText == null) levelText = UITools.Text(transform, "Level/Text (TMP)");
        if (levelSlider == null) levelSlider = UITools.SliderAt(transform, "Level/Slider_Level/Slider_02_Orange");
        if (xpText == null) xpText = UITools.Text(transform, "Level/Slider_Level/Slider_02_Orange/Text (TMP)");
    }

    void OnEnable()
    {
        if (playerData != null)
        {
            playerData.OnXPChanged += HandleXPChanged;
            playerData.OnLevelChanged += HandleLevelChanged;
        }

        Refresh();
    }

    void OnDisable()
    {
        if (playerData != null)
        {
            playerData.OnXPChanged -= HandleXPChanged;
            playerData.OnLevelChanged -= HandleLevelChanged;
        }
    }

    void HandleXPChanged(float value) { Refresh(); }
    void HandleLevelChanged(int value) { Refresh(); }

    public void Refresh()
    {
        if (playerData == null) return;

        if (levelText != null) levelText.text = playerData.PlayerLevel.ToString();
        if (levelSlider != null) levelSlider.value = playerData.LevelProgress;
        if (xpText != null) xpText.text = Mathf.FloorToInt(playerData.PlayerXP) + "/" + Mathf.FloorToInt(playerData.XPForNextLevel);
    }
}
