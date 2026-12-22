using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityUtilities;
using ZPackage;

/// <summary>Every few seconds a bolt jumps from the player to the nearest enemy, and on from enemy to enemy.</summary>
public class ChainLightObject : BaseSkill
{
    public LightningBolt lightningPrefab;
    public int maxChains = 5;
    [Tooltip("How far the first bolt reaches. Enemies keep about 13 to 16 away.")]
    public float firstRange = 20f;
    [Tooltip("How far it jumps from one enemy to the next.")]
    public float range = 10f;
    public float chainDelay = 0.1f;
    public LayerMask targetMask;

    public override void OnEquipped()
    {
        CoolDown = new Countdown(true, 3);
        base.OnEquipped();
    }

    private void Update()
    {
        if (CoolDown.Progress()) Use(this, 0);
    }

    public override void Use(object sender, object e) => StartCoroutine(Chain());

    IEnumerator Chain()
    {
        Transform from = Z.Player.transform;
        Vector3 at = from.position;
        var hit = new HashSet<Enemy>();
        for (int i = 0; i < maxChains; i++)
        {
            if (from) at = from.position;
            Enemy next = Nearest(at, i == 0 ? firstRange : range, hit);
            if (!next) yield break;
            hit.Add(next);
            Instantiate(lightningPrefab).Strike(from, at, next.transform);
            from = next.transform;
            at = from.position;
            next.TakeDamage(-PlayerCombat.For(Z.Player).SkillDamage(6));
            yield return new WaitForSeconds(chainDelay);
        }
    }

    Enemy Nearest(Vector3 at, float reach, HashSet<Enemy> except)
    {
        Enemy nearest = null;
        float best = float.MaxValue;
        foreach (Collider body in Physics.OverlapSphere(at, reach, targetMask))
        {
            if (!body.TryGetComponent(out Enemy enemy) || !enemy.IsAlive || except.Contains(enemy)) continue;
            float distance = (enemy.transform.position - at).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            nearest = enemy;
        }
        return nearest;
    }
}
