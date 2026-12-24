using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZPackage;

/// <summary>What the horde mode shows on top of the usual HUD, and its result screen.</summary>
public class HordeHud : MonoBehaviour
{
    [Header("While fighting")]
    [SerializeField] GameObject fight;
    [Tooltip("Parts of the usual HUD that mean nothing here.")]
    [SerializeField] GameObject[] hidden;
    [SerializeField] TextMeshProUGUI kills, wave, combo, banner, levelLabel;
    [SerializeField] RectTransform xpFill;
    [SerializeField] Image comboFill;
    [SerializeField] Button blast;
    [SerializeField] Image blastFill;
    [SerializeField] GameObject blastGlow;
    [SerializeField] TextMeshProUGUI blastLabel;
    [Header("Result")]
    [SerializeField] GameObject result;
    [SerializeField] TextMeshProUGUI resultKills, resultWave, resultCoins, resultBest;
    [SerializeField] Button again, upgrade, home;

    const float BannerSeconds = 1.5f;
    HordeMode mode;
    int coinsAtStart, shownKills = -1, shownWave = -1, shownCombo = -1, shownLevel = -1;
    float bannerAge = 99, killPop, comboPop, xpShown, count, endKills, endCoins;

    void Awake()
    {
        fight.SetActive(false);
        result.SetActive(false);
        blast.onClick.AddListener(() => { if (mode) mode.MegaBlast(); });
        again.onClick.AddListener(() => { HordeMode.StartAgain = true; Leave(MainMenu.Page.Home); });
        upgrade.onClick.AddListener(() => Leave(MainMenu.Page.Upgrades));
        home.onClick.AddListener(() => Leave(MainMenu.Page.Home));
    }

    static void Leave(MainMenu.Page page)
    {
        MainMenu.NextPage = page;
        GameManager.Instance.RestartGame();
    }

    void Update()
    {
        if (result.activeSelf) { CountUp(); return; }
        if (!mode)
        {
            if (!HordeMode.Current || !HordeMode.Current.Running) return;
            mode = HordeMode.Current;
            mode.Announced += Announce;
            coinsAtStart = PlayerProfile.Coins;
            foreach (GameObject part in hidden) part.SetActive(false);
            fight.SetActive(true);
            Announce("WAVE " + mode.Wave);
        }
        if (!mode.Running) { fight.SetActive(false); return; }

        float step = Time.unscaledDeltaTime;
        if (mode.Kills != shownKills) { shownKills = mode.Kills; kills.text = shownKills.ToString("N0"); killPop = 1; }
        killPop = Mathf.MoveTowards(killPop, 0, step * 6f);
        kills.transform.localScale = Vector3.one * (1 + 0.18f * killPop);
        if (mode.Wave != shownWave) { shownWave = mode.Wave; wave.text = "WAVE " + shownWave; }
        if (mode.PlayerLevel != shownLevel) { shownLevel = mode.PlayerLevel; levelLabel.text = "LV " + (shownLevel + 1); xpShown = 0; }
        xpShown = Mathf.Lerp(xpShown, mode.XpShare, 1 - Mathf.Exp(-10 * step));
        xpFill.anchorMax = new Vector2(Mathf.Max(0.02f, xpShown), 1);

        bool chain = mode.Combo >= 5;
        combo.gameObject.SetActive(chain);
        if (chain)
        {
            if (mode.Combo != shownCombo) { shownCombo = mode.Combo; combo.text = "x" + shownCombo; comboPop = 1; }
            comboPop = Mathf.MoveTowards(comboPop, 0, step * 7f);
            float big = 1 + Mathf.Min(mode.Combo, 100) * 0.005f;
            combo.transform.localScale = Vector3.one * (big * (1 + 0.25f * comboPop));
            combo.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.15f), mode.Combo / 60f);
            comboFill.fillAmount = mode.ComboShare;
        }

        bool ready = mode.BlastReady;
        blast.interactable = ready;
        blastFill.fillAmount = mode.ChargeShare;
        blastGlow.SetActive(ready);
        blastLabel.text = ready ? "BLAST!" : Mathf.FloorToInt(mode.ChargeShare * 100) + "%";

        bannerAge += step;
        bool showing = bannerAge < BannerSeconds;
        banner.gameObject.SetActive(showing);
        if (!showing) return;
        float t = bannerAge / BannerSeconds;
        banner.transform.localScale = Vector3.one * (t < 0.12f ? Mathf.Lerp(2.2f, 1f, t / 0.12f) : 1f);
        banner.alpha = Mathf.Clamp01((1 - t) * 4f) * Mathf.Clamp01(t * 12f);
    }

    void Announce(string text)
    {
        banner.text = text;
        bannerAge = 0;
    }

    public void ShowResult()
    {
        fight.SetActive(false);
        endKills = mode ? mode.Kills : 0;
        endCoins = Mathf.Max(0, PlayerProfile.Coins - coinsAtStart);
        resultWave.text = (mode ? mode.Wave : 1).ToString();
        resultBest.text = mode && mode.NewBest ? "NEW RECORD!" : "BEST " + HordeMode.BestKills.ToString("N0");
        count = 0;
        result.SetActive(true);
    }

    void CountUp()
    {
        if (count < 1) MenuSound.Count(count);
        count = Mathf.MoveTowards(count, 1, Time.unscaledDeltaTime / 1.1f);
        resultKills.text = Mathf.RoundToInt(endKills * count).ToString("N0");
        resultCoins.text = "+" + Mathf.RoundToInt(endCoins * count).ToString("N0");
    }
}
