using System.Collections.Generic;
using UnityEngine;
using ZPackage;

/// <summary>Blades that circle the player in a fight. They cut enemies that come close and break enemy shots.</summary>
public class GuardianBlades : BaseSkill
{
    public GameObject blade;
    public GameObject blockEffect;
    public int blades = 2;
    public float radius = 2.2f;
    public float turnSpeed = 190;
    public float damage = 5;

    const float Reach = 0.85f;
    const float HitPause = 0.5f;

    readonly List<Transform> spinning = new List<Transform>();
    static readonly Collider[] near = new Collider[16];
    float angle, hitTimer;

    public override void OnEquipped()
    {
        // a second pick joins the first ring instead of making another one
        foreach (GuardianBlades other in Z.Player.GetComponentsInChildren<GuardianBlades>())
        {
            if (other == this) continue;
            other.Add(blades);
            enabled = false;
            return;
        }
        Add(blades);
    }

    void Add(int count)
    {
        for (int i = 0; i < count; i++) spinning.Add(Instantiate(blade, transform).transform);
    }

    void Update()
    {
        bool fighting = Z.Player.GetState() == PlayerState.Fight;
        angle += turnSpeed * Time.deltaTime;
        hitTimer -= Time.deltaTime;
        bool cut = false;
        for (int i = 0; i < spinning.Count; i++)
        {
            Transform one = spinning[i];
            one.gameObject.SetActive(fighting);
            if (!fighting) continue;
            float turn = (angle + 360f * i / spinning.Count) * Mathf.Deg2Rad;
            one.position = Z.Player.transform.position + new Vector3(Mathf.Cos(turn) * radius, 1f, Mathf.Sin(turn) * radius);
            one.rotation = Quaternion.Euler(0, angle * 4f, 0);
            for (int s = EnemyShot.Active.Count - 1; s >= 0; s--)
            {
                EnemyShot shot = EnemyShot.Active[s];
                if ((shot.transform.position - one.position).sqrMagnitude > Reach * Reach) continue;
                PlayerCombat.Effect(blockEffect, shot.transform.position);
                Destroy(shot.gameObject);
            }
            if (hitTimer > 0) continue;
            int count = Physics.OverlapSphereNonAlloc(one.position, Reach, near, LayerMask.GetMask("Bot"));
            for (int n = 0; n < count; n++)
            {
                if (!near[n].TryGetComponent(out Enemy enemy) || !enemy.IsAlive) continue;
                enemy.TakeDamage(-PlayerCombat.For(Z.Player).SkillDamage(damage));
                cut = true;
            }
        }
        if (cut) hitTimer = HitPause;
    }

    public override void Use(object sender, object e) { }
}
