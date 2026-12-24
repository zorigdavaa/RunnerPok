using System;
using System.Collections.Generic;
using UnityEngine;

public enum HordeAttack { Leap, Shoot, Slam }

/// <summary>Everything the horde mode is made of and tuned with. Lives in Resources; the enemy frames are baked by Tools/Horde/Bake Enemies.</summary>
[CreateAssetMenu(menuName = "SkyRuins/Horde Settings")]
public class HordeSettings : ScriptableObject
{
    [Serializable]
    public class Kind
    {
        public string name;
        [Tooltip("Where the baked frames come from.")]
        public Animal source;
        public Mesh[] move, attack;
        public Material material;
        [Tooltip("Length of one move loop.")]
        public float moveSeconds = 0.6f;
        public float size = 1f;
        public float health = 5;
        public float speed = 4;
        public float radius = 0.6f;
        [Tooltip("Higher is pushed around less.")]
        public float weight = 1;
        public int fromWave = 1;
        [Tooltip("How often it turns up next to the other kinds.")]
        public float share = 1;
        public int xp = 1;
        public int coins = 1;
        [Range(0, 1)] public float coinChance = 0.5f;
        [Header("Attack")]
        public HordeAttack attackKind;
        public float damage = 5;
        public float attackRadius = 1.4f;
        public float warning = 0.85f;
        public bool elite;
    }

    static HordeSettings instance;
    public static HordeSettings Instance => instance ? instance : instance = Resources.Load<HordeSettings>("HordeSettings");

    public LevelBook book;
    public AttackKit kit;
    public GameObject coin;
    public List<Kind> kinds = new List<Kind>();

    [Header("Skills offered in this mode")]
    [Tooltip("Given at the start of the run.")]
    public SkillSO firstSkill;
    public List<SkillSO> areaSkills = new List<SkillSO>();
    public List<SkillSO> otherSkills = new List<SkillSO>();

    [Header("Waves")]
    public float waveSeconds = 22;
    public int crowdAtStart = 24, crowdPerWave = 9, crowdMost = 95;
    [Tooltip("Enemies that arrive each second, at the first wave and added by each one after it.")]
    public float arriving = 8, arrivingPerWave = 1.6f;
    [Tooltip("Health is multiplied by this every wave.")]
    public float healthGrowth = 1.2f;
    [Tooltip("The same for damage.")]
    public float damageGrowth = 1.2f;
    public int bossEvery = 4;
    [Tooltip("Seconds between attacks from the crowd, at the first wave and at its shortest.")]
    public float attackEvery = 1.5f, attackEveryLeast = 0.2f;
    [Tooltip("Taken off that time by each wave.")]
    public float attackQuicker = 0.12f;

    [Header("Rewards")]
    public int xpAtStart = 10, xpPerLevel = 8;
    public int waveCoins = 8;
    public int bossCoins = 50;

    [Header("Mega blast")]
    public int blastKills = 45;
    public float blastKillsGrowth = 1.12f;
    public GameObject blastEffect, blastRing;

    [Header("Effects")]
    public GameObject pop;
    public GameObject elitePop;
    public GameObject levelUp;

    public int CrowdSize(int wave) => Mathf.Min(crowdMost, crowdAtStart + crowdPerWave * (wave - 1));
    public float Arriving(int wave) => arriving + arrivingPerWave * (wave - 1);
    public float Health(int wave) => Mathf.Pow(healthGrowth, wave - 1);
    public float Damage(int wave) => Mathf.Pow(damageGrowth, wave - 1);
    public float AttackPause(int wave) => Mathf.Max(attackEveryLeast, attackEvery - attackQuicker * (wave - 1));
    public int XpFor(int level) => xpAtStart + xpPerLevel * level;
}
