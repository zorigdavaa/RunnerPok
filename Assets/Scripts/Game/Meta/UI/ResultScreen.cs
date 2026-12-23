using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZPackage;

/// <summary>Shown when a run ends. Counts the coins picked up and, on a win, pays the level bonus.</summary>
public class ResultScreen : MonoBehaviour
{
    [SerializeField] bool won;
    [SerializeField] TextMeshProUGUI levelLabel, collectedLabel, bonusLabel, totalLabel;
    [SerializeField] Button upgradeButton;
    static int coinsAtStart;
    int bonus;
    float shown;

    /// <summary>Called when a run begins.</summary>
    public static void BeginRun() => coinsAtStart = PlayerProfile.Coins;

    void Awake()
    {
        if (upgradeButton) upgradeButton.onClick.AddListener(() =>
        {
            MainMenu.NextPage = MainMenu.Page.Upgrades;
            GameManager.Instance.RestartGame();
        });
    }

    void OnEnable()
    {
        int level = GameManager.Instance.Level;
        bonus = won ? GameCatalog.Instance.LevelReward(level) : 0;
        if (won)
        {
            PlayerProfile.AddCoins(bonus);
            MenuSound.Win();
        }
        levelLabel.text = "LEVEL " + level;
        if (bonusLabel) bonusLabel.text = "+" + bonus;
        shown = 0;
    }

    void Update()
    {
        // The last coins are still flying to the counter when this opens, so keep counting.
        int earned = Mathf.Max(0, PlayerProfile.Coins - coinsAtStart);
        if (shown < earned) MenuSound.Count(shown / earned);
        shown = Mathf.MoveTowards(shown, earned, Mathf.Max(30, earned) * 1.4f * Time.unscaledDeltaTime);
        collectedLabel.text = "+" + Mathf.Max(0, earned - bonus);
        totalLabel.text = "+" + Mathf.RoundToInt(shown);
    }
}
