using UnityEngine;
using ZPackage;

/// <summary>Everything the skills picked in this level add to the player's hits.</summary>
public class PlayerCombat : MonoBehaviour
{
    const float BurnSeconds = 3f;
    const float FreezeSeconds = 1.4f;
    const float BlastRadius = 4f;
    const float BlastShare = 0.8f;
    const float ReviveHealth = 0.4f;

    static readonly Collider[] near = new Collider[128];
    static PlayerCombat current;

    public int Pierce;
    public float BladeSize = 1f;
    public float DamageBonus;
    public float CritChance;
    public float BurnShare;
    public float FreezeChance;
    public float KillHeal;
    public int BlastEvery;
    public int Revives;
    public GameObject critEffect, burnEffect, freezeEffect, blastEffect, healEffect, reviveEffect;

    Player player;
    int hits;
    float safeUntil;

    public static PlayerCombat For(Player player)
    {
        if (current && current.player == player) return current;
        current = player.GetComponent<PlayerCombat>();
        if (!current) current = player.gameObject.AddComponent<PlayerCombat>();
        return current;
    }

    void Awake()
    {
        player = GetComponent<Player>();
        Animal.Died += OnEnemyDied;
        player.OnBeforeDamdageTaken += KeepSafe;
    }

    void OnDestroy()
    {
        Animal.Died -= OnEnemyDied;
        if (player) player.OnBeforeDamdageTaken -= KeepSafe;
    }

    /// <summary>A thrown weapon reaches an enemy.</summary>
    public void Hit(Enemy enemy, DamageData hit, Vector3 at)
    {
        hit.damage *= 1f + DamageBonus;
        if (Random.value < CritChance)
        {
            hit.damage *= 2f;
            Effect(critEffect, at);
            PlayerFeel.NextHitIsCrit();
        }
        enemy.TakeDamage(hit);

        if (enemy.IsAlive && BurnShare > 0) EnemyStatus.For(enemy).Burn(hit.damage * BurnShare, BurnSeconds, burnEffect);
        if (enemy.IsAlive && Random.value < FreezeChance && enemy is Animal animal)
        {
            animal.Freeze(FreezeSeconds);
            EnemyStatus.For(enemy).Chill(FreezeSeconds);
            Effect(freezeEffect, at);
        }
        if (enemy is HordeMinion minion && enemy.IsAlive && Random.value < FreezeChance) minion.Freeze(FreezeSeconds);
        hits++;
        if (BlastEvery > 0 && hits % BlastEvery == 0) Blast(at, hit.damage * BlastShare, BlastRadius, blastEffect);
    }

    /// <summary>Damage for skills that act on their own, so they keep up with the weapon.</summary>
    public float SkillDamage(float baseDamage)
    {
        ItemInstanceUI weapon = player.GetEquippedItem(WhereSlot.Hand);
        float starter = player.DefaultShuriken.BaseDamage;
        float strength = weapon ? Mathf.Max(1f, weapon.GetDamdage() / starter) : 1f;
        return baseDamage * strength * (1f + PlayerProfile.Bonus(StatKind.Damage) / 100f) * (1f + DamageBonus);
    }

    public void Blast(Vector3 at, float damage, float radius, GameObject effect)
    {
        Effect(effect, at);
        int count = Physics.OverlapSphereNonAlloc(at, radius, near, LayerMask.GetMask("Bot"));
        for (int i = 0; i < count; i++)
            if (near[i].TryGetComponent(out Enemy enemy) && enemy.IsAlive) enemy.TakeDamage(-damage);
    }

    /// <summary>Got up again in this run.</summary>
    public bool HasRevived { get; private set; }

    /// <summary>Second Wind: gets up again instead of dying.</summary>
    public bool TryRevive()
    {
        if (Revives <= 0) return false;
        Revives--;
        HasRevived = true;
        Analytics.Design("run", "revived");
        player.Stats.Health.SetValue(player.Stats.Health.GetMax() * ReviveHealth);
        safeUntil = Time.time + 2f;
        Effect(reviveEffect, transform.position + Vector3.up);
        PlayerFeel.Revived();
        return true;
    }

    void KeepSafe(ref float damage)
    {
        if (Time.time < safeUntil) damage = 0;
    }

    void OnEnemyDied(Animal enemy)
    {
        if (KillHeal <= 0 || !player.IsAlive) return;
        player.Stats.Health.AddValue(KillHeal);
        player.healthBar.FillHealthBar(player.Stats.Health.GetPercent());
        Effect(healEffect, transform.position + Vector3.up);
    }

    public static void Effect(GameObject prefab, Vector3 at)
    {
        if (prefab) Destroy(Instantiate(prefab, at, prefab.transform.rotation), 2f);
    }
}
