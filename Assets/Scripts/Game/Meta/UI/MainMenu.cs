using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZPackage;

/// <summary>The menu before a run: home, items, upgrades and shop, with a tab bar at the bottom.</summary>
public class MainMenu : MonoBehaviour
{
    public enum Page { Shop, Home, Upgrades, Items }

    [Serializable]
    public class Tab
    {
        public Page page;
        public GameObject content;
        public Button button;
        public GameObject selected;
        public RectTransform icon;
        public GameObject badge;
    }

    [SerializeField] List<Tab> tabs;
    [SerializeField] TextMeshProUGUI levelNumber;
    [SerializeField] TextMeshProUGUI levelName;
    [SerializeField] TextMeshProUGUI hordeBest;

    /// <summary>Page to open when the scene loads next, for example from the lose screen.</summary>
    public static Page NextPage = Page.Home;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => NextPage = Page.Home;

    void Awake()
    {
        HordeMode.BackInMenu();
        foreach (var tab in tabs)
        {
            var page = tab.page;
            tab.button.onClick.AddListener(() => Show(page));
        }
    }

    void Start()
    {
        PlayerProfile.Changed += Refresh;
        GameManager.Instance.StateChanged += OnState;
        StoreService.Granted += OnGranted;
        Show(NextPage);
        NextPage = Page.Home;
        Refresh();
        if (HordeMode.StartAgain)
        {
            HordeMode.StartAgain = false;
            StartCoroutine(BeginHorde());
        }
    }

    System.Collections.IEnumerator BeginHorde()
    {
        yield return new WaitUntil(() => LevelSpawner.Instance.IsLevelReady && LevelSpawner.Instance.LastInstLvl.SpawnedTiles.Count > 0);
        HordeMode.Begin();
    }

    void OnState(object sender, GameState state) => Refresh();

    void OnDestroy()
    {
        PlayerProfile.Changed -= Refresh;
        StoreService.Granted -= OnGranted;
    }

    public void Show(Page page)
    {
        foreach (var tab in tabs)
        {
            bool open = tab.page == page;
            tab.content.SetActive(open);
            tab.selected.SetActive(open);
            tab.icon.anchoredPosition = new Vector2(0, open ? 34 : 14);
            tab.icon.localScale = Vector3.one * (open ? 1.22f : 1f);
        }
    }

    public void Play()
    {
        Analytics.Design("run", "play");
        GameManager.Instance.PlayGame();
    }

    public void PlayHorde() => HordeMode.Begin();

    void Refresh()
    {
        if (hordeBest) hordeBest.text = HordeMode.BestKills > 0 ? "BEST " + HordeMode.BestKills.ToString("N0") + " KILLS" : "SURVIVE THE CROWD";
        int level = GameManager.Instance.Level;
        levelNumber.text = "LEVEL " + level;
        var levels = LevelSpawner.Instance.Levels;
        // "Level 2 Palm Lagoon" is shown as "Palm Lagoon"
        string title = level <= levels.Count
            ? System.Text.RegularExpressions.Regex.Replace(levels[level - 1].name, @"^Level\s*\d+\s*", "")
            : LevelGenerator.TitleOf(LevelSpawner.Instance.Book, level, levels.Count);
        levelName.text = title.ToUpper();

        var catalog = GameCatalog.Instance;
        SetBadge(Page.Upgrades, catalog.upgrades.Exists(x => PlayerProfile.CanUpgrade(x) && PlayerProfile.Coins >= x.CostAt(PlayerProfile.LevelOf(x))));
        SetBadge(Page.Items, catalog.items.Exists(x => PlayerProfile.Owns(x)
            ? PlayerProfile.CanUpgrade(x) && PlayerProfile.Coins >= x.UpgradeCostAt(PlayerProfile.LevelOf(x))
            : PlayerProfile.Coins >= x.Price));
    }

    void SetBadge(Page page, bool on)
    {
        var badge = tabs.Find(x => x.page == page)?.badge;
        if (badge) badge.SetActive(on);
    }

    void OnGranted(ShopOffer offer)
    {
        Toast.Show(offer.item || offer.removesAds ? offer.title + " is yours!" : "+" + offer.coins.ToString("N0") + " coins");
        MenuSound.Reward();
    }
}
