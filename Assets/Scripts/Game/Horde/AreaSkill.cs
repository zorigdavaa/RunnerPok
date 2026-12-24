using System.Collections;
using UnityEngine;
using ZPackage;

public enum AreaKind { Nova, MeteorRain, Tornado, FireWave }

/// <summary>A skill of the horde mode that hits a large part of the arena by itself. Taking it again makes it bigger and quicker.</summary>
public class AreaSkill : BaseSkill
{
    public AreaKind kind;
    public float every = 4f;
    public float damage = 10;
    public float radius = 5;
    public float push = 12;
    [Tooltip("Meteors in a rain, tornados at once.")]
    public int count = 1;
    [Header("Added by each further level")]
    public float radiusPerLevel = 1f;
    public int countPerLevel = 1;
    public float damagePerLevel = 0.35f;
    [Range(0.5f, 1)] public float everyPerLevel = 0.85f;
    [Header("Looks")]
    public GameObject effect;
    public GameObject falling;
    [Tooltip("Size of the effect for each metre of radius.")]
    public float effectScale = 0.3f;

    int level;
    float timer;

    float Radius => radius + radiusPerLevel * (level - 1);
    int Amount => count + countPerLevel * (level - 1);
    float Damage => PlayerCombat.For(Z.Player).SkillDamage(damage * (1f + damagePerLevel * (level - 1)));
    HordeCrowd Crowd => HordeCrowd.Current;

    public override void OnEquipped()
    {
        // a second pick strengthens the first one
        foreach (AreaSkill other in Z.Player.GetComponentsInChildren<AreaSkill>())
        {
            if (other == this || other.kind != kind) continue;
            other.level++;
            other.timer = Mathf.Min(other.timer, 0.3f);
            enabled = false;
            return;
        }
        level = 1;
        timer = 0.6f;
    }

    void Update()
    {
        if (!Arena.Fighting || !Crowd) return;
        timer -= Time.deltaTime;
        if (timer > 0 || Crowd.Count == 0 && Crowd.Bosses.Count == 0) return;
        timer = every * Mathf.Pow(everyPerLevel, level - 1);
        Use(this, null);
    }

    public override void Use(object sender, object e)
    {
        switch (kind)
        {
            case AreaKind.Nova: StartCoroutine(Nova()); break;
            case AreaKind.MeteorRain: StartCoroutine(Rain()); break;
            case AreaKind.Tornado: for (int i = 0; i < Amount; i++) StartCoroutine(Tornado(i)); break;
            case AreaKind.FireWave: StartCoroutine(FireWave()); break;
        }
    }

    /// <summary>A ring bursts out of the player.</summary>
    IEnumerator Nova()
    {
        Vector3 centre = Arena.PlayerPosition;
        centre.y = 0;
        HordeFx.Play(effect, centre + Vector3.up * 2.4f, Radius * effectScale); // high enough that the road does not cut the glow
        PlayerFeel.AreaHit(0.12f);
        yield return new WaitForSeconds(0.08f);
        Crowd.Hurt(centre, Radius, Damage, push);
    }

    /// <summary>Meteors, each aimed at a thick part of the crowd.</summary>
    IEnumerator Rain()
    {
        for (int i = 0; i < Amount; i++)
        {
            StartCoroutine(Meteor(Crowd.Thickest(Radius)));
            yield return new WaitForSeconds(0.16f);
        }
    }

    IEnumerator Meteor(Vector3 spot)
    {
        const float seconds = 0.5f;
        Transform rock = Instantiate(falling, Arena.Root).transform;
        rock.localScale *= 1.5f;
        for (float time = 0; time < seconds; time += Time.deltaTime)
        {
            float t = time / seconds;
            rock.localPosition = spot + new Vector3(-6, 20, 8) * (1 - t * t);
            rock.Rotate(0, 720 * Time.deltaTime, 0);
            yield return null;
        }
        Destroy(rock.gameObject);
        HordeFx.Play(effect, spot + Vector3.up * 1.2f, Radius * effectScale);
        PlayerFeel.AreaHit(0.1f);
        Crowd.Hurt(spot, Radius, Damage, push);
    }

    /// <summary>Wanders up the road, drags enemies in and grinds them.</summary>
    IEnumerator Tornado(int index)
    {
        const float seconds = 4.5f, tick = 0.3f;
        Vector3 from = Arena.PlayerPosition;
        from.y = 0;
        Transform storm = Instantiate(effect, Arena.Root).transform;
        storm.localScale *= Radius * effectScale;
        float swing = Random.value * 6f, hit = 0;
        float side = index % 2 == 0 ? 1 : -1;
        for (float time = 0; time < seconds; time += Time.deltaTime)
        {
            float t = time / seconds;
            Vector3 at = new Vector3(Mathf.Sin(swing + time * 1.6f * side) * 5f, 0, Mathf.Lerp(from.z + 3, 20, t));
            storm.localPosition = at;
            Crowd.Pull(at, Radius * 1.5f, 9f);
            hit -= Time.deltaTime;
            if (hit <= 0) { hit = tick; Crowd.Hurt(at, Radius * 0.7f, Damage * tick, 2f); }
            yield return null;
        }
        Destroy(storm.gameObject);
    }

    /// <summary>A wall of fire as wide as the road runs away from the player.</summary>
    IEnumerator FireWave()
    {
        const float length = 25f, speed = 30f, row = 3f;
        float start = Arena.PlayerPosition.z, done = start, nextRow = start + 1;
        float strength = Damage;
        PlayerFeel.AreaHit(0.15f);
        while (done < start + length)
        {
            float to = done + speed * Time.deltaTime;
            Crowd.HurtRows(done, to, strength, push);
            if (to >= nextRow)
            {
                for (int i = 0; i < 4; i++) HordeFx.Play(effect, new Vector3(-5.6f + i * 3.75f, 0.6f, nextRow), effectScale);
                nextRow += row;
            }
            done = to;
            yield return null;
        }
    }
}
