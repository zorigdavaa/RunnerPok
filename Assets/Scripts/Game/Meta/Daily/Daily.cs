using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The daily gift and the daily missions. A new day starts at midnight on the player's clock.
/// The gift track waits for the player: a missed day costs nothing.
/// </summary>
public static class Daily
{
    [Serializable] class Goal { public string id = ""; public int progress; public bool claimed; }
    [Serializable]
    class SaveData
    {
        public int giftsTaken, giftDay, missionDay;
        public List<Goal> goals = new List<Goal>();
    }

    const string Key = "daily";
    const float SaveEvery = 5f;
    static readonly DateTime FirstDay = new DateTime(2020, 1, 1);

    static SaveData data;
    static bool unsaved;
    static float nextSave;

    /// <summary>What time it is. Replaced only to test other days.</summary>
    public static Func<DateTime> Now = () => DateTime.Now;

    /// <summary>A gift or mission changed.</summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        data = null;
        Changed = null;
        unsaved = false;
        nextSave = 0;
        Now = () => DateTime.Now;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Listen()
    {
        Animal.Died -= OnEnemyDied;
        Animal.Died += OnEnemyDied;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        Application.focusChanged -= OnFocus;
        Application.focusChanged += OnFocus;
        Application.quitting -= Flush;
        Application.quitting += Flush;
    }

    static DailySettings Settings => DailySettings.Instance;
    static int Today => (Now().Date - FirstDay).Days;

    /// <summary>Until the next gift and missions, like "5H 12M".</summary>
    public static string TimeLeft
    {
        get
        {
            var left = Now().Date.AddDays(1) - Now();
            return left.Hours > 0 ? left.Hours + "H " + left.Minutes + "M" : Mathf.Max(1, left.Minutes) + "M";
        }
    }

    // ---------------------------------------------------------------- save
    static SaveData Data
    {
        get
        {
            if (data == null)
            {
                data = PlayerPrefs.HasKey(Key) ? JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key)) : null;
                data ??= new SaveData();
            }
            StartDay();
            return data;
        }
    }

    static void StartDay()
    {
        int today = Today;
        // A day far ahead means the clock was wrong and has been put right. Without this the player would wait until that day.
        if (data.giftDay > today + 1) data.giftDay = today;
        bool newDay = today > data.missionDay || data.missionDay > today + 1;
        if (newDay) data.missionDay = today;
        int count = Settings.slots.Count;
        while (data.goals.Count < count) data.goals.Add(new Goal());
        for (int i = 0; i < count; i++)
        {
            string id = Settings.MissionOn(data.missionDay, i).Id;
            if (newDay || data.goals[i].id != id) data.goals[i] = new Goal { id = id };
        }
    }

    // Kills come many times a second, so progress is written now and then and whenever the run could end.
    static void Store()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
        unsaved = false;
        nextSave = Time.unscaledTime + SaveEvery;
    }

    static void Flush()
    {
        if (!unsaved) return;
        Store();
        PlayerPrefs.Save();
    }

    static void OnFocus(bool focused) { if (!focused) Flush(); }
    static void OnSceneUnloaded(Scene scene) => Flush();

    // ---------------------------------------------------------------- gift
    public static int GiftDays => Settings.gifts.Length;
    public static int GiftCoins(int day) => Settings.gifts[day];
    public static bool GiftReady => Today > Data.giftDay;

    /// <summary>Days of the current track already collected. After the last one the full track stays until the next day.</summary>
    public static int GiftsOnTrack
    {
        get
        {
            int taken = Data.giftsTaken;
            return GiftReady || taken == 0 ? taken % GiftDays : (taken - 1) % GiftDays + 1;
        }
    }

    /// <summary>Gives today's gift and returns its coins, or 0 if it was already collected.</summary>
    public static int TakeGift()
    {
        if (!GiftReady) return 0;
        int day = data.giftsTaken % GiftDays, coins = GiftCoins(day);
        data.giftsTaken++;
        data.giftDay = Today;
        Pay(coins);
        Analytics.DesignValue(coins, "daily", "gift", "day" + (day + 1));
        return coins;
    }

    // ---------------------------------------------------------------- missions
    public static int MissionCount => Settings.slots.Count;
    public static DailySettings.Mission Mission(int slot) => Settings.MissionOn(Data.missionDay, slot);
    public static int Progress(int slot) => Mathf.Min(Data.goals[slot].progress, Mission(slot).goal);
    public static bool IsDone(int slot) => Data.goals[slot].progress >= Mission(slot).goal;
    public static bool IsClaimed(int slot) => Data.goals[slot].claimed;

    public static int MissionsToClaim
    {
        get
        {
            int ready = 0;
            for (int i = 0; i < MissionCount; i++) if (IsDone(i) && !IsClaimed(i)) ready++;
            return ready;
        }
    }

    /// <summary>Pays a finished mission and returns its coins, or 0 if there is nothing to collect.</summary>
    public static int Claim(int slot)
    {
        if (!IsDone(slot) || IsClaimed(slot)) return 0;
        var mission = Mission(slot);
        data.goals[slot].claimed = true;
        Pay(mission.coins);
        Analytics.DesignValue(mission.coins, "daily", "mission", mission.kind.ToString());
        return mission.coins;
    }

    static void Pay(int coins)
    {
        Store(); // AddCoins writes to disk, so the claim and its coins are saved together
        PlayerProfile.AddCoins(coins);
        Changed?.Invoke();
    }

    /// <summary>Something that counts towards a mission happened.</summary>
    public static void Add(MissionKind kind, int amount = 1) => Advance(kind, amount, false);

    /// <summary>The best result so far in this run, for missions like "reach wave 3".</summary>
    public static void Reach(MissionKind kind, int value) => Advance(kind, value, true);

    static void Advance(MissionKind kind, int value, bool best)
    {
        var goals = Data.goals;
        for (int i = 0; i < MissionCount; i++)
        {
            var mission = Mission(i);
            if (mission.kind != kind || goals[i].progress >= mission.goal) continue;
            goals[i].progress = best ? Mathf.Max(goals[i].progress, value) : goals[i].progress + value;
            unsaved = true;
            if (goals[i].progress >= mission.goal) Toast.Show("Mission complete!  +" + mission.coins + " coins to collect");
            Changed?.Invoke();
        }
        if (unsaved && Time.unscaledTime >= nextSave) Store();
    }

    static void OnEnemyDied(Animal enemy)
    {
        Add(MissionKind.DefeatEnemies);
        if (enemy.isBoss && !PlayerCombat.For(ZPackage.Z.Player).HasRevived) Add(MissionKind.BossWithoutReviving);
    }
}
