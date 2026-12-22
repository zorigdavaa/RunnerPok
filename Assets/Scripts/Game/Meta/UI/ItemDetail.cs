using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The sheet for one item: what it does, buy or wear it, and upgrade it.</summary>
public class ItemDetail : MonoBehaviour
{
    [SerializeField] RectTransform panel;
    [SerializeField] Image icon;
    [SerializeField] Image iconBack;
    [SerializeField] TextMeshProUGUI title;
    [SerializeField] TextMeshProUGUI kind;
    [SerializeField] TextMeshProUGUI description;
    [SerializeField] TextMeshProUGUI stats;
    [SerializeField] PriceTag mainButton;
    [SerializeField] PriceTag upgradeButton;
    ItemData item;

    void Awake()
    {
        mainButton.button.onClick.AddListener(MainAction);
        upgradeButton.button.onClick.AddListener(Upgrade);
    }

    void OnEnable() => PlayerProfile.Changed += Refresh;
    void OnDisable() => PlayerProfile.Changed -= Refresh;

    public void Show(ItemData data)
    {
        item = data;
        gameObject.SetActive(true);
        Refresh();
    }

    public void Hide() => gameObject.SetActive(false);

    void Refresh()
    {
        if (!item) return;
        bool owned = PlayerProfile.Owns(item);
        int level = PlayerProfile.LevelOf(item);
        bool more = item.IsUpgradeAble(level);
        icon.sprite = item.Icon;
        iconBack.color = ItemCard.ColorOf(item.rarity);
        title.text = item.displayName.ToUpper();
        kind.text = (item.rarity + " " + SlotName(item.Where) + (owned ? "  -  LEVEL " + level + "/" + item.MaxLevel : "")).ToUpper();
        description.text = item.Desc;
        stats.text = Stats(level, owned && more);

        if (!owned) mainButton.ShowPrice(item.Price);
        else if (!PlayerProfile.IsEquipped(item)) mainButton.ShowText("EQUIP", true);
        else mainButton.ShowText(item.Where == WhereSlot.Hand ? "EQUIPPED" : "TAKE OFF", item.Where != WhereSlot.Hand);

        // The upgrade button only exists for owned items; the sheet closes up around the rest.
        upgradeButton.gameObject.SetActive(owned);
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, owned ? 1080 : 914);
        ((RectTransform)mainButton.transform).anchoredPosition = new Vector2(0, owned ? 214 : 48);
        if (more) upgradeButton.ShowPrice(item.UpgradeCostAt(level), "UPGRADE  ");
        else upgradeButton.ShowText("MAX LEVEL", false);
    }

    string Stats(int level, bool showNext)
    {
        var text = new StringBuilder();
        void Line(string name, float now, float next, string unit)
        {
            if (now == 0 && next == 0) return;
            text.Append(name).Append("   <b>").Append(now.ToString("0.#")).Append(unit).Append("</b>");
            if (showNext && next != now) text.Append("  <color=#2FA36B>> ").Append(next.ToString("0.#")).Append(unit).Append("</color>");
            text.Append('\n');
        }
        int after = Mathf.Min(level + 1, item.MaxLevel);
        bool attacks = item.Where == WhereSlot.Hand || item.Where == WhereSlot.OtherHand || item.Where == WhereSlot.Head;
        if (attacks) Line("DAMAGE", item.BaseDamage + item.AddDamage[level - 1], item.BaseDamage + item.AddDamage[after - 1], "");
        Line("HEALTH", item.BonusAt(StatKind.MaxHealth, level), item.BonusAt(StatKind.MaxHealth, after), "");
        Line("ARMOR", item.BonusAt(StatKind.Armor, level), item.BonusAt(StatKind.Armor, after), "");
        Line("COINS", item.BonusAt(StatKind.CoinValue, level), item.BonusAt(StatKind.CoinValue, after), "%");
        Line("POWER-UP TIME", item.BonusAt(StatKind.PowerTime, level), item.BonusAt(StatKind.PowerTime, after), "%");
        return text.ToString().TrimEnd();
    }

    static string SlotName(WhereSlot slot) => slot switch
    {
        WhereSlot.Hand => "weapon",
        WhereSlot.OtherHand => "off-hand",
        WhereSlot.Head => "companion",
        WhereSlot.Chest => "armor",
        WhereSlot.Foot => "boots",
        WhereSlot.Necklace => "charm",
        _ => "item"
    };

    void MainAction()
    {
        if (!PlayerProfile.Owns(item))
        {
            if (PlayerProfile.TryBuy(item)) MenuSound.Reward();
            else Toast.Show("Not enough coins");
        }
        else if (PlayerProfile.IsEquipped(item)) PlayerProfile.Unequip(item);
        else PlayerProfile.Equip(item);
    }

    void Upgrade()
    {
        if (PlayerProfile.TryUpgrade(item)) MenuSound.Reward();
        else Toast.Show("Not enough coins");
    }
}
