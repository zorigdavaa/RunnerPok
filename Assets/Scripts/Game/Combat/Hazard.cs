using System.Collections;
using UnityEngine;
using ZPackage;

/// <summary>A marked patch of road: it fills up as a warning, then hurts the player if they are still standing on it.</summary>
public class Hazard : MonoBehaviour
{
    const float MarkHeight = 0.07f;
    const float LingerHitPause = 0.8f;

    AttackKit kit;
    Vector2 halfSize;
    bool round;
    float warning, damage;
    SpriteRenderer edge, fill;

    GameObject burst, lobbed, standing;
    Vector3 lobbedFrom;
    float linger, slow = 1f, followFor, burstScale = 1f;

    public static Hazard Circle(AttackKit kit, Vector3 local, float radius, float warning, float damage)
    {
        return Create(kit, local, new Vector2(radius, radius), 0, true, warning, damage);
    }

    public static Hazard Strip(AttackKit kit, Vector3 centre, Vector2 size, float yaw, float warning, float damage)
    {
        return Create(kit, centre, size * 0.5f, yaw, false, warning, damage);
    }

    static Hazard Create(AttackKit kit, Vector3 local, Vector2 halfSize, float yaw, bool round, float warning, float damage)
    {
        var hazard = new GameObject("Hazard").AddComponent<Hazard>();
        hazard.transform.SetParent(Arena.Root, false);
        hazard.transform.localPosition = new Vector3(local.x, 0, local.z);
        hazard.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        hazard.kit = kit;
        hazard.halfSize = halfSize;
        hazard.round = round;
        hazard.warning = warning;
        hazard.damage = damage;
        return hazard;
    }

    /// <summary>An effect played when it goes off.</summary>
    public Hazard Bursts(GameObject effect, float scale = 1f) { burst = effect; burstScale = scale; return this; }
    /// <summary>A model thrown in an arc that lands as the warning ends.</summary>
    public Hazard Thrown(GameObject model, Vector3 fromLocal) { lobbed = model; lobbedFrom = fromLocal; return this; }
    /// <summary>A model that stands here after it goes off, still hurting (and slowing) for a while.</summary>
    public Hazard Stays(GameObject model, float seconds, float slowTo = 1f) { standing = model; linger = seconds; slow = slowTo; return this; }
    /// <summary>Tracks the player for the first part of the warning.</summary>
    public Hazard Follows(float seconds) { followFor = seconds; return this; }

    IEnumerator Start()
    {
        edge = Mark(round ? kit.circle : kit.strip, 0);
        fill = Mark(round ? kit.circleFill : kit.strip, 1);
        Color tint = kit.warningColor;
        edge.color = tint;
        Transform flying = lobbed ? Instantiate(lobbed, transform.parent).transform : null;

        for (float time = 0; time < warning; time += Time.deltaTime)
        {
            if (!Arena.Fighting) { if (flying) Destroy(flying.gameObject); Destroy(gameObject); yield break; }
            float t = time / warning;
            if (time < followFor)
            {
                Vector3 goal = Arena.Clamp(Arena.PlayerPosition);
                goal.y = 0;
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, goal, 14f * Time.deltaTime);
            }
            SetFill(t);
            tint.a = kit.warningColor.a * (0.28f + 0.3f * t);
            fill.color = tint;
            if (flying)
            {
                Vector3 at = Vector3.Lerp(lobbedFrom, transform.localPosition, t);
                at.y += Mathf.Sin(t * Mathf.PI) * 5f;
                flying.localPosition = at;
                flying.Rotate(260 * Time.deltaTime, 140 * Time.deltaTime, 0);
            }
            yield return null;
        }
        if (flying) Destroy(flying.gameObject);
        edge.enabled = fill.enabled = false;
        Arena.Burst(burst, transform.localPosition + Vector3.up * 0.4f, burstScale);
        bool hit = HitPlayer();
        if (linger <= 0) { Destroy(gameObject); yield break; }

        Transform model = standing ? Instantiate(standing, transform).transform : null;
        Vector3 fullSize = model ? model.localScale : Vector3.one;
        float nextHit = hit ? LingerHitPause : 0;
        for (float time = 0; time < linger && Arena.Fighting; time += Time.deltaTime)
        {
            if (model) model.localScale = fullSize * Mathf.Clamp01(Mathf.Min(time / 0.12f, (linger - time) / 0.2f));
            if (slow < 1f && Contains(Arena.PlayerPosition)) Z.Player.Movement.SlowDown(slow, 0.25f);
            nextHit -= Time.deltaTime;
            if (nextHit <= 0 && HitPlayer()) nextHit = LingerHitPause;
            yield return null;
        }
        Destroy(gameObject);
    }

    bool HitPlayer()
    {
        if (damage <= 0 || !Contains(Arena.PlayerPosition)) return false;
        Arena.HurtPlayer(damage);
        return true;
    }

    bool Contains(Vector3 local)
    {
        Vector3 inside = Quaternion.Inverse(transform.localRotation) * (local - transform.localPosition);
        if (round) return new Vector2(inside.x, inside.z).magnitude < halfSize.x;
        return Mathf.Abs(inside.x) < halfSize.x && Mathf.Abs(inside.z) < halfSize.y;
    }

    SpriteRenderer Mark(Sprite sprite, int order)
    {
        var mark = new GameObject("Mark").AddComponent<SpriteRenderer>();
        mark.transform.SetParent(transform, false);
        mark.transform.localPosition = Vector3.up * (MarkHeight + order * 0.01f);
        mark.transform.localRotation = Quaternion.Euler(90, 0, 0);
        mark.sprite = sprite;
        mark.sortingOrder = order;
        if (round) mark.transform.localScale = Vector3.one * (halfSize.x * 2f / sprite.bounds.size.x);
        else { mark.drawMode = SpriteDrawMode.Sliced; mark.size = halfSize * 2f; }
        return mark;
    }

    void SetFill(float t)
    {
        if (round) fill.transform.localScale = Vector3.one * (halfSize.x * 2f / fill.sprite.bounds.size.x * Mathf.Max(0.05f, t));
        else fill.size = new Vector2(halfSize.x * 2f * Mathf.Max(0.05f, t), halfSize.y * 2f);
    }
}
