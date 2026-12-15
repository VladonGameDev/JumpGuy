using UnityEngine;

// Unity на мобильных платформах игнорирует QualitySettings.vSyncCount и
// принимает решение о частоте кадров только по Application.targetFrameRate.
// При targetFrameRate = -1 (значение по умолчанию) Android/iOS рендерят
// ровно 30 fps для экономии батареи — отсюда лок 30 в билде.
//
// Ставим частоту равной реальной герцовке экрана. Значение выставляется
// до загрузки первой сцены, чтобы лимит не успел примениться.
public static class FrameRateBootstrap
{
    private const int FallbackRefreshRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyDisplayRefreshRate()
    {
        int refreshRate = GetDisplayRefreshRate();

        // vSyncCount = 0 обязателен: при vSyncCount != 0 targetFrameRate
        // игнорируется (актуально для десктопа и веба).
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = refreshRate;
    }

    private static int GetDisplayRefreshRate()
    {
        double rate = Screen.currentResolution.refreshRateRatio.value;

        // На части устройств и в редакторе значение может прийти нулевым
        // или невалидным — тогда используем безопасный дефолт.
        if (rate <= 0d || double.IsNaN(rate) || double.IsInfinity(rate))
            return FallbackRefreshRate;

        return Mathf.Max(1, Mathf.RoundToInt((float)rate));
    }
}
