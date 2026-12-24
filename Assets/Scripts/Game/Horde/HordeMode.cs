using System;
using System.Collections;
using UnityEngine;
using ZPackage;
using Random = UnityEngine.Random;

/// <summary>
/// Horde mode: one endless fight against a crowd. Kills give coins, experience and charge for the mega blast;
/// waves make the crowd bigger, tougher and quicker to attack until the player falls.
/// </summary>
public class HordeMode : MonoBehaviour
{
    const string BestKillsKey = "hordeBestKills", BestWaveKey = "hordeBestWave";
    const float ComboSeconds = 1.6f, MercySeconds = 0.5f;

    /// <summary>True from choosing the mode until the scene loads again.</summary>
    public static bool Active { get; private set; }
    /// <summary>Set by the result screen to go straight into the next run.</summary>
    public static bool StartAgain;
    public static HordeMode Current { get; private set; }

    public static int BestKills => PlayerPrefs.GetInt(BestKillsKey, 0);
    public static int BestWave => PlayerPrefs.GetInt(BestWaveKey, 0);

    public int Kills { get; private set; }
    public int Wave { get; private set; }
    public int Combo { get; private set; }
    public int PlayerLevel { get; private set; }
    public bool NewBest { get; private set; }
    public bool Running { get; private set; }
    public float XpShare => Mathf.Clamp01((float)xp / set.XpFor(PlayerLevel));
    public float ChargeShare => Mathf.Clamp01(charge / blastCost);
    public float ComboShare => Mathf.Clamp01((comboUntil - Time.time) / ComboSeconds);

    public event Action<string> Announced;

    HordeSettings set;
    HordeCrowd crowd;
    HordeCoins coins;
    Level level;
    Player player;
    GameManager game;
    int xp;
    float charge, blastCost, waveLeft, arriving, attackIn, comboUntil;
    bool choosing, blasting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Active = StartAgain = false; Current = null; }

    /// <summary>Called when the scene has loaded: a run left before the fight began must not mark the next level.</summary>
    public static void BackInMenu() => Active = false;

    /// <summary>Swaps the waiting level for the horde arena and starts the run.</summary>
    public static void Begin()
    {
        if (Active || GameManager.Instance.State != GameState.Starting) return;
        Active = true;
        Analytics.Design("horde", "play");
        Z.LS.Swap(Build);
        GameManager.Instance.PlayGame();
    }

    static Level Build(Transform spawner)
    {
        HordeSettings set = HordeSettings.Instance;
        var level = new GameObject("Horde").AddComponent<Level>();
        level.transform.SetParent(spawner);
        level.BaseTilePf = set.book.baseTile;
        level.speedUpPF = set.book.speedUp;
        level.Theme = set.book.places[Random.Range(0, set.book.places.Count)].theme;
        // exactly 1 would be replaced by the player's level; the waves set both from here on
        level.HealthMultiplier = level.DamageMultiplier = 1.0001f;
        level.SectionsParent = new GameObject("Sections");
        level.SectionsParent.transform.SetParent(level.transform);
        var section = new GameObject("Horde Fight").AddComponent<HordeSection>();
        section.transform.SetParent(level.SectionsParent.transform);
        level.Sections.Add(section);
        return level;
    }

    /// <summary>Called when the player reaches the arena.</summary>
    public static void Enter(Level level)
    {
        if (Current) return;
        Current = level.gameObject.AddComponent<HordeMode>();
        Current.level = level;
    }

    void Start()
    {
        set = HordeSettings.Instance;
        player = Z.Player;
        gameObject.AddComponent<HordeFx>();
        crowd = gameObject.AddComponent<HordeCrowd>();
        coins = gameObject.AddComponent<HordeCoins>();
        crowd.Fell += OnFell;
        Animal.Died += OnBossDied;
        game = GameManager.Instance;
        game.GameOverEvent += OnGameOver;
        blastCost = set.blastKills;
        player.OnBeforeDamdageTaken += Mercy; // before any shield, so a blocked hit does not use one up
        if (set.firstSkill) player.AddToSkill(set.firstSkill);
        Running = true;
        NextWave();
    }

    void OnDestroy()
    {
        Animal.Died -= OnBossDied;
        if (player) player.OnBeforeDamdageTaken -= Mercy;
        if (game) game.GameOverEvent -= OnGameOver;
        if (Current != this) return;
        Current = null;
        Active = false;
    }

    // ---------- waves ----------

    void NextWave()
    {
        Wave++;
        Daily.Reach(MissionKind.HordeWave, Wave);
        waveLeft = set.waveSeconds;
        level.HealthMultiplier = 1f + 0.35f * (Wave - 1); // only bosses read it
        level.DamageMultiplier = set.Damage(Wave);
        bool boss = Wave % set.bossEvery == 0;
        Announced?.Invoke(boss ? "BOSS WAVE" : "WAVE " + Wave);
        if (Wave > 1)
        {
            coins.Burst(Arena.PlayerPosition + Vector3.forward * 4f, set.waveCoins * (Wave - 1));
            SoundManager.Instance.Play(SoundManager.Instance.go, 0.6f);
        }
        if (boss) SendBoss();
    }

    void SendBoss()
    {
        var kinds = set.book.bosses;
        Enemy prefab = kinds[(Wave / set.bossEvery - 1) % kinds.Count];
        var boss = (Animal)Instantiate(prefab, Arena.Root.TransformPoint(new Vector3(0, 0, 22)), Quaternion.Euler(0, 180, 0), Arena.Root);
        crowd.Bosses.Add(boss);
    }

    void Update()
    {
        if (!Running || Time.timeScale == 0) return;
        float step = Time.deltaTime;
        if (Combo > 0 && Time.time > comboUntil) Combo = 0;
        if (!blasting && (waveLeft -= step) <= 0) NextWave();

        arriving += set.Arriving(Wave) * step;
        while (arriving >= 1)
        {
            arriving--;
            if (crowd.Count < set.CrowdSize(Wave)) Send();
        }
        attackIn -= step;
        if (attackIn <= 0 && !blasting && Arena.Fighting)
        {
            attackIn = set.AttackPause(Wave) * Random.Range(0.7f, 1.3f);
            // the wave's damage is in the level's multiplier
            for (int i = 0; i <= Wave / 5; i++) crowd.SendAttacker(1f);
        }
        if (!choosing && !blasting && xp >= set.XpFor(PlayerLevel)) StartCoroutine(LevelUp());
    }

    void Send()
    {
        float total = 0;
        foreach (var kind in set.kinds) if (kind.fromWave <= Wave) total += kind.share;
        float roll = Random.value * total;
        foreach (var kind in set.kinds)
        {
            if (kind.fromWave > Wave) continue;
            roll -= kind.share;
            if (roll > 0) continue;
            crowd.Add(kind, kind.health * set.Health(Wave));
            return;
        }
    }

    // ---------- kills ----------

    void OnFell(HordeMinion one, Vector3 at)
    {
        if (!Running) return;
        var kind = one.Kind;
        Count(kind.xp, 1);
        Daily.Add(MissionKind.DefeatEnemies); // a boss reports itself, like in a normal level
        HordeFx.Play(kind.elite ? set.elitePop : set.pop, at + Vector3.up, kind.elite ? 1.4f : 1f);
        PlayerFeel.CrowdDown(kind.elite, Combo);
        if (Random.value < kind.coinChance) coins.Burst(at, kind.coins);
        if (kind.elite) Heal(0.02f);
    }

    void OnBossDied(Animal boss)
    {
        if (!Running || !crowd.Bosses.Remove(boss)) return;
        Count(20, 10);
        coins.Burst(boss.transform.localPosition, set.bossCoins + 10 * Wave);
        Heal(0.2f);
        Destroy(boss.gameObject, 3f);
    }

    void Count(int experience, int chargeAdded)
    {
        Kills++;
        Daily.Add(MissionKind.HordeKills);
        Combo++;
        comboUntil = Time.time + ComboSeconds;
        xp += experience;
        if (!blasting) charge += chargeAdded;
        if (Combo % 50 == 0) Announced?.Invoke(Combo + " COMBO!");
    }

    float safeUntil;

    /// <summary>A moment without damage after each hit, so that many at once cannot end a run in a blink.</summary>
    void Mercy(ref float damage)
    {
        if (damage <= 0) return;
        if (Time.time < safeUntil) damage = 0;
        else safeUntil = Time.time + MercySeconds;
    }

    void Heal(float share)
    {
        if (!player.IsAlive) return;
        StatMax health = player.Stats.Health;
        health.AddValue(health.GetMax() * share);
        player.healthBar.FillHealthBar(health.GetPercent());
    }

    // ---------- level-ups ----------

    IEnumerator LevelUp()
    {
        choosing = true;
        xp -= set.XpFor(PlayerLevel);
        PlayerLevel++;
        HordeFx.Play(set.levelUp, Arena.PlayerPosition, 1.4f);
        SoundManager.Instance.Play(SoundManager.Instance.unlock, 0.8f);
        yield return new WaitForSeconds(0.45f);
        while (Time.timeScale != 1f) yield return null; // a hit's short stop, or the pause menu
        if (!Running || !player.IsAlive) { choosing = false; yield break; }
        if (!Skills.Instance.Show3Skills())
        {
            coins.Burst(Arena.PlayerPosition + Vector3.forward * 3, 25); // everything is learnt
            choosing = false;
            yield break;
        }
        Time.timeScale = 0;
        Skills.Instance.OnChoose += OnChosen;
    }

    void OnChosen(object sender, EventArgs e)
    {
        Skills.Instance.OnChoose -= OnChosen;
        Time.timeScale = 1;
        choosing = false;
    }

    // ---------- mega blast ----------

    public bool BlastReady => Running && !choosing && !blasting && charge >= blastCost && Arena.Fighting;

    /// <summary>The player's own big move: a ring that clears the whole arena.</summary>
    public void MegaBlast()
    {
        if (!BlastReady) return;
        StartCoroutine(Blast());
    }

    IEnumerator Blast()
    {
        const float reach = 34f, seconds = 0.75f;
        blasting = true;
        charge = 0;
        blastCost *= set.blastKillsGrowth;
        Analytics.DesignValue(Wave, "horde", "blast");
        for (int i = EnemyShot.Active.Count - 1; i >= 0; i--) Destroy(EnemyShot.Active[i].gameObject);
        Vector3 centre = Arena.PlayerPosition;
        centre.y = 0;
        PlayerFeel.MegaBlast();
        Daily.Add(MissionKind.MegaBlasts);
        HordeFx.Play(set.blastEffect, centre + Vector3.up, 2.2f);
        HordeFx.Play(set.blastRing, centre + Vector3.up * 0.3f, 3f);
        PlayerCombat combat = PlayerCombat.For(player);
        float bossShare = 0.25f;
        foreach (Animal boss in crowd.Bosses.ToArray())
            if (boss && boss.IsAlive) boss.TakeDamage(-boss.Stats.Health.GetMax() * bossShare);
        for (float time = 0; time < seconds; time += Time.deltaTime)
        {
            float radius = Mathf.Lerp(2f, reach, time / seconds);
            crowd.HurtMinions(centre, radius, combat.SkillDamage(60) * set.Health(Wave), 14f);
            yield return null;
        }
        blasting = false;
    }

    // ---------- the end ----------

    void OnGameOver(object sender, EventArgs e)
    {
        if (!Running) return;
        Running = false;
        StopAllCoroutines();
        crowd.Calm();
        coins.CollectAll();
        NewBest = Kills > BestKills;
        if (NewBest) PlayerPrefs.SetInt(BestKillsKey, Kills);
        if (Wave > BestWave) PlayerPrefs.SetInt(BestWaveKey, Wave);
        PlayerPrefs.Save();
        Analytics.DesignValue(Kills, "horde", "kills");
        Analytics.DesignValue(Wave, "horde", "wave");
    }
}
