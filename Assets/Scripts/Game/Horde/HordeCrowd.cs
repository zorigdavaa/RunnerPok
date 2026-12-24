using System;
using System.Collections.Generic;
using UnityEngine;
using ZPackage;
using Random = UnityEngine.Random;

/// <summary>Moves the whole crowd: it streams at the player, keeps apart, gets thrown about, and a few at a time attack.</summary>
public class HordeCrowd : MonoBehaviour
{
    public const float FlightSeconds = 0.85f;
    const float HalfWidth = 7.6f, Behind = -4f, SpawnFrom = 25f, SpawnTo = 33f;
    const float Cell = 1.6f;
    const int Columns = 14, Rows = 28;
    const float LeapSeconds = 0.25f, RestSeconds = 0.5f;

    public static HordeCrowd Current { get; private set; }

    /// <summary>The enemy and the arena position it fell at.</summary>
    public event Action<HordeMinion, Vector3> Fell;

    readonly List<HordeMinion> alive = new List<HordeMinion>(), flying = new List<HordeMinion>();
    readonly Stack<HordeMinion> spare = new Stack<HordeMinion>();
    readonly int[] first = new int[Columns * Rows];
    int[] next = new int[128];

    public int Count => alive.Count;
    public readonly List<Animal> Bosses = new List<Animal>();

    HordeSettings set;
    float damageScale = 1;
    Vector3? blastFrom;
    float blastPower;

    void Awake()
    {
        Current = this;
        set = HordeSettings.Instance;
    }

    void OnDestroy() { if (Current == this) Current = null; }

    public void Add(HordeSettings.Kind kind, float health)
    {
        HordeMinion one = spare.Count > 0 ? spare.Pop() : HordeMinion.Create(this);
        alive.Add(one);
        one.Appear(kind, health, new Vector3(Random.Range(-HalfWidth, HalfWidth), 0, Random.Range(SpawnFrom, SpawnTo)));
    }

    // ---------- being hit ----------

    /// <summary>Hurts everything in a circle and throws it outwards. Returns how many were hit.</summary>
    public int Hurt(Vector3 centre, float radius, float damage, float push)
    {
        int hits = HurtMinions(centre, radius, damage, push);
        HurtBosses(at => new Vector2(at.x - centre.x, at.z - centre.z).magnitude < radius + 1.5f, damage);
        return hits;
    }

    /// <summary>The same, but leaves bosses alone.</summary>
    public int HurtMinions(Vector3 centre, float radius, float damage, float push)
    {
        int hits = 0;
        blastFrom = centre;
        blastPower = push;
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            HordeMinion one = alive[i];
            Vector3 gap = one.transform.localPosition - centre;
            gap.y = 0;
            float reach = radius + one.Kind.radius;
            if (gap.sqrMagnitude > reach * reach) continue;
            hits++;
            one.knock += gap.normalized * (push / one.Kind.weight);
            one.TakeDamage(-damage); // may take it out of the list, which is why this runs backwards
        }
        blastFrom = null;
        return hits;
    }

    /// <summary>Hurts everything between two lines across the whole road.</summary>
    public void HurtRows(float from, float to, float damage, float push)
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            Vector3 at = alive[i].transform.localPosition;
            if (at.z < from || at.z >= to) continue;
            blastFrom = new Vector3(at.x, 0, from - 1f);
            blastPower = push;
            alive[i].knock += Vector3.forward * (push / alive[i].Kind.weight);
            alive[i].TakeDamage(-damage);
        }
        blastFrom = null;
        HurtBosses(at => at.z >= from && at.z < to, damage);
    }

    void HurtBosses(Predicate<Vector3> inside, float damage)
    {
        for (int i = Bosses.Count - 1; i >= 0; i--)
        {
            Animal boss = Bosses[i];
            if (boss && boss.IsAlive && inside(boss.transform.localPosition)) boss.TakeDamage(-damage);
        }
    }

    /// <summary>Drags everything nearby towards a point.</summary>
    public void Pull(Vector3 centre, float radius, float speed)
    {
        foreach (HordeMinion one in alive)
        {
            Vector3 gap = centre - one.transform.localPosition;
            gap.y = 0;
            float distance = gap.magnitude;
            if (distance > radius || distance < 0.3f) continue;
            Vector3 inward = gap / distance;
            // a little to the side as well, so that they circle it
            one.transform.localPosition += (inward + Vector3.Cross(Vector3.up, inward) * 0.8f) * (speed / one.Kind.weight * Time.deltaTime);
        }
    }

    /// <summary>The middle of the thickest part of the crowd among a few random picks.</summary>
    public Vector3 Thickest(float radius)
    {
        Vector3 best = Arena.PlayerPosition + new Vector3(Random.Range(-4f, 4f), 0, 9);
        int most = 0;
        for (int pick = 0; pick < 6 && alive.Count > 0; pick++)
        {
            Vector3 at = alive[Random.Range(0, alive.Count)].transform.localPosition;
            if (at.z > 22) continue;
            int near = 0;
            foreach (HordeMinion one in alive) if ((one.transform.localPosition - at).sqrMagnitude < radius * radius) near++;
            if (near <= most) continue;
            most = near;
            best = at;
        }
        best.y = 0;
        return best;
    }

    internal void Killed(HordeMinion one)
    {
        int at = alive.IndexOf(one);
        if (at < 0) return;
        alive[at] = alive[alive.Count - 1];
        alive.RemoveAt(alive.Count - 1);
        flying.Add(one);

        Vector3 place = one.transform.localPosition;
        Vector3 away = place - (blastFrom ?? new Vector3(place.x + Random.Range(-1.5f, 1.5f), 0, place.z - 2f));
        away.y = 0;
        float power = blastFrom.HasValue ? 5f + blastPower * 0.7f : 6f;
        one.Fling(away.normalized * (power * Random.Range(0.7f, 1.2f)) + Vector3.up * Random.Range(8f, 13f));
        Fell?.Invoke(one, place);
    }

    /// <summary>The run is over: attacks stop and what is left dances around.</summary>
    public void Calm()
    {
        foreach (HordeMinion one in alive) { one.DropMark(); if (one.mode != HordeMinion.Mode.Walk) one.mode = HordeMinion.Mode.Walk; }
    }

    // ---------- moving ----------

    void Update()
    {
        float step = Mathf.Min(Time.deltaTime, 0.05f);
        if (step <= 0) return;
        Sort();
        Vector3 player = Arena.PlayerPosition;
        player.y = 0;
        bool fighting = Arena.Fighting;
        for (int i = alive.Count - 1; i >= 0; i--) Move(i, player, fighting, step);
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            HordeMinion one = flying[i];
            one.modeTime += step;
            one.velocity += Vector3.down * (30f * step);
            Vector3 at = one.transform.localPosition + one.velocity * step;
            if (at.y < 0 && Mathf.Abs(at.x) < 9f) { at.y = 0; one.velocity.y *= -0.45f; }
            one.transform.localPosition = at;
            one.Draw(step, 0);
            if (one.modeTime < FlightSeconds) continue;
            one.Vanish();
            spare.Push(one);
            flying.RemoveAt(i);
        }
    }

    void Move(int index, Vector3 player, bool fighting, float step)
    {
        HordeMinion one = alive[index];
        Vector3 at = one.transform.localPosition;
        at.y = 0;
        float height = 0;
        one.frozenFor -= step;
        one.modeTime += step;
        Vector3 toPlayer = player - at;
        float distance = toPlayer.magnitude;
        Vector3 heading = distance > 0.01f ? toPlayer / distance : Vector3.back;

        if (one.frozenFor > 0) one.velocity = Vector3.zero;
        else switch (one.mode)
        {
            case HordeMinion.Mode.Walk:
                float stop = one.Kind.attackKind == HordeAttack.Shoot ? 11f : 2.6f + one.Kind.radius;
                Vector3 side = Vector3.Cross(Vector3.up, heading) * Mathf.Sin(Time.time * 1.3f + one.phase);
                Vector3 wanted = distance > stop ? heading + side * 0.35f : side * 0.6f - heading * (distance < stop - 0.8f ? 0.8f : 0);
                float pace = at.z > 20 ? 2.2f : 1f; // hurries into view
                one.velocity = Vector3.Lerp(one.velocity, wanted * (one.Kind.speed * pace), 1 - Mathf.Exp(-5f * step));
                if (!fighting) one.velocity *= 0.9f;
                break;
            case HordeMinion.Mode.Windup:
                one.velocity = Vector3.zero;
                if (one.modeTime < one.Kind.warning) { height = Mathf.Abs(Mathf.Sin(one.modeTime * 18f)) * 0.15f; break; }
                one.leapFrom = at;
                one.mode = one.Kind.attackKind == HordeAttack.Shoot ? HordeMinion.Mode.Rest : HordeMinion.Mode.Leap;
                if (one.Kind.attackKind == HordeAttack.Shoot) { Shoot(one, at, player); one.modeTime = 0; }
                break;
            case HordeMinion.Mode.Leap:
                // the marked patch goes off as it lands
                float t = Mathf.Clamp01((one.modeTime - one.Kind.warning) / LeapSeconds);
                at = Vector3.Lerp(one.leapFrom, one.leapTo, t);
                height = Mathf.Sin(t * Mathf.PI) * 2.4f;
                if (t >= 1) { one.mode = HordeMinion.Mode.Rest; one.modeTime = 0; one.mark = null; }
                break;
            case HordeMinion.Mode.Rest:
                one.velocity = Vector3.zero;
                if (one.modeTime > RestSeconds) one.mode = HordeMinion.Mode.Walk;
                break;
        }

        if (one.mode != HordeMinion.Mode.Leap)
        {
            Vector3 push = Apart(index, at, one.Kind);
            if (distance < 1.3f + one.Kind.radius) push -= heading * (9f * (1.3f + one.Kind.radius - distance)); // the player wades through
            at += (one.velocity + one.knock + push) * step;
        }
        one.knock *= Mathf.Exp(-6f * step);
        at.x = Mathf.Clamp(at.x, -HalfWidth, HalfWidth);
        at.z = Mathf.Max(at.z, Mathf.Min(player.z, 0) + Behind);
        one.transform.localPosition = at;
        if (one.frozenFor <= 0 && heading != Vector3.zero)
            one.transform.localRotation = Quaternion.Slerp(one.transform.localRotation, Quaternion.LookRotation(heading), 8f * step);
        one.Draw(step, height);
    }

    // ---------- keeping apart ----------

    int CellOf(Vector3 at)
    {
        int column = Mathf.Clamp((int)((at.x + HalfWidth + Cell) / Cell), 0, Columns - 1);
        int row = Mathf.Clamp((int)((at.z - Behind + Cell) / Cell), 0, Rows - 1);
        return row * Columns + column;
    }

    /// <summary>Sorts everyone into squares, so each one only looks at its close neighbours.</summary>
    void Sort()
    {
        if (next.Length < alive.Count) next = new int[alive.Count * 2];
        Array.Fill(first, -1);
        for (int i = 0; i < alive.Count; i++)
        {
            int cell = CellOf(alive[i].transform.localPosition);
            next[i] = first[cell];
            first[cell] = i;
        }
    }

    Vector3 Apart(int index, Vector3 at, HordeSettings.Kind kind)
    {
        Vector3 push = Vector3.zero;
        int cell = CellOf(at), column = cell % Columns, row = cell / Columns;
        for (int r = Mathf.Max(0, row - 1); r <= Mathf.Min(Rows - 1, row + 1); r++)
        for (int c = Mathf.Max(0, column - 1); c <= Mathf.Min(Columns - 1, column + 1); c++)
        for (int other = first[r * Columns + c]; other >= 0; other = next[other])
        {
            if (other == index || other >= alive.Count) continue;
            Vector3 gap = at - alive[other].transform.localPosition;
            gap.y = 0;
            float room = kind.radius + alive[other].Kind.radius;
            float distance = gap.magnitude;
            if (distance >= room) continue;
            Vector3 away = distance > 0.01f ? gap / distance : new Vector3(Mathf.Sin(index), 0, Mathf.Cos(index));
            push += away * ((room - distance) * 7f / kind.weight);
        }
        return Vector3.ClampMagnitude(push, 7f);
    }

    // ---------- attacking ----------

    /// <summary>Lets one of the crowd attack. Everything is announced with a marked patch of road or a wind-up.</summary>
    public void SendAttacker(float scale)
    {
        damageScale = scale;
        if (alive.Count == 0) return;
        Vector3 player = Arena.PlayerPosition;
        for (int pick = 0; pick < 14; pick++)
        {
            HordeMinion one = alive[Random.Range(0, alive.Count)];
            if (one.mode != HordeMinion.Mode.Walk || one.frozenFor > 0) continue;
            Vector3 gap = player - one.transform.localPosition;
            gap.y = 0;
            float reach = one.Kind.attackKind == HordeAttack.Shoot ? 20f : one.Kind.elite ? 11f : 9f;
            if (gap.magnitude > reach) continue;
            one.mode = HordeMinion.Mode.Windup;
            one.modeTime = 0;
            if (one.Kind.attackKind == HordeAttack.Shoot) return;
            one.leapTo = Arena.Clamp(new Vector3(player.x, 0, player.z));
            one.mark = Hazard.Circle(set.kit, one.leapTo, one.Kind.attackRadius, one.Kind.warning + LeapSeconds, one.Kind.damage * damageScale);
            if (one.Kind.attackKind == HordeAttack.Slam) one.mark.Bursts(set.kit.slam, 1.2f);
            return;
        }
    }

    void Shoot(HordeMinion one, Vector3 at, Vector3 player)
    {
        Vector3 aim = player - at;
        aim.y = 0;
        if (aim.sqrMagnitude < 0.01f) return;
        EnemyShot.Fire(set.kit.feather, at + Vector3.up, aim.normalized, 11f, one.Kind.damage * damageScale, 0.4f).Spinning(540);
    }
}
