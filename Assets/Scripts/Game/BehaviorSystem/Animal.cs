using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZPackage;
using Random = UnityEngine.Random;

/// <summary>How an enemy moves about between attacks.</summary>
public enum MoveStyle { Flutter, Strafe, Hop, Skitter, Drift, Prowl }

public class Animal : Enemy
{
    public List<GameObject> ProjectilePfs;
    public AnimalAnim animationController;
    public MovementForgeRun movement;
    [SerializeField] float idleSpeed = -1;
    public List<BaseAttackPattern> Patterns;
    public GameObject Rewards;
    [Header("Fighting")]
    public MoveStyle moveStyle;
    public float moveSpeed = 4;
    public bool isBoss;
    [Tooltip("Seconds between attacks on the first level.")]
    public Vector2 attackCoolDownRange = new Vector2(3, 5);

    public static event Action<Animal> Died;
    static readonly List<Animal> engaged = new List<Animal>();

    const float HalfWidth = 6.5f;
    const float NearZ = 11f, FarZ = 18f;
    const float AngryBelow = 0.5f;
    const float AngryPause = 0.65f;

    /// <summary>A boss under half health attacks more often and with more shots.</summary>
    public bool Angry { get; private set; }
    bool Attacking => action != null;
    bool InArena => transform.parent == Z.Player.Movement.playerParent;

    Coroutine action;
    Collider body;
    Animator animator;
    float attackTimer;
    int lastPattern = -1;
    Vector3 home, goal, hopFrom;
    float clock, restTime, hopTime;
    float frozenFor, chilledFor;

    private void Start()
    {
        if (Stats == null)
        {
            Stats = GetComponent<CharacterStats>();
        }
        body = GetComponent<Collider>();
        animator = animationController.GetComponent<Animator>();
        float tougher = Z.LS.LastInstLvl.HealthMultiplier;
        if (isBoss) tougher = Difficulty.BossHealth(tougher);
        Stats.Health.AddToMax(Stats.Health.GetMax() * (tougher - 1f));
        clock = Random.Range(0f, 10f);
        attackTimer = Random.Range(1f, 2.5f);
        goal = home = new Vector3(Mathf.Clamp(transform.localPosition.x, -5f, 5f), 0, isBoss ? 16f : Random.Range(NearZ + 1, FarZ - 1));
    }

    void OnDisable() => engaged.Remove(this);

    private void Update()
    {
        if (!IsAlive || !InArena) return;
        if (!engaged.Contains(this))
        {
            engaged.Add(this);
            rb.useGravity = false; // from here on its height is part of how it moves
        }
        rb.linearVelocity = Vector3.zero;

        if (frozenFor > 0)
        {
            frozenFor -= Time.deltaTime;
            if (frozenFor <= 0) animator.speed = 1;
            return;
        }
        if (Attacking) return;

        chilledFor -= Time.deltaTime;
        float pace = chilledFor > 0 ? 0.5f : 1f;
        Wander(pace);
        attackTimer -= Time.deltaTime * pace;
        if (attackTimer < 0) TryAttack();
    }

    // ---------- attacking ----------

    void TryAttack()
    {
        int busy = 0;
        foreach (Animal other in engaged) if (other.Attacking) busy++;
        if (Patterns.Count == 0 || busy >= Difficulty.Attackers(GameManager.Instance.Level))
        {
            attackTimer = Random.Range(0.2f, 0.6f);
            return;
        }
        int pick = Random.Range(0, Patterns.Count);
        if (pick == lastPattern) pick = (pick + 1) % Patterns.Count;
        lastPattern = pick;
        BaseAttackPattern pattern = Patterns[pick];
        float pause = Random.Range(attackCoolDownRange.x, attackCoolDownRange.y) * Difficulty.Pause(GameManager.Instance.Level);
        attackTimer = (Angry ? pause * AngryPause : pause) + pattern.GetCoolDown();
        action = StartCoroutine(pattern.Pattern(this, () =>
        {
            action = null;
            goal = transform.localPosition;
            restTime = 0.3f;
        }));
    }

    void StopAttack()
    {
        StopAllCoroutines(); // an attack is made of nested coroutines
        action = null;
        SetGhost(false);
    }

    /// <summary>Shots still hit a ghost, but it passes through the player instead of pushing them.</summary>
    public void SetGhost(bool on)
    {
        if (body) body.isTrigger = on;
    }

    internal void AttackAnimation()
    {
        animationController.Attack();
    }

    // ---------- moving ----------

    void Wander(float pace)
    {
        float step = Time.deltaTime * pace;
        clock += step;
        float speed = moveSpeed * (Angry ? 1.35f : 1f);
        Vector3 at = transform.localPosition;
        float height = 0;
        switch (moveStyle)
        {
            case MoveStyle.Flutter: // loops around its own spot
                goal = home + new Vector3(Mathf.Sin(clock * 1.7f) * 3f, 0, Mathf.Sin(clock * 3.4f) * 1.6f);
                height = 0.6f + Mathf.Sin(clock * 2.6f) * 0.4f;
                break;
            case MoveStyle.Strafe: // keeps the player in its sights
                goal = new Vector3(Arena.PlayerPosition.x + Mathf.Sin(clock * 1.1f + home.x) * 2.5f, 0, home.z);
                height = 0.5f + Mathf.Sin(clock * 3f) * 0.25f;
                break;
            case MoveStyle.Drift: // slides away from the player's line of fire
                goal = new Vector3(Mathf.Sin(clock * 0.9f) * 5f, 0, home.z + Mathf.Cos(clock * 0.7f) * 1.5f);
                if (Mathf.Abs(goal.x - Arena.PlayerPosition.x) < 1.5f) goal.x += goal.x > Arena.PlayerPosition.x ? 2f : -2f;
                height = 0.25f + Mathf.Sin(clock * 2f) * 0.15f;
                break;
            case MoveStyle.Prowl: // paces from side to side, coming closer in the middle
                goal = new Vector3(Mathf.Sin(clock * 0.8f) * 5f, 0, home.z - Mathf.Cos(clock * 1.6f) * 2f);
                break;
            case MoveStyle.Skitter: // sudden dashes with short stops
                restTime -= step;
                if (restTime <= 0)
                {
                    goal = new Vector3(Random.Range(-HalfWidth, HalfWidth), 0, Random.Range(NearZ, FarZ));
                    restTime = Random.Range(0.7f, 1.4f);
                }
                break;
            case MoveStyle.Hop:
                HopAlong(step);
                return;
        }
        goal = KeepApart(goal);
        Vector3 next = Vector3.MoveTowards(new Vector3(at.x, 0, at.z), goal, speed * step);
        next.y = Mathf.MoveTowards(at.y, height, 4f * step);
        transform.localPosition = next;
        animationController.SetSpeed((goal - next).sqrMagnitude > 0.3f ? 1 : idleSpeed);
    }

    void HopAlong(float step)
    {
        const float hopSeconds = 0.55f;
        if (hopTime > 0)
        {
            hopTime -= step;
            float t = 1f - Mathf.Clamp01(hopTime / hopSeconds);
            transform.localPosition = Vector3.Lerp(hopFrom, goal, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.8f);
            return;
        }
        restTime -= step;
        if (restTime > 0) return;
        hopFrom = transform.localPosition;
        hopFrom.y = 0;
        float side = Random.Range(2f, 4f) * (Random.value < 0.5f ? -1 : 1);
        if (Mathf.Abs(hopFrom.x + side) > HalfWidth - 1) side = -side;
        goal = KeepApart(new Vector3(hopFrom.x + side, 0, Random.Range(NearZ, FarZ)));
        hopTime = hopSeconds;
        restTime = Random.Range(1f, 1.8f);
    }

    Vector3 KeepApart(Vector3 wanted)
    {
        foreach (Animal other in engaged)
        {
            if (other == this) continue;
            Vector3 gap = wanted - other.transform.localPosition;
            gap.y = 0;
            if (gap.magnitude < 2.6f) wanted += (gap.sqrMagnitude < 0.01f ? Vector3.right : gap.normalized) * (2.6f - gap.magnitude);
        }
        wanted.x = Mathf.Clamp(wanted.x, -HalfWidth, HalfWidth);
        wanted.z = Mathf.Clamp(wanted.z, NearZ - 1, FarZ + 2);
        return wanted;
    }

    // ---------- what the player's skills do to it ----------

    /// <summary>Stops an enemy cold. A boss is only slowed.</summary>
    public void Freeze(float seconds)
    {
        if (!IsAlive) return;
        if (isBoss) { chilledFor = Mathf.Max(chilledFor, seconds * 1.5f); return; }
        StopAttack();
        frozenFor = Mathf.Max(frozenFor, seconds);
        Vector3 at = transform.localPosition;
        transform.localPosition = new Vector3(Mathf.Clamp(at.x, -HalfWidth, HalfWidth), 0, Mathf.Clamp(at.z, 4f, FarZ + 2));
        goal = transform.localPosition;
        hopTime = 0;
        animator.speed = 0;
    }

    public override void TakeDamage(DamageData data)
    {
        if (!IsAlive) return; // it can only die once
        float before = Stats.Health.GetValue();
        base.TakeDamage(data);
        PlayerFeel.EnemyHit(this, before - Stats.Health.GetValue());
        CheckAngry();
    }

    public override void TakeDamage(float amount)
    {
        if (!IsAlive) return; // it can only die once
        float before = Stats.Health.GetValue();
        base.TakeDamage(amount);
        PlayerFeel.EnemyHit(this, before - Stats.Health.GetValue());
        CheckAngry();
    }

    void CheckAngry()
    {
        if (isBoss && IsAlive && !Angry && Stats.Health.GetPercent() < AngryBelow)
        {
            Angry = true;
            attackTimer = Mathf.Min(attackTimer, 0.8f);
            animationController.Taunt();
            EnemyStatus.For(this).Refresh();
        }
    }

    public override void Die()
    {
        StopAttack();
        engaged.Remove(this);
        animator.speed = 1;
        base.Die();
        Died?.Invoke(this);
        PlayerFeel.EnemyDown(this);
        transform.SetParent(null);
        StartCoroutine(FallDown());
        animationController.Die();
        movement?.Cancel();
        if (Rewards)
        {
            GameObject InsReward = Instantiate(Rewards, transform.position, Quaternion.identity, Z.Player.ForwardTransForm);
            BaseCollectAble[] CollectAbles = InsReward.GetComponentsInChildren<BaseCollectAble>();
            WaitAndCall(2, () =>
            {
                foreach (var item in CollectAbles)
                {
                    if (item)
                    {

                        item.GotoPosAndAdd();
                    }
                }
            });
        }
        else
        {
            Z.Player.TakeCoin(transform);
        }
        // rb.isKinematic = true;
    }

    IEnumerator FallDown()
    {
        float road = Z.Player.Movement.playerParent.position.y;
        while (transform.position.y > road)
        {
            transform.position = new Vector3(transform.position.x, Mathf.MoveTowards(transform.position.y, road, 9f * Time.deltaTime), transform.position.z);
            yield return null;
        }
    }
}
