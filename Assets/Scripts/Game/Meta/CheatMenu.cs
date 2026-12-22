using UnityEngine;
using UnityEngine.InputSystem;
using ZPackage;

/// <summary>
/// Keyboard cheats for testing: + next level, - previous level, * complete the level, F1 shows the list.
/// Creates itself, in the Editor and development builds only.
/// </summary>
public class CheatMenu : MonoBehaviour
{
    bool open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (Debug.isDebugBuild) DontDestroyOnLoad(new GameObject("Cheat Menu", typeof(CheatMenu)));
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null) return;
        bool shift = keys.shiftKey.isPressed;

        if (keys.f1Key.wasPressedThisFrame) open = !open;
        if (keys.numpadPlusKey.wasPressedThisFrame || keys.equalsKey.wasPressedThisFrame) ChangeLevel(1);
        else if (keys.numpadMinusKey.wasPressedThisFrame || keys.minusKey.wasPressedThisFrame) ChangeLevel(-1);
        else if (keys.numpadMultiplyKey.wasPressedThisFrame || (shift && keys.digit8Key.wasPressedThisFrame)) CompleteLevel();
    }

    /// <summary>Saves the new level number and reloads the game on it.</summary>
    public static void ChangeLevel(int step)
    {
        var game = FindFirstObjectByType<GameManager>();
        if (!game) return; // still on the loading scene
        game.Level = Mathf.Max(1, game.Level + step);
        Time.timeScale = 1;
        game.RestartGame();
    }

    /// <summary>Wins the current run, with the usual win screen and reward. Does nothing on the menu or while paused.</summary>
    public static void CompleteLevel()
    {
        var game = FindFirstObjectByType<GameManager>();
        if (game && game.State == GameState.Playing && Time.timeScale > 0) game.LevelComplete(game, 0);
    }

    void OnGUI()
    {
        if (!open) return;
        float scale = Screen.height / 1000f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        var style = new GUIStyle(GUI.skin.box) { fontSize = 24, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 16, 12, 12) };
        GUI.Box(new Rect(16, 160, 290, 160), "CHEATS\n+   next level\n-   previous level\n*   complete level", style);
    }
}
