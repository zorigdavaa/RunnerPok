using System;
using System.Collections.Generic;
using UnityEngine;

public enum MissionKind { DefeatEnemies, CollectCoins, BossWithoutReviving, WinLevels, HordeKills, HordeWave, MegaBlasts }

/// <summary>The daily gifts and the missions to choose from. Lives in Resources.</summary>
[CreateAssetMenu(menuName = "SkyRuins/Daily Settings")]
public class DailySettings : ScriptableObject
{
    [Serializable]
    public class Mission
    {
        [Tooltip("{0} is the goal.")]
        public string title;
        public MissionKind kind;
        public int goal = 1;
        public int coins = 75;
        public Sprite icon;
        public Color color = Color.white;

        public string Id => kind + ":" + goal;
        public string Title => string.Format(title, goal.ToString("N0"));
    }

    /// <summary>One of the day's missions. Its choices take turns from day to day.</summary>
    [Serializable]
    public class Slot { public List<Mission> choices = new List<Mission>(); }

    [Tooltip("Coins for each day of the track. After the last day it starts over.")]
    public int[] gifts = { 50, 75, 100, 125, 150, 200, 500 };
    public List<Slot> slots = new List<Slot>();

    static DailySettings loaded;
    public static DailySettings Instance
    {
        get
        {
            if (!loaded) loaded = Resources.Load<DailySettings>("DailySettings");
            return loaded;
        }
    }

    public Mission MissionOn(int day, int slot)
    {
        var choices = slots[slot].choices;
        return choices[(day + slot) % choices.Count];
    }
}
