using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public enum AttackKind
{
    // one for each kind of enemy
    Swoop, FeatherFan, SeedLob, WebTrap, BlinkOrbs, FireBreath,
    // bosses only
    SonicRings, RootSpikes, Pounce, OrbHalo, StarColumns, FireSweep, FlameWall
}

/// <summary>One enemy attack. Every attack is announced first (a marked patch of road or a wind-up) and leaves room to dodge.</summary>
[CreateAssetMenu(fileName = "EnemyAttack", menuName = "Combat/Enemy Attack")]
public class EnemyAttack : BaseAttackPattern
{
    public AttackKit kit;
    public AttackKind kind;
    public float damage = 6;
    [Tooltip("Shots, seeds, swoops, pulses... Higher levels and an angry boss add more.")]
    public int count = 1;
    [Tooltip("Most it may grow to.")]
    public int maxCount = 6;
    [Tooltip("Seconds of warning on the first level.")]
    public float warning = 0.9f;
    public float interval = 0.3f;
    public float speed = 13;
    public float radius = 1.8f;
    public float cooldown = 0.5f;

    static int Level => ZPackage.GameManager.Instance.Level;
    float Warning => warning * Difficulty.Warning(Level);
    float Speed => speed * Difficulty.ShotSpeed(Level);

    public override float GetCoolDown() => cooldown;
    public override void AttackProjectile(Animal animal) { }

    public override IEnumerator Pattern(Animal animal, Action afterAction)
    {
        int amount = Mathf.Min(maxCount, count + Difficulty.ExtraCount(Level) + (animal.Angry ? 1 : 0));
        yield return kind switch
        {
            AttackKind.Swoop => Swoop(animal, amount),
            AttackKind.FeatherFan => FeatherFan(animal, amount),
            AttackKind.SeedLob => SeedLob(animal, amount),
            AttackKind.WebTrap => WebTrap(animal, amount),
            AttackKind.BlinkOrbs => BlinkOrbs(animal, amount),
            AttackKind.FireBreath => FireBreath(animal, amount),
            AttackKind.SonicRings => SonicRings(animal, amount),
            AttackKind.RootSpikes => RootSpikes(animal, amount),
            AttackKind.Pounce => Pounce(animal, amount),
            AttackKind.OrbHalo => OrbHalo(animal, amount),
            AttackKind.StarColumns => StarColumns(animal, amount),
            AttackKind.FireSweep => FireSweep(animal, amount),
            _ => FlameWall(animal, amount)
        };
        afterAction?.Invoke();
    }

    static Vector3 Mouth(Animal animal) => animal.transform.localPosition + Vector3.up * (animal.isBoss ? 1.6f : 1f);

    static Vector3 Aim(Vector3 from, float turn = 0)
    {
        Vector3 to = Arena.PlayerPosition - from;
        to.y = 0;
        if (to.z > -1f) to.z = -1f;
        return Quaternion.Euler(0, turn, 0) * to.normalized;
    }

    static Vector3 ShotHeight(Vector3 at) => new Vector3(at.x, 1f, at.z);

    static IEnumerator Glide(Animal animal, Vector3 goal, float seconds, float arc = 0, Action<Vector3> each = null)
    {
        Vector3 from = animal.transform.localPosition;
        for (float time = 0; time < seconds; time += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, time / seconds);
            animal.transform.localPosition = Vector3.Lerp(from, goal, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arc);
            each?.Invoke(animal.transform.localPosition);
            yield return null;
        }
        animal.transform.localPosition = goal;
    }

    // ---------- enemies ----------

    /// <summary>Bat: marks a lane and dives down it.</summary>
    IEnumerator Swoop(Animal bat, int dives)
    {
        Vector3 home = bat.transform.localPosition;
        for (int i = 0; i < dives; i++)
        {
            float lane = Arena.Clamp(Arena.PlayerPosition).x;
            Hazard.Strip(kit, new Vector3(lane, 0, 6), new Vector2(radius * 2f, 22), 0, Warning, 0);
            yield return Glide(bat, new Vector3(lane, 1.4f, 17), Warning);
            bat.AttackAnimation();
            bat.SetGhost(true); // passes the player instead of pushing them
            bool bitten = false;
            yield return Glide(bat, new Vector3(lane, 0.2f, -4), 20f / Speed, 0, at =>
            {
                Vector3 gap = at - Arena.PlayerPosition;
                gap.y = 0;
                if (bitten || gap.magnitude > radius) return;
                bitten = true;
                Arena.HurtPlayer(damage);
            });
            yield return Glide(bat, home, 0.8f, 5);
            bat.SetGhost(false);
        }
    }

    /// <summary>Shooter bat: a fan of feathers aimed at the player, then one aimed at the gaps.</summary>
    IEnumerator FeatherFan(Animal bat, int feathers)
    {
        for (int volley = 0; volley < 2; volley++)
        {
            bat.AttackAnimation();
            yield return new WaitForSeconds(Warning * (volley == 0 ? 1f : 0.6f));
            Vector3 from = ShotHeight(Mouth(bat));
            int inVolley = feathers + volley;
            for (int i = 0; i < inVolley; i++)
                EnemyShot.Fire(kit.feather, from, Aim(from, (i - (inVolley - 1) * 0.5f) * 14f), Speed, damage, 0.4f).Spinning(540);
        }
    }

    /// <summary>Plant: lobs seeds that burst where they land.</summary>
    IEnumerator SeedLob(Animal plant, int seeds)
    {
        for (int i = 0; i < seeds; i++)
        {
            plant.AttackAnimation();
            yield return new WaitForSeconds(interval);
            Vector3 spot = Arena.PlayerPosition;
            if (i > 0) spot += new Vector3(Random.Range(-4.5f, 4.5f), 0, Random.Range(-2f, 3f));
            Hazard.Circle(kit, Arena.Clamp(spot), radius, Warning, damage).Thrown(kit.seed, Mouth(plant)).Bursts(kit.seedBurst);
        }
        yield return new WaitForSeconds(Warning * 0.5f);
    }

    /// <summary>Spider: webs that stick to the road and slow the player down.</summary>
    IEnumerator WebTrap(Animal spider, int webs)
    {
        for (int i = 0; i < webs; i++)
        {
            spider.AttackAnimation();
            yield return new WaitForSeconds(interval);
            Vector3 spot = Arena.PlayerPosition + (i == 0 ? Vector3.zero : new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-2f, 4f)));
            Hazard.Circle(kit, Arena.Clamp(spot), radius, Warning, damage).Thrown(kit.webBall, Mouth(spider)).Stays(kit.webPatch, 3.2f, 0.3f);
        }
        yield return new WaitForSeconds(Warning * 0.5f);
    }

    /// <summary>Mage: vanishes, appears somewhere else and lets go of orbs that follow the player.</summary>
    IEnumerator BlinkOrbs(Animal mage, int orbs)
    {
        Arena.Burst(kit.poof, Mouth(mage));
        Vector3 at = mage.transform.localPosition;
        float side = at.x > 0 ? -1 : 1;
        mage.transform.localPosition = new Vector3(side * Random.Range(1.5f, 5.5f), 0, Random.Range(12f, 17f));
        Arena.Burst(kit.poof, Mouth(mage));
        yield return new WaitForSeconds(Warning * 0.5f);
        mage.AttackAnimation();
        yield return new WaitForSeconds(Warning * 0.5f);
        Vector3 from = ShotHeight(Mouth(mage));
        for (int i = 0; i < orbs; i++)
        {
            EnemyShot.Fire(kit.orb, from, Aim(from, (i - (orbs - 1) * 0.5f) * 45f), Speed * 0.8f, damage).Homing(2.2f, 75).Spinning(200);
            yield return new WaitForSeconds(interval);
        }
    }

    /// <summary>Dragon: marks a line through the player and breathes fire along it.</summary>
    IEnumerator FireBreath(Animal dragon, int flames)
    {
        Vector3 from = ShotHeight(Mouth(dragon));
        Vector3 aim = Aim(from);
        const float length = 26;
        Hazard.Strip(kit, from + aim * (length * 0.5f), new Vector2(radius * 2f, length), Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg, Warning, 0);
        yield return new WaitForSeconds(Warning * 0.7f);
        dragon.AttackAnimation();
        yield return new WaitForSeconds(Warning * 0.3f);
        for (int i = 0; i < flames; i++)
        {
            EnemyShot.Fire(kit.fireball, from, Quaternion.Euler(0, Random.Range(-3f, 3f), 0) * aim, Speed, damage).Spinning(400);
            yield return new WaitForSeconds(interval);
        }
    }

    // ---------- bosses ----------

    /// <summary>Bat boss: rings of sound, each with a gap to slip through.</summary>
    IEnumerator SonicRings(Animal bat, int rings)
    {
        const int notes = 13;
        yield return Glide(bat, new Vector3(0, 0.8f, 16), 0.5f);
        int gap = Random.Range(3, notes - 4);
        for (int r = 0; r < rings; r++)
        {
            bat.AttackAnimation();
            yield return new WaitForSeconds(r == 0 ? Warning : interval);
            Vector3 from = ShotHeight(Mouth(bat));
            for (int i = 0; i < notes; i++)
            {
                if (i >= gap && i < gap + 3) continue;
                Vector3 direction = Quaternion.Euler(0, 180 + Mathf.Lerp(-62, 62, i / (notes - 1f)), 0) * Vector3.forward;
                EnemyShot.Fire(kit.sonic, from, direction, Speed, damage);
            }
            gap = Mathf.Clamp(gap + (Random.value < 0.5f ? -3 : 3), 2, notes - 5);
        }
    }

    /// <summary>Plant boss: roots burst out of the road in lines that run at the player.</summary>
    IEnumerator RootSpikes(Animal plant, int lines)
    {
        plant.AttackAnimation();
        Vector3 from = plant.transform.localPosition;
        float aim = Mathf.Atan2(Arena.PlayerPosition.x - from.x, from.z - Arena.PlayerPosition.z) * Mathf.Rad2Deg;
        for (float reach = 3; from.z - reach > -4; reach += radius * 1.7f)
        {
            for (int line = 0; line < lines; line++)
            {
                float turn = (aim + (line - (lines - 1) * 0.5f) * 24f) * Mathf.Deg2Rad;
                Vector3 spot = from + new Vector3(Mathf.Sin(turn), 0, -Mathf.Cos(turn)) * reach;
                if (Mathf.Abs(spot.x) > Arena.HalfWidth + 1) continue;
                Hazard.Circle(kit, spot, radius, Warning, damage).Stays(kit.spike, 0.7f);
            }
            yield return new WaitForSeconds(interval);
        }
    }

    /// <summary>Spider boss: leaps up and crashes down where the shadow stops.</summary>
    IEnumerator Pounce(Animal spider, int leaps)
    {
        Vector3 home = spider.transform.localPosition;
        spider.SetGhost(true);
        for (int i = 0; i < leaps; i++)
        {
            float air = Warning * 1.2f;
            spider.AttackAnimation();
            Hazard mark = Hazard.Circle(kit, Arena.Clamp(Arena.PlayerPosition), radius, air, damage).Follows(air * 0.55f).Bursts(kit.slam, 1.4f);
            Vector3 from = spider.transform.localPosition;
            for (float time = 0; time < air; time += Time.deltaTime)
            {
                float t = time / air;
                Vector3 goal = mark ? mark.transform.localPosition : from;
                spider.transform.localPosition = Vector3.Lerp(from, goal, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 7f);
                yield return null;
            }
            yield return new WaitForSeconds(0.45f); // open to a counter attack
        }
        yield return Glide(spider, home, 0.6f, 4);
        spider.SetGhost(false);
    }

    /// <summary>Mage boss: orbs gather around it and are thrown one after another.</summary>
    IEnumerator OrbHalo(Animal mage, int orbs)
    {
        orbs += 2;
        var halo = new GameObject("Halo").transform;
        halo.SetParent(mage.transform, false);
        halo.localPosition = Vector3.up * 1.8f;
        Destroy(halo.gameObject, Warning + orbs * interval + 1f);
        for (int i = 0; i < orbs; i++)
        {
            float turn = i * Mathf.PI * 2 / orbs;
            Instantiate(kit.orb, halo).transform.localPosition = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0) * 2.1f;
        }
        for (float time = 0; time < Warning; time += Time.deltaTime)
        {
            halo.Rotate(0, 0, 220 * Time.deltaTime);
            halo.localScale = Vector3.one * Mathf.Clamp01(time / 0.3f);
            yield return null;
        }
        for (int i = 0; i < orbs; i++)
        {
            mage.AttackAnimation();
            Transform orb = halo.GetChild(halo.childCount - 1);
            Vector3 from = ShotHeight(Arena.Root.InverseTransformPoint(orb.position));
            orb.SetParent(null);
            Destroy(orb.gameObject);
            EnemyShot.Fire(kit.orb, from, Aim(from), Speed, damage).Spinning(300);
            yield return new WaitForSeconds(interval);
        }
    }

    /// <summary>Mage boss: circles that chase the player, stop, and strike.</summary>
    IEnumerator StarColumns(Animal mage, int strikes)
    {
        for (int i = 0; i < strikes; i++)
        {
            mage.AttackAnimation();
            Vector3 spot = Arena.PlayerPosition + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(0f, 4f));
            Hazard.Circle(kit, Arena.Clamp(spot), radius, Warning, damage).Follows(Warning * 0.55f)
                .Thrown(kit.orb, new Vector3(spot.x, 16, spot.z + 4)).Bursts(kit.magicBurst, 1.2f);
            yield return new WaitForSeconds(interval);
        }
        yield return new WaitForSeconds(Warning * 0.5f);
    }

    /// <summary>Dragon boss: burns the road lane by lane. The lane it has just finished with is safe.</summary>
    IEnumerator FireSweep(Animal dragon, int sweeps)
    {
        const int lanes = 5;
        const float width = Arena.HalfWidth * 2f / lanes;
        yield return Glide(dragon, new Vector3(0, 0, 17), 0.5f);
        bool fromLeft = Arena.PlayerPosition.x > 0; // start on the far side
        for (int s = 0; s < Mathf.Min(2, sweeps); s++)
        {
            dragon.AttackAnimation();
            for (int i = 0; i < lanes; i++)
            {
                float x = -Arena.HalfWidth + width * ((fromLeft ? i : lanes - 1 - i) + 0.5f);
                Hazard.Strip(kit, new Vector3(x, 0, 5), new Vector2(width, 18), 0, Warning, damage);
                dragon.StartCoroutine(BurnLane(x));
                yield return new WaitForSeconds(interval);
            }
            yield return new WaitForSeconds(Warning + 0.3f);
            fromLeft = !fromLeft;
        }
    }

    IEnumerator BurnLane(float x)
    {
        yield return new WaitForSeconds(Warning);
        for (float z = 13; z > -4; z -= 4) Arena.Burst(kit.fireBurst, new Vector3(x, 0.5f, z));
    }

    /// <summary>Dragon boss: walls of fire with one gap, never far from the last one.</summary>
    IEnumerator FlameWall(Animal dragon, int walls)
    {
        const float step = 1.55f, gapWidth = 4.4f;
        float gap = Mathf.Clamp(Arena.PlayerPosition.x + Random.Range(-3f, 3f), -4.5f, 4.5f);
        for (int w = 0; w < walls; w++)
        {
            dragon.AttackAnimation();
            yield return new WaitForSeconds(w == 0 ? Warning : interval);
            float z = dragon.transform.localPosition.z - 1;
            for (float x = -Arena.HalfWidth; x <= Arena.HalfWidth; x += step)
            {
                if (Mathf.Abs(x - gap) < gapWidth * 0.5f) continue;
                EnemyShot.Fire(kit.fireball, new Vector3(x, 1, z), Vector3.back, Speed, damage).Spinning(300);
            }
            gap = Mathf.Clamp(gap + (gap > 0 ? -1 : 1) * Random.Range(2.5f, 5f), -4.5f, 4.5f);
        }
    }
}
