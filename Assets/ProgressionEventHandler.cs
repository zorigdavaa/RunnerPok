// using System;
// using System.Collections;
using UnityEngine;
using ZPackage;
// using ZKitSDK;
// #if ZKIT
// using GameAnalyticsSDK;
// #endif

/// <summary>
/// Sends the level progression events through TinySauce (Voodoo), which passes them on to GameAnalytics: started when a
/// level loads, finished when it is won, lost or left mid-run. TinySauce queues events until it is ready.
/// The ZKit events are commented out: they go to the same GameAnalytics, so every level would be counted twice.
/// </summary>
public class ProgressionEventHandler : MonoBehaviour
{
    GameManager gm;
    bool ended;   // a level is won or lost once; the scene (and this) is new for every run
    bool playing; // the run has begun (not just the menu)
    int playedLevel;

    // Awake, not Start: GameManager raises Starting in its own Start, which may run before this one's.
    void Awake()
    {
        gm = GameManager.Instance;
        gm.StateChanged += OnGameStateChange;
    }

    void OnDestroy()
    {
        if (gm != null) gm.StateChanged -= OnGameStateChange;
        // Left mid-run (Home in the pause menu reloads the scene): TinySauce wants a finish for that too.
        if (playing && !ended) TinySauce.OnGameFinished(false, gm.Score, playedLevel);
    }

    void OnApplicationQuit() => ended = true;   // closing the app is not a finished level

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
            case GameState.Starting:
                // Send("start", level, () => ZKit.NotifyLevelStarted(level));   // sends level zero too, once
                TinySauce.OnGameStarted(level);
                break;
            case GameState.Playing:
                playing = true;
                playedLevel = level;
                break;
            case GameState.LevelCompleted:
                // Send("complete", level, () => ZKit.NotifyLevelCompleted(level, null));
                TinySauce.OnGameFinished(true, gm.Score, level);
                break;
            case GameState.GameOver:
                // Send("fail", level, () => ZKit.NotifyLevelFailed(level, null));
                TinySauce.OnGameFinished(false, gm.Score, level);
                break;
        }
    }

    // void Send(string what, int level, Action send)
    // {
// #if UNITY_EDITOR
    //     if (Analytics.logInEditor) Debug.Log($"[GA] progression {what} level_{level:000}");
// #endif
    //     if (Ready) send();
    //     else StartCoroutine(SendWhenReady(send));
    // }

    // IEnumerator SendWhenReady(Action send)
    // {
    //     while (!Ready) yield return null;
    //     send();
    // }

    // // On iOS GameAnalytics starts only after the tracking prompt is answered, and Preload stops waiting after 8 s:
    // // an event sent before that is lost, so it waits. ZKit not started at all (Play in Main) = nothing to wait for.
    // static bool Ready
    // {
    //     get
    //     {
// #if ZKIT
    //         return !ZKit.IsInitialized() || GameAnalytics.Initialized;
// #else
    //         return true;
// #endif
    //     }
    // }
}
