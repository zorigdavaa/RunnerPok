using UnityEngine;

/// <summary>
/// How much harder each level is. Every value keeps rising with the level but levels off, because the player's
/// own upgrades stop at a maximum too: late levels stay tense without becoming impossible.
/// </summary>
public static class Difficulty
{
    /// <summary>Overall strength of everything enemies do to the player. Turn this to make all fights softer or harsher.</summary>
    public const float EnemyDamage = 1.5f;
    /// <summary>The same for running into obstacles.</summary>
    public const float ObstacleDamage = 1.6f;

    /// <summary>1 on the first level, climbing towards 1 + gain. "pace" is how many levels most of the climb takes.</summary>
    static float Climb(int level, float gain, float pace) => 1f + gain * (1f - Mathf.Exp(-(Mathf.Max(1, level) - 1) / pace));

    public static float Health(int level) => Climb(level, 10f, 75f);
    /// <summary>Bosses grow a little faster than the rest, so they stay the hardest part of a level.</summary>
    public static float BossHealth(float health) => Mathf.Pow(health, 1.35f);
    /// <summary>Most enemies in one wave.</summary>
    public static int WaveSize(int level) => level < 10 ? 3 : level < 20 ? 4 : 5;
    public static float Damage(int level) => Climb(level, 5f, 75f);
    /// <summary>Multiplies the pause between attacks.</summary>
    public static float Pause(int level) => 1f / Climb(level, 0.9f, 25f);
    /// <summary>Multiplies how long an attack is announced. Never below about three quarters, so it can still be dodged.</summary>
    public static float Warning(int level) => 1f / Climb(level, 0.35f, 14f);
    public static float ShotSpeed(int level) => Climb(level, 0.4f, 14f);
    /// <summary>Extra shots, seeds, swoops and so on in one attack.</summary>
    public static int ExtraCount(int level) => level < 8 ? 0 : level < 18 ? 1 : level < 30 ? 2 : 3;
    /// <summary>How many enemies may attack at the same moment.</summary>
    public static int Attackers(int level) => level < 6 ? 1 : level < 18 ? 2 : 3;
}
