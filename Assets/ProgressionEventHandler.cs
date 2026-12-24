using System;
using System.Collections;
using UnityEngine;
using ZPackage;
using ZKitSDK;
#if ZKIT
using GameAnalyticsSDK;
#endif

/// <summary>
/// Sends the level progression events (GameAnalytics, through ZKit): Start when a level loads, Complete when it is won,
/// Fail on game over. All three use the same id ("level_003") with no reason: GameAnalytics takes a reason as a second
/// progression part, so "level_003:default" would be another level than the one that was started.
/// </summary>
public class ProgressionEventHandler : MonoBehaviour
{
    GameManager gm;
    bool ended;   // a level is won or lost once; the scene (and this) is new for every run

    // Awake, not Start: GameManager raises Starting in its own Start, which may run before this one's.
    void Awake()
    {
        gm = GameManager.Instance;
        gm.StateChanged += OnGameStateChange;
    }

    void OnDestroy()
    {
        if (gm != null) gm.StateChanged -= OnGameStateChange;
    }

    void OnGameStateChange(object sender, GameState state)
    {
        if (HordeMode.Active) return;   // not a level: it sends its own events
        int level = gm.Level;   // read now: completing a level raises it right after this
        if (state is GameState.LevelCompleted or GameState.GameOver)
        {
            if (ended) return;
            ended = true;
        }
        switch (state)
        {
            case GameState.Starting: Send("start", level, () => ZKit.NotifyLevelStarted(level)); break;   // sends level zero too, once
            case GameState.LevelCompleted: Send("complete", level, () => ZKit.NotifyLevelCompleted(level, null)); break;
            case GameState.GameOver: Send("fail", level, () => ZKit.NotifyLevelFailed(level, null)); break;
        }
    }

    void Send(string what, int level, Action send)
    {
#if UNITY_EDITOR
        if (Analytics.logInEditor) Debug.Log($"[GA] progression {what} level_{level:000}");
#endif
        if (Ready) send();
        else StartCoroutine(SendWhenReady(send));
    }

    IEnumerator SendWhenReady(Action send)
    {
        while (!Ready) yield return null;
        send();
    }

    // On iOS GameAnalytics starts only after the tracking prompt is answered, and Preload stops waiting after 8 s:
    // an event sent before that is lost, so it waits. ZKit not started at all (Play in Main) = nothing to wait for.
    static bool Ready
    {
        get
        {
#if ZKIT
            return !ZKit.IsInitialized() || GameAnalytics.Initialized;
#else
            return true;
#endif
        }
    }
}
