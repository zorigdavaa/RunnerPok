using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZPackage;

/// <summary>Every few seconds a star drops on a random enemy and hurts everything around it.</summary>
public class StarFall : BaseSkill
{
    public GameObject star;
    public GameObject impact;
    public float every = 3.5f;
    public float damage = 16;
    public float radius = 3f;

    const float FallSeconds = 0.55f;
    float timer = 1f;

    void Update()
    {
        if (Z.Player.GetState() != PlayerState.Fight) return;
        timer -= Time.deltaTime;
        if (timer > 0) return;
        var targets = new List<Enemy>();
        foreach (Collider body in Physics.OverlapSphere(Z.Player.transform.position + Vector3.forward * 12, 16, LayerMask.GetMask("Bot")))
            if (body.TryGetComponent(out Enemy enemy) && enemy.IsAlive) targets.Add(enemy);
        if (targets.Count == 0) return;
        timer = every;
        StartCoroutine(Drop(targets[Random.Range(0, targets.Count)]));
    }

    IEnumerator Drop(Enemy target)
    {
        Transform falling = Instantiate(star, Z.Player.transform.parent).transform;
        Vector3 goal = falling.parent.InverseTransformPoint(target.transform.position);
        for (float time = 0; time < FallSeconds; time += Time.deltaTime)
        {
            if (!falling) yield break;
            if (target && target.IsAlive) goal = falling.parent.InverseTransformPoint(target.transform.position);
            float t = time / FallSeconds;
            falling.localPosition = goal + new Vector3(-4, 16, 6) * (1 - t * t);
            falling.Rotate(0, 720 * Time.deltaTime, 0);
            yield return null;
        }
        PlayerCombat combat = PlayerCombat.For(Z.Player);
        combat.Blast(falling.position, combat.SkillDamage(damage), radius, impact);
        Destroy(falling.gameObject);
    }

    public override void Use(object sender, object e) { }
}
