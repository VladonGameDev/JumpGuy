using TMPro;
using UnityEngine;

public class DevStatsHUD : MonoBehaviour
{
    public TextMeshProUGUI fpsText;
    public TextMeshProUGUI speedText;
    public TextMeshProUGUI phaseText;
    public float fpsUpdateInterval = 0.5f;

    private PlayerDataManager playerData;
    private RunProgressionManager progressionManager;

    private float accum;
    private int frames;
    private float timeLeft;

    void Awake()
    {
        playerData = FindObjectOfType<PlayerDataManager>();
        progressionManager = FindObjectOfType<RunProgressionManager>();

        if (fpsText == null) fpsText = UITools.FindText(transform, "FPS text");
        if (speedText == null) speedText = UITools.FindText(transform, "Speed index text");
        if (phaseText == null) phaseText = UITools.FindText(transform, "Phase Text");

        timeLeft = fpsUpdateInterval;
    }

    void OnEnable()
    {
        if (playerData != null) playerData.OnDevModeChanged += HandleDevModeChanged;
    }

    void OnDisable()
    {
        if (playerData != null) playerData.OnDevModeChanged -= HandleDevModeChanged;
    }

    void HandleDevModeChanged(bool value) { }

    void Update()
    {
        if (!IsVisible()) return;

        UpdateFps();
        UpdateProgression();
    }

    bool IsVisible()
    {
        if (playerData != null && !playerData.DevMode) return false;
        if (progressionManager != null && !progressionManager.IsRunning) return false;

        return true;
    }

    void UpdateFps()
    {
        if (fpsText == null) return;

        timeLeft -= Time.unscaledDeltaTime;
        accum += Time.unscaledDeltaTime > 0f ? 1f / Time.unscaledDeltaTime : 0f;
        frames++;

        if (timeLeft > 0f) return;

        float fps = frames > 0 ? accum / frames : 0f;
        fpsText.text = "FPS: " + fps.ToString("F1");

        timeLeft = fpsUpdateInterval;
        accum = 0f;
        frames = 0;
    }

    void UpdateProgression()
    {
        if (progressionManager == null) return;

        if (speedText != null) speedText.text = "Speed: " + progressionManager.CurrentSpeedIndex.ToString("0.000");
        if (phaseText != null) phaseText.text = "Phase: " + (progressionManager.CurrentPhaseIndex + 1);
    }
}
