using UnityEngine;
using ZPackage;

public enum PerkKind { HeavyBlades, KeenEye, Pierce, Burn, Frost, LifeDrain, Blast, SecondWind }

/// <summary>A skill that changes the player's own hits. Taking it again adds to it.</summary>
public class PerkSkill : BaseSkill
{
    public PerkKind kind;
    [Tooltip("Heavy, Keen, Burn, Frost: a share (0.2 = 20%). Pierce, Life Drain, Second Wind: a number. Blast: every so many hits.")]
    public float amount = 1;
    public GameObject effect;

    public override void OnEquipped()
    {
        PlayerCombat combat = PlayerCombat.For(Z.Player);
        switch (kind)
        {
            case PerkKind.HeavyBlades:
                combat.DamageBonus += amount;
                combat.BladeSize += 0.2f;
                break;
            case PerkKind.KeenEye:
                combat.CritChance += amount;
                combat.critEffect = effect;
                break;
            case PerkKind.Pierce:
                combat.Pierce += Mathf.RoundToInt(amount);
                break;
            case PerkKind.Burn:
                combat.BurnShare += amount;
                combat.burnEffect = effect;
                break;
            case PerkKind.Frost:
                combat.FreezeChance += amount;
                combat.freezeEffect = effect;
                break;
            case PerkKind.LifeDrain:
                combat.KillHeal += amount;
                combat.healEffect = effect;
                break;
            case PerkKind.Blast:
                combat.BlastEvery = Mathf.RoundToInt(amount);
                combat.blastEffect = effect;
                break;
            case PerkKind.SecondWind:
                combat.Revives += Mathf.RoundToInt(amount);
                combat.reviveEffect = effect;
                break;
        }
    }

    public override void Use(object sender, object e) { }
}
