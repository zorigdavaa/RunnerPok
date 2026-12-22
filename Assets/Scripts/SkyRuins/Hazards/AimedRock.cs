using System.Collections;
using UnityEngine;
using ZPackage;

/// <summary>
/// A rock that falls near the player. A mark on the road runs ahead of the player, stops, and the rock lands there.
/// Drop is called by PlayerNearAnimation on the same object.
/// </summary>
public class AimedRock : MonoBehaviour
{
    public AttackKit kit;
    public float damage = 8;
    [Tooltip("Every third rock aims right at the player. The others land this far to one side, nearest and farthest.")]
    public Vector2 sideways = new Vector2(2.6f, 4.5f);
    public float radius = 1.8f;
    [Tooltip("Seconds from the first mark to the landing.")]
    public float fallTime = 1.35f;
    [Tooltip("Seconds before the landing at which the mark stops moving. This is the time to dodge.")]
    public float dodgeTime = 0.8f;

    const float Height = 24f, RoadEdge = 7f, TimeBetweenRocks = 0.35f;
    static float nextDrop;
    static int dropped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { nextDrop = 0; dropped = 0; }

    SpriteRenderer edge, fill;
    Renderer[] looks;

    static bool Running => Z.Player && Z.Player.IsAlive && Z.Player.GetState() == PlayerState.Obs;

    void Awake()
    {
        GetComponent<Rigidbody>().isKinematic = true;
        foreach (var body in GetComponentsInChildren<Collider>()) body.enabled = false; // the landing does the hitting
        looks = GetComponentsInChildren<Renderer>();
        Show(false);
    }

    void OnDestroy()
    {
        if (edge) Destroy(edge.gameObject);
        if (fill) Destroy(fill.gameObject);
    }

    public void Drop() => StartCoroutine(Fall());

    IEnumerator Fall()
    {
        // A fast player reaches several rocks at once, so they take turns.
        float start = Mathf.Max(Time.time, nextDrop);
        nextDrop = start + TimeBetweenRocks;
        while (Time.time < start) yield return null;

        Tile tile = GetComponentInParent<Tile>();
        Vector3 offset = PickOffset();
        Vector3 spot = Aim(offset, fallTime);
        bool offRoad = tile && spot.z > tile.end.position.z - radius; // would come down on the next tile's obstacles
        if (!Running || offRoad) { Destroy(gameObject); yield break; }

        edge = Mark(kit.circle, 0);
        fill = Mark(kit.circleFill, 1);
        Show(true);
        Vector3 spin = Random.onUnitSphere * 300f;
        for (float time = 0; time < fallTime; time += Time.deltaTime)
        {
            if (!Running) { Destroy(gameObject); yield break; }
            float left = fallTime - time;
            if (left > dodgeTime) spot = Aim(offset, left);
            float t = time / fallTime;
            PlaceMarks(spot, t);
            transform.position = spot + Vector3.up * (Height * (1f - t * t));
            transform.Rotate(spin * Time.deltaTime);
            yield return null;
        }
        Land(spot);
        Destroy(gameObject);
    }

    Vector3 PickOffset()
    {
        if (dropped++ % 3 == 0) return Vector3.zero;
        float side = Random.value < 0.5f ? -1 : 1;
        float x = Random.Range(sideways.x, sideways.y);
        // Near the edge of the road there is only room on the inner side.
        if (Mathf.Abs(Z.Player.transform.position.x + side * x) > RoadEdge) side = -side;
        return new Vector3(side * x, 0, Random.Range(-1.5f, 1.5f));
    }

    /// <summary>Where the player will be in this many seconds, plus the offset.</summary>
    Vector3 Aim(Vector3 offset, float seconds)
    {
        Vector3 player = Z.Player.transform.position;
        float x = Mathf.Clamp(player.x + offset.x, -RoadEdge, RoadEdge);
        float z = player.z + Z.Player.rb.linearVelocity.z * seconds + offset.z;
        var from = new Vector3(x, player.y + 15f, z);
        bool road = Physics.Raycast(from, Vector3.down, out RaycastHit hit, 40f, LayerMask.GetMask("Road"), QueryTriggerInteraction.Ignore);
        return new Vector3(x, road ? hit.point.y : 0, z);
    }

    void Land(Vector3 spot)
    {
        if (kit.slam) Destroy(Instantiate(kit.slam, spot + Vector3.up * 0.3f, kit.slam.transform.rotation), 2.5f);
        Vector3 away = Z.Player.transform.position - spot;
        if (new Vector2(away.x, away.z).magnitude < radius && Mathf.Abs(away.y) < 3f)
            Z.Player.TakeDamage(-damage * Z.LS.LastInstLvl.DamageMultiplier * Difficulty.ObstacleDamage);
    }

    void Show(bool on)
    {
        foreach (var look in looks) look.enabled = on;
    }

    SpriteRenderer Mark(Sprite sprite, int order)
    {
        var mark = new GameObject("Rock Mark").AddComponent<SpriteRenderer>();
        mark.transform.SetParent(transform.parent, true);
        mark.transform.rotation = Quaternion.Euler(90, 0, 0);
        mark.sprite = sprite;
        mark.color = kit.warningColor;
        mark.sortingOrder = order;
        return mark;
    }

    void PlaceMarks(Vector3 spot, float t)
    {
        edge.transform.position = spot + Vector3.up * 0.07f;
        fill.transform.position = spot + Vector3.up * 0.08f;
        edge.transform.localScale = Vector3.one * (radius * 2f / edge.sprite.bounds.size.x);
        fill.transform.localScale = Vector3.one * (radius * 2f / fill.sprite.bounds.size.x * Mathf.Max(0.05f, t));
        Color tint = kit.warningColor;
        tint.a *= 0.28f + 0.3f * t;
        fill.color = tint;
    }
}
