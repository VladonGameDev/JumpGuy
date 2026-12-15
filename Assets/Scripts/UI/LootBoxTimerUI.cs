using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LootBoxTimerUI : MonoBehaviour
{
    public string prefsKey = "LootBox_Free_NextUtc";
    public float cooldownHours = 12f;
    public TextMeshProUGUI timerText;
    public Image chestImage;
    public Sprite chestSprite;
    public Button button;

    private long nextReadyUtcTicks;
    private bool subscribed;

    public bool IsReady
    {
        get { return nextReadyUtcTicks <= 0L || DateTime.UtcNow.Ticks >= nextReadyUtcTicks; }
    }

    public float RemainingSeconds
    {
        get
        {
            if (nextReadyUtcTicks <= 0L) return 0f;

            double remaining = new DateTime(nextReadyUtcTicks, DateTimeKind.Utc).Subtract(DateTime.UtcNow).TotalSeconds;
            return remaining > 0d ? (float)remaining : 0f;
        }
    }

    void Awake()
    {
        if (timerText == null) timerText = UITools.FindText(transform, "Text Timer (TMP)");
        if (chestImage == null) chestImage = UITools.FindImage(transform, "Bg");
        if (chestSprite != null && chestImage != null) chestImage.sprite = chestSprite;
        if (button == null) button = GetComponent<Button>();

        Load();
    }

    void OnEnable()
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
        if (subscribed || button == null) return;

        button.onClick.AddListener(HandleClick);
        subscribed = true;
    }

    void Unsubscribe()
    {
        if (!subscribed || button == null) return;

        button.onClick.RemoveListener(HandleClick);
        subscribed = false;
    }

    void Update()
    {
        Refresh();
    }

    void HandleClick()
    {
        if (!IsReady) return;

        nextReadyUtcTicks = DateTime.UtcNow.AddHours(cooldownHours).Ticks;
        Save();
        Refresh();
    }

    void Refresh()
    {
        if (timerText == null) return;

        if (IsReady)
        {
            timerText.text = "READY";
            return;
        }

        TimeSpan span = TimeSpan.FromSeconds(RemainingSeconds);
        timerText.text = string.Format("{0:00}:{1:00}:{2:00}", (int)span.TotalHours, span.Minutes, span.Seconds);
    }

    void Load()
    {
        long ticks = 0L;
        long.TryParse(PlayerPrefs.GetString(prefsKey, "0"), out ticks);
        nextReadyUtcTicks = ticks;
    }

    void Save()
    {
        PlayerPrefs.SetString(prefsKey, nextReadyUtcTicks.ToString());
        PlayerPrefs.Save();
    }
}
