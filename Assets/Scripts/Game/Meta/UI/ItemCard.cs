using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One item: in the collection, or worn in a gear slot.</summary>
public class ItemCard : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] Image icon;
    [SerializeField] Image back;
    [SerializeField] TextMeshProUGUI title;
    [SerializeField] TextMeshProUGUI levelLabel;
    [SerializeField] GameObject equippedMark;
    [SerializeField] GameObject priceRow;
    [SerializeField] TextMeshProUGUI priceLabel;
    [SerializeField] GameObject emptyHint;

    public event Action<ItemData> Clicked;
    ItemData item;

    void Awake() => button.onClick.AddListener(() => { if (item) Clicked?.Invoke(item); });

    public void Set(ItemData data) { item = data; Refresh(); }

    public void Refresh()
    {
        icon.enabled = item;
        button.interactable = item;
        if (emptyHint) emptyHint.SetActive(!item);
        back.color = item ? ColorOf(item.rarity) : new Color(1, 1, 1, 0.35f);
        bool owned = item && PlayerProfile.Owns(item);
        levelLabel.transform.parent.gameObject.SetActive(owned);
        if (owned) levelLabel.text = "LV " + PlayerProfile.LevelOf(item);
        if (equippedMark) equippedMark.SetActive(owned && PlayerProfile.IsEquipped(item));
        if (priceRow) priceRow.SetActive(item && !owned);
        if (!item) return;
        icon.sprite = item.Icon;
        icon.color = owned ? Color.white : new Color(1, 1, 1, 0.55f);
        if (title) title.text = item.displayName.ToUpper();
        if (priceLabel) priceLabel.text = item.Price.ToString("N0");
    }

    public static Color ColorOf(Rarity rarity) => rarity switch
    {
        Rarity.Rare => new Color32(0x5F, 0xB8, 0xF2, 255),
        Rarity.Epic => new Color32(0xA8, 0x86, 0xF0, 255),
        _ => new Color32(0x9F, 0xD9, 0x8A, 255)
    };
}
