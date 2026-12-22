using System;
using System.Collections.Generic;
using UnityEngine;
using ZPackage;

/// <summary>What the player owns: coins, items, upgrades and purchases. Every change is saved at once.</summary>
public static class PlayerProfile
{
    [Serializable] class Entry { public string id; public int level; }
    [Serializable]
    class SaveData
    {
        public List<Entry> items = new List<Entry>();
        public List<Entry> upgrades = new List<Entry>();
        public List<string> equipped = new List<string>();
        public List<string> products = new List<string>();
        public List<string> transactions = new List<string>();
    }

    const string ProfileKey = "playerProfile", CoinKey = "coin", OldItemsKey = "equipedData";
    const int StartCoins = 5, RememberedTransactions = 100;

    static SaveData data;
    static float coinFraction;

    /// <summary>Coins, items or upgrades changed.</summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { data = null; Changed = null; coinFraction = 0; }

    static SaveData Data => data ??= Load();

    static SaveData Load()
    {
        var loaded = PlayerPrefs.HasKey(ProfileKey) ? JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(ProfileKey)) : null;
        if (loaded != null) return loaded;
        loaded = new SaveData();
        var catalog = GameCatalog.Instance;
        foreach (var item in catalog.items)
        {
            if (!item.ownedFromStart) continue;
            loaded.items.Add(new Entry { id = item.name, level = 1 });
            loaded.equipped.Add(item.name);
        }
        // Players of the earlier version keep what they were wearing.
        if (PlayerPrefs.HasKey(OldItemsKey))
        {
            foreach (var old in PlayerPrefZ.GetData(OldItemsKey, new SlotSave()).EquipDataNew)
            {
                var item = catalog.items.Find(x => x.itemName == old.dataName);
                if (!item || loaded.items.Exists(x => x.id == item.name)) continue;
                loaded.items.Add(new Entry { id = item.name, level = 1 });
                loaded.equipped.RemoveAll(x => catalog.FindItem(x) is ItemData worn && worn.Where == item.Where);
                loaded.equipped.Add(item.name);
            }
        }
        return loaded;
    }

    static void Save()
    {
        PlayerPrefs.SetString(ProfileKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    static void Commit()
    {
        Save();
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- coins
    public static int Coins => PlayerPrefs.GetInt(CoinKey, StartCoins);

    /// <summary>Only stores the number. Called by GameManager.Coin for every coin picked up.</summary>
    public static void StoreCoins(int value) => PlayerPrefs.SetInt(CoinKey, value);

    static void SetCoins(int value)
    {
        StoreCoins(value);
        var game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        if (game) game.Coin = value;
    }

    public static void AddCoins(int amount)
    {
        SetCoins(Coins + amount);
        Commit();
    }

    /// <summary>A coin picked up in a run, worth more with coin bonuses. Fractions carry over to the next coin.</summary>
    public static int ValueOfPickedCoin()
    {
        coinFraction += 1f + Bonus(StatKind.CoinValue) / 100f;
        int whole = Mathf.FloorToInt(coinFraction + 0.0001f);
        coinFraction -= whole;
        return whole;
    }

    static bool Spend(int amount)
    {
        if (amount < 0 || Coins < amount) return false;
        SetCoins(Coins - amount);
        return true;
    }

    // ---------------------------------------------------------------- items
    public static bool Owns(ItemData item) => item && Data.items.Exists(x => x.id == item.name);
    public static int LevelOf(ItemData item) => Data.items.Find(x => x.id == item.name)?.level ?? 1;
    public static bool IsEquipped(ItemData item) => item && Data.equipped.Contains(item.name);

    public static ItemData EquippedIn(WhereSlot slot)
    {
        foreach (var id in Data.equipped)
        {
            var item = GameCatalog.Instance.FindItem(id);
            if (item && item.Where == slot) return item;
        }
        return null;
    }

    public static bool TryBuy(ItemData item)
    {
        if (Owns(item) || !Spend(item.Price)) return false;
        GiveItem(item);
        Analytics.DesignValue(item.Price, "shop", "item_buy", item.name);
        return true;
    }

    /// <summary>Adds the item, and puts it on if its slot is empty.</summary>
    public static void GiveItem(ItemData item)
    {
        if (!Owns(item))
        {
            Data.items.Add(new Entry { id = item.name, level = 1 });
            if (!EquippedIn(item.Where)) Data.equipped.Add(item.name);
        }
        Commit();
    }

    public static void Equip(ItemData item)
    {
        if (!Owns(item)) return;
        Data.equipped.RemoveAll(x => !GameCatalog.Instance.FindItem(x) || GameCatalog.Instance.FindItem(x).Where == item.Where);
        Data.equipped.Add(item.name);
        Commit();
    }

    public static void Unequip(ItemData item)
    {
        Data.equipped.Remove(item.name);
        Commit();
    }

    public static bool CanUpgrade(ItemData item) => Owns(item) && item.IsUpgradeAble(LevelOf(item));

    public static bool TryUpgrade(ItemData item)
    {
        if (!CanUpgrade(item) || !Spend(item.UpgradeCostAt(LevelOf(item)))) return false;
        Data.items.Find(x => x.id == item.name).level++;
        Commit();
        Analytics.DesignValue(LevelOf(item), "shop", "item_upgrade", item.name);
        return true;
    }

    // ---------------------------------------------------------------- upgrades
    public static int LevelOf(UpgradeDef upgrade) => Data.upgrades.Find(x => x.id == upgrade.id)?.level ?? 0;
    public static bool CanUpgrade(UpgradeDef upgrade) => LevelOf(upgrade) < upgrade.maxLevel;

    public static bool TryUpgrade(UpgradeDef upgrade)
    {
        if (!CanUpgrade(upgrade) || !Spend(upgrade.CostAt(LevelOf(upgrade)))) return false;
        var entry = Data.upgrades.Find(x => x.id == upgrade.id);
        if (entry == null) Data.upgrades.Add(entry = new Entry { id = upgrade.id });
        entry.level++;
        Commit();
        Analytics.DesignValue(entry.level, "shop", "stat_upgrade", upgrade.id);
        return true;
    }

    /// <summary>Upgrades plus everything worn. Health and armor are points, the rest are percent.</summary>
    public static float Bonus(StatKind stat)
    {
        float total = 0;
        foreach (var upgrade in GameCatalog.Instance.upgrades)
            if (upgrade.stat == stat) total += upgrade.perLevel * LevelOf(upgrade);
        foreach (var id in Data.equipped)
        {
            var item = GameCatalog.Instance.FindItem(id);
            if (item) total += item.BonusAt(stat, LevelOf(item));
        }
        return total;
    }

    // ---------------------------------------------------------------- purchases
    public static bool HasProduct(string productId) => Data.products.Contains(productId);
    public static bool HasTransaction(string id) => !string.IsNullOrEmpty(id) && Data.transactions.Contains(id);

    /// <summary>Hands out a paid offer and saves the content and its receipt id together.</summary>
    public static void GrantOffer(ShopOffer offer, string transactionId)
    {
        if (offer.oneTime && !HasProduct(offer.productId)) Data.products.Add(offer.productId);
        if (!string.IsNullOrEmpty(transactionId))
        {
            Data.transactions.Add(transactionId);
            if (Data.transactions.Count > RememberedTransactions) Data.transactions.RemoveAt(0);
        }
        if (offer.item && !Owns(offer.item))
        {
            Data.items.Add(new Entry { id = offer.item.name, level = 1 });
            Data.equipped.RemoveAll(x => GameCatalog.Instance.FindItem(x) is ItemData worn && worn.Where == offer.item.Where);
            Data.equipped.Add(offer.item.name);
        }
        if (offer.coins > 0) SetCoins(Coins + offer.coins);
        Commit();
    }
}
