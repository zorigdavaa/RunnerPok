using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

public class BaseItemData : ScriptableObject
{
    public GameObject pf;
    public string itemName;
    [Header("Menu and economy")]
    public string displayName;
    public Rarity rarity;
    public bool ownedFromStart;
    public int Price = 100;
    public int UpgradeCost = 50;
    public float UpgradeGrowth = 1.5f;
    [Header("Item")]
    public Sprite Icon;
    public WhereSlot Where;
    [TextArea] public string Desc;
    [TextArea] public string Info;
    public ElementType Element = ElementType.Normal;
    public int BaseDamage;
    public float BaseSpeed = 1;
    public float BaseRange = 1;//calculated in second
    public List<int> AddDamage;
    public List<int> AddSpeed;
    public List<float> AddArmor;
    public List<float> AddHealth;
    [Tooltip("Percent more coins, per level.")]
    public List<float> AddCoin;
    [Tooltip("Percent longer power-ups, per level.")]
    public List<float> AddPowerTime;

    public int MaxLevel => AddDamage.Count;
    public int UpgradeCostAt(int level) => Mathf.RoundToInt(UpgradeCost * Mathf.Pow(UpgradeGrowth, level - 1) / 5f) * 5;

    /// <summary>What wearing this adds to a stat. A weapon's damage is its own and is not listed here.</summary>
    public float BonusAt(StatKind stat, int level)
    {
        var values = stat switch
        {
            StatKind.MaxHealth => AddHealth,
            StatKind.Armor => AddArmor,
            StatKind.CoinValue => AddCoin,
            StatKind.PowerTime => AddPowerTime,
            _ => null
        };
        return values != null && level >= 1 && level <= values.Count ? values[level - 1] : 0;
    }

    public virtual bool IsUpgradeAble(int level)
    {
        return level < 10;
    }
    public string GetDescription()
    {
        string description = Desc;

        // Replace placeholders dynamically
        // description = Convert(description);


        return description;
    }
}

public enum Rarity { Common, Rare, Epic }
