using System;
using System.Collections.Generic;
using UnityEngine;

public enum StatKind { MaxHealth, Damage, AttackSpeed, Armor, CoinValue, PowerTime }

/// <summary>A permanent player upgrade, bought level by level with coins.</summary>
[Serializable]
public class UpgradeDef
{
    public string id;
    public string title;
    [Tooltip("{0} is the total bonus at the shown level.")]
    public string effect = "+{0}";
    public StatKind stat;
    public Sprite icon;
    public Color color = Color.white;
    public float perLevel = 1;
    public int maxLevel = 10;
    public int baseCost = 60;
    public float costGrowth = 1.35f;

    public int CostAt(int level) => Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, level) / 5f) * 5;
}

/// <summary>Something sold for real money. The product id must exist in the stores.</summary>
[Serializable]
public class ShopOffer
{
    public string productId;
    public string title;
    public string subtitle;
    public Sprite icon;
    public int coins;
    public ItemData item;
    public bool removesAds;
    [Tooltip("Can be bought once and is restored on a new device. Coin packs leave this off.")]
    public bool oneTime;
    [Tooltip("Shown in the editor only. On a device the price comes from the store.")]
    public string editorPrice = "$0.99";
    public string ribbon;
}

/// <summary>Everything the menus sell. Lives in Resources, because purchases can arrive before any scene has loaded.</summary>
[CreateAssetMenu(fileName = "GameCatalog", menuName = "Inventory/GameCatalog")]
public class GameCatalog : ScriptableObject
{
    public List<ItemData> items = new List<ItemData>();
    public List<UpgradeDef> upgrades = new List<UpgradeDef>();
    public List<ShopOffer> offers = new List<ShopOffer>();
    [Header("Level rewards")]
    public int levelBonus = 50;
    public int levelBonusPerLevel = 10;

    static GameCatalog loaded;
    public static GameCatalog Instance
    {
        get
        {
            if (!loaded) loaded = Resources.Load<GameCatalog>("GameCatalog");
            return loaded;
        }
    }

    public ItemData FindItem(string id) => string.IsNullOrEmpty(id) ? null : items.Find(x => x && x.name == id);
    public ShopOffer FindOffer(string productId) => offers.Find(x => x.productId == productId);
    public int LevelReward(int level) => levelBonus + levelBonusPerLevel * level;
}
