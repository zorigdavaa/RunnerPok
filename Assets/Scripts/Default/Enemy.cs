using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZPackage;

public abstract class Enemy : Character
{
    // A second hit on a dead enemy must not kill it again: a fight counts its deaths to know when it is over.
    public override void TakeDamage(float amount)
    {
        if (!IsAlive) return;
        base.TakeDamage(amount);
    }
    public override void TakeDamage(DamageData data)
    {
        if (!IsAlive) return;
        // Debug.Log("damage " + data.damage);
        float multiploer = data.Type.GetEffectiveMultiplier(_Element);
        float finalDamage = data.damage * multiploer;
        // Stats.Health -= (int)finalDamage;
        Stats.Health.AddValue(-finalDamage);
        healthBar.OnTop();
        if (Stats.Health.GetValue() <= 0)
        {
            Die();
        }
        healthBar.FillHealthBar(Stats.Health.GetPercent());
    }
}
