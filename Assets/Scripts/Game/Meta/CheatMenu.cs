using UnityEngine;
using UnityEngine.InputSystem;
using ZPackage;

/// <summary>
/// Cheats for testing: + next level, - previous level, M adds coins, * completes the level.
/// Creates itself, in the Editor and development builds only.
/// </summary>
public class CheatMenu : MonoBehaviour
{
    const int TapsToOpen = 10;
    const float TapSequenceTimeout = 5f;

    bool open;
    int cornerTapCount;
    float lastCornerTapTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (Debug.isDebugBuild) DontDestroyOnLoad(new GameObject("Cheat Menu", typeof(CheatMenu)));
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys != null)
        {
            bool shift = keys.shiftKey.isPressed;

            if (keys.f1Key.wasPressedThisFrame) open = !open;
            if (keys.numpadPlusKey.wasPressedThisFrame || keys.equalsKey.wasPressedThisFrame) ChangeLevel(1);
            else if (keys.numpadMinusKey.wasPressedThisFrame || keys.minusKey.wasPressedThisFrame) ChangeLevel(-1);
            else if (keys.numpadMultiplyKey.wasPressedThisFrame || (shift && keys.digit8Key.wasPressedThisFrame)) CompleteLevel();
            if (keys.mKey.wasPressedThisFrame) AddCoins();
        }

        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (touch.press.wasPressedThisFrame) RegisterCornerTap(touch.position.ReadValue());
            }
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            RegisterCornerTap(Mouse.current.position.ReadValue());
        }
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

    static void AddCoins()
    {
        PlayerProfile.AddCoins(1000);
    }

    /// <summary>Wins the current run, with the usual win screen and reward. Does nothing on the menu or while paused.</summary>
    public static void CompleteLevel()
    {
        var game = FindFirstObjectByType<GameManager>();
        if (game && game.State == GameState.Playing && Time.timeScale > 0) game.LevelComplete(game, 0);
    }

    void RegisterCornerTap(Vector2 position)
    {
        if (position.x < Screen.width * 0.8f || position.y < Screen.height * 0.8f) return;

        if (Time.unscaledTime - lastCornerTapTime > TapSequenceTimeout) cornerTapCount = 0;
        lastCornerTapTime = Time.unscaledTime;

        if (++cornerTapCount >= TapsToOpen)
        {
            open = true;
            cornerTapCount = 0;
        }
    }

    void OnGUI()
    {
        float scale = Screen.height / 1000f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        if (cornerTapCount > 0)
        {
            var progressStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleRight
            };
            GUI.Label(new Rect(Screen.width / scale - 120, 12, 104, 32), $"{cornerTapCount}/{TapsToOpen}", progressStyle);
        }
        if (!open) return;

        var boxStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 24,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(16, 16, 12, 12)
        };
        GUI.Box(new Rect(16, 100, 300, 240), "CHEATS", boxStyle);
        if (GUI.Button(new Rect(32, 150, 268, 42), "+   NEXT LEVEL")) ChangeLevel(1);
        if (GUI.Button(new Rect(32, 198, 268, 42), "-   PREVIOUS LEVEL")) ChangeLevel(-1);
        if (GUI.Button(new Rect(32, 246, 268, 42), "M   +1000 COINS")) AddCoins();
        if (GUI.Button(new Rect(32, 294, 268, 34), "CLOSE")) open = false;
    }
}
