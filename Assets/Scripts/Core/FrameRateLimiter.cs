using UnityEngine;

public static class FrameRateLimiter
{
    private const int TargetMaxFps = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyFrameRateLimit()
    {
        // Wajib 0 (Don't Sync) agar Application.targetFrameRate tidak ditimpa oleh refresh rate monitor
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetMaxFps;
    }
}