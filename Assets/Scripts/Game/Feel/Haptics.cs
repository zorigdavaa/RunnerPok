using UnityEngine;
using ZPackage;

/// <summary>Short taps on Android. iOS only offers one long buzz without a plugin, which is too much for a hit, so it stays still.</summary>
public static class Haptics
{
    public static void Play(long milliseconds)
    {
        if (SoundManager.Instance && SoundManager.Instance.IsMuted()) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try { Vibration.Vibrate(milliseconds); }
        catch (System.Exception e) { Debug.LogWarning("No vibration: " + e.Message); }
#endif
    }
}
