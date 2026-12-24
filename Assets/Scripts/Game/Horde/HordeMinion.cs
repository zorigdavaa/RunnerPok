using UnityEngine;

/// <summary>
/// One of the crowd. It has no animator: it shows baked frames, and HordeCrowd moves all of them together.
/// Being an Enemy, every weapon and skill can hit it.
/// </summary>
public class HordeMinion : Enemy
{
    public enum Mode { Walk, Windup, Leap, Rest, Flung }

    const float FlashSeconds = 0.08f;
    static readonly int Tint = Shader.PropertyToID("_Color");
    static readonly Color Flashing = new Color(2.6f, 2.6f, 2.6f), Ice = new Color(0.55f, 0.85f, 1f), Warning = new Color(1.5f, 0.75f, 0.7f);
    static MaterialPropertyBlock block;

    public HordeSettings.Kind Kind { get; private set; }

    // moved by HordeCrowd
    internal Mode mode;
    internal float modeTime, phase, frozenFor, shotTimer;
    internal Vector3 velocity, knock, leapFrom, leapTo, spin;
    internal Hazard mark;

    HordeCrowd crowd;
    MeshFilter shape;
    MeshRenderer skin;
    CapsuleCollider body;
    Transform figure;
    float flashFor, swell, clock;
    Color shown = Color.white;
    Mesh frame;

    public static HordeMinion Create(HordeCrowd crowd)
    {
        var made = new GameObject("Minion") { layer = LayerMask.NameToLayer("Bot") };
        made.SetActive(false);
        made.transform.SetParent(Arena.Root, false);
        var moving = made.AddComponent<Rigidbody>();
        moving.isKinematic = true;
        moving.useGravity = false;
        var minion = made.AddComponent<HordeMinion>();
        minion.crowd = crowd;
        minion.Stats = made.AddComponent<CharacterStats>();
        minion.body = made.AddComponent<CapsuleCollider>();
        minion.body.isTrigger = true; // shots hit it, but it never pushes the player
        minion.figure = new GameObject("Figure").transform;
        minion.figure.SetParent(made.transform, false);
        minion.shape = minion.figure.gameObject.AddComponent<MeshFilter>();
        minion.skin = minion.figure.gameObject.AddComponent<MeshRenderer>();
        minion.skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return minion;
    }

    public void Appear(HordeSettings.Kind kind, float health, Vector3 local)
    {
        Kind = kind;
        name = kind.name;
        Stats.Health = new StatMax(health);
        Stats.Armor = new Stat();
        skin.sharedMaterial = kind.material;
        body.radius = kind.radius;
        body.height = 2f * kind.size;
        body.center = Vector3.up * kind.size;
        body.enabled = true;
        // a burn from its last life must not carry over
        if (TryGetComponent(out EnemyStatus status)) Destroy(status);
        mode = Mode.Walk;
        modeTime = 0;
        phase = Random.value * 10f;
        clock = Random.value;
        velocity = knock = Vector3.zero;
        frozenFor = flashFor = swell = 0;
        shotTimer = Random.Range(1.5f, 4f);
        mark = null;
        transform.localPosition = local;
        transform.localRotation = Quaternion.Euler(0, 180, 0);
        figure.localPosition = Vector3.zero;
        figure.localRotation = Quaternion.identity;
        figure.localScale = Vector3.one * kind.size;
        gameObject.SetActive(true);
        Show(Color.white);
    }

    public void Vanish()
    {
        DropMark();
        gameObject.SetActive(false);
    }

    public void DropMark()
    {
        if (mark) Destroy(mark.gameObject);
        mark = null;
    }

    public void Freeze(float seconds)
    {
        if (!IsAlive) return;
        frozenFor = Mathf.Max(frozenFor, Kind.elite ? seconds * 0.4f : seconds);
        DropMark();
        if (mode == Mode.Windup) mode = Mode.Walk;
    }

    // ---------- being hit ----------

    public override void TakeDamage(DamageData data) => Hurt(data.damage * data.Type.GetEffectiveMultiplier(_Element));
    public override void TakeDamage(float amount) => Hurt(-amount);

    void Hurt(float damage)
    {
        if (!IsAlive || damage <= 0) return;
        Stats.Health.AddValue(-damage);
        PlayerFeel.CrowdHit(transform.position + Vector3.up * (1.6f * Kind.size), damage, Kind.elite);
        if (IsAlive)
        {
            flashFor = FlashSeconds;
            swell = 1;
            return;
        }
        crowd.Killed(this);
    }

    /// <summary>Called by the crowd: from here on it is only a body flying through the air.</summary>
    public void Fling(Vector3 speed)
    {
        DropMark();
        body.enabled = false;
        mode = Mode.Flung;
        modeTime = 0;
        velocity = speed;
        spin = Random.onUnitSphere * Random.Range(500f, 900f);
        flashFor = FlashSeconds;
        Ondeath?.Invoke(this, System.EventArgs.Empty);
    }

    // hides Character's: with a hundred of them, looking up a component for every touch is a waste
    void OnTriggerEnter(Collider other) { }

    // ---------- looks ----------

    /// <summary>Picks the frame, tint and size for this moment. "height" lifts the figure off the road.</summary>
    public void Draw(float step, float height)
    {
        flashFor -= step;
        swell = Mathf.MoveTowards(swell, 0, step * 6f);
        bool attacking = mode == Mode.Windup || mode == Mode.Leap;
        if (frozenFor <= 0) clock += step;
        Mesh[] frames = attacking && Kind.attack.Length > 0 ? Kind.attack : Kind.move;
        float along = attacking ? Mathf.Clamp01(modeTime / (Kind.warning + 0.25f)) * 0.999f : Mathf.Repeat(clock / Kind.moveSeconds, 1f);
        Mesh wanted = frames[(int)(along * frames.Length) % frames.Length];
        if (wanted != frame) shape.sharedMesh = frame = wanted;

        if (mode == Mode.Flung)
        {
            figure.Rotate(spin * step, Space.Self);
            figure.localScale = Vector3.one * (Kind.size * Mathf.Clamp01((HordeCrowd.FlightSeconds - modeTime) / 0.25f));
        }
        else
        {
            figure.localPosition = Vector3.up * height;
            figure.localScale = Vector3.one * (Kind.size * (1f + 0.22f * Mathf.Sin(swell * Mathf.PI)));
        }
        bool blink = mode == Mode.Windup && Mathf.Repeat(modeTime * 6f, 1f) < 0.5f;
        Show(flashFor > 0 ? Flashing : frozenFor > 0 ? Ice : blink ? Warning : Color.white);
    }

    void Show(Color color)
    {
        if (color == shown) return;
        shown = color;
        // no block at all in its plain colour, so that most of the crowd is drawn in one batch
        if (color == Color.white) { skin.SetPropertyBlock(null); return; }
        block ??= new MaterialPropertyBlock();
        block.SetColor(Tint, color);
        skin.SetPropertyBlock(block);
    }
}
