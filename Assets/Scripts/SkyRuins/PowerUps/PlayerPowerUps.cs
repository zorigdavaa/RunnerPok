using System.Collections.Generic;
using UnityEngine;
using ZPackage;

/// <summary>
/// Runs the power-up the player is holding. Added to the player on the first pickup.
/// Only one timed power-up runs at a time; a new one replaces the old.
/// </summary>
public class PlayerPowerUps : MonoBehaviour
{
    const float CoinPullSpeed = 45f;
    const float SmashReach = 3.4f;

    static readonly Collider[] hits = new Collider[64];

    Player player;
    AudioSource audioSource;
    PowerUpRing ring;
    TrailRenderer[] trails;
    readonly List<Transform> pulledCoins = new List<Transform>();
    float remaining, fullTime;

    public PowerUpData Active { get; private set; }

    public static PlayerPowerUps For(Player player)
    {
        var existing = player.GetComponent<PlayerPowerUps>();
        return existing ? existing : player.gameObject.AddComponent<PlayerPowerUps>();
    }

    void Awake()
    {
        player = GetComponent<Player>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        player.OnStateChanged += OnPlayerStateChanged;
        player.OnBeforeDamdageTaken += BlockDamageWhileDashing;
    }

    void OnDestroy()
    {
        if (player)
        {
            player.OnStateChanged -= OnPlayerStateChanged;
            player.OnBeforeDamdageTaken -= BlockDamageWhileDashing;
        }
    }

    public void Collect(PowerUpData data)
    {
        SpawnEffect(data.pickupEffect, player.transform.position + Vector3.up);
        Play(data.pickupSound);

        if (data.kind == PowerUpKind.Heart)
        {
            Heal(data.amount);
            return;
        }
        if (data.kind == PowerUpKind.SmashDash && player.GetState() != PlayerState.Obs)
        {
            return; // nothing to smash in a fight, and fights set their own pace
        }

        End();
        Active = data;
        remaining = fullTime = data.duration * (1f + PlayerProfile.Bonus(StatKind.PowerTime) / 100f);
        ShowRing(data);
        if (data.kind == PowerUpKind.SmashDash)
        {
            StartDash(data);
        }
    }

    void Update()
    {
        if (!Active)
        {
            return;
        }
        remaining -= Time.deltaTime;
        if (remaining <= 0 || !player.IsAlive)
        {
            End();
            return;
        }
        ring.SetRemaining(remaining / fullTime);
        if (Active.kind == PowerUpKind.CoinMagnet)
        {
            PullCoins(Active.amount);
        }
    }

    void FixedUpdate()
    {
        if (Active && Active.kind == PowerUpKind.SmashDash)
        {
            SmashAhead();
        }
    }

    void End()
    {
        if (!Active)
        {
            return;
        }
        bool wasDashing = Active.kind == PowerUpKind.SmashDash;
        Active = null;
        pulledCoins.Clear();
        ring.Hide();
        if (wasDashing)
        {
            StopDash();
        }
    }

    void OnPlayerStateChanged(object sender, PlayerState state)
    {
        bool dashOutsideRun = Active && Active.kind == PowerUpKind.SmashDash && state != PlayerState.Obs;
        if (state == PlayerState.Wait || dashOutsideRun)
        {
            End();
        }
    }

    // ---------------------------------------------------------------- heart
    void Heal(float amount)
    {
        // Not TakeDamage: that would use up a shield charge.
        player.Stats.Health.AddValue(amount);
        player.healthBar.FillHealthBar(player.Stats.Health.GetPercent());
    }

    // ---------------------------------------------------------------- magnet
    void PullCoins(float reach)
    {
        Vector3 chest = player.transform.position + Vector3.up;
        int count = Physics.OverlapSphereNonAlloc(chest, reach, hits, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].TryGetComponent(out Coin coin) && coin.shouldRot && !pulledCoins.Contains(coin.transform))
            {
                pulledCoins.Add(coin.transform);
            }
        }
        // Coins already on their way keep coming even if they fall out of reach.
        for (int i = pulledCoins.Count - 1; i >= 0; i--)
        {
            Transform coin = pulledCoins[i];
            if (!coin || !coin.GetComponent<Coin>().shouldRot)
            {
                pulledCoins.RemoveAt(i);
                continue;
            }
            coin.position = Vector3.MoveTowards(coin.position, chest, CoinPullSpeed * Time.deltaTime);
        }
    }

    // ---------------------------------------------------------------- dash
    void StartDash(PowerUpData data)
    {
        player.Movement.SetSpeed(data.amount);
        if (player.rb.linearVelocity.z < player.Movement.GetSpeed()) // keep a faster boost from a speed strip
        {
            MatchForwardSpeed();
        }
        SetTrails(true, data.color, data.trailMaterial);
    }

    void StopDash()
    {
        SetTrails(false, Color.white);
        if (player.IsAlive)
        {
            player.Movement.SetSpeed(1);
            MatchForwardSpeed();
        }
    }

    /// <summary>
    /// The run code only bleeds extra speed off slowly, so set it directly. Skipped in mid-air
    /// unless it's the player's own jump: a jump pad's launch speed must stay as it is.
    /// </summary>
    void MatchForwardSpeed()
    {
        var movement = player.Movement;
        bool ownJump = movement.movementState == movement.jumpingState;
        if (player.GetState() != PlayerState.Obs || player.rb.isKinematic || !(movement.isGrounded || ownJump))
        {
            return;
        }
        Vector3 velocity = player.rb.linearVelocity;
        velocity.z = movement.GetSpeed();
        player.rb.linearVelocity = velocity;
    }

    void BlockDamageWhileDashing(ref float damage)
    {
        if (Active && Active.kind == PowerUpKind.SmashDash)
        {
            damage = 0;
        }
    }

    void SmashAhead()
    {
        Vector3 centre = player.transform.position + new Vector3(0, 1f, SmashReach * 0.5f);
        Vector3 half = new Vector3(0.75f, 0.95f, SmashReach * 0.5f);
        int count = Physics.OverlapBoxNonAlloc(centre, half, hits, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            GameObject target = SmashTarget(hits[i]);
            if (!target || !target.activeInHierarchy)
            {
                continue;
            }
            Vector3 at = hits[i].ClosestPoint(player.transform.position + new Vector3(0, 1f, 1f));
            target.SetActive(false);
            SpawnEffect(Active.smashEffect, at);
            Play(Active.smashSound);
            PlayerFeel.Smashed();
        }
    }

    static GameObject SmashTarget(Collider hit)
    {
        var whole = hit.GetComponentInParent<Smashable>();
        if (whole)
        {
            return whole.gameObject;
        }
        // The object with the damage script, never a bigger parent: that could be the road.
        return hit.TryGetComponent(out CollisionDamdage damage) ? damage.gameObject : null;
    }

    // ---------------------------------------------------------------- presentation
    void ShowRing(PowerUpData data)
    {
        if (!ring)
        {
            var bar = (RectTransform)player.healthBar.transform;
            ring = Instantiate(data.ring, bar.parent);
            ring.transform.localRotation = bar.localRotation;
            ring.transform.localPosition = bar.localPosition + bar.localRotation * new Vector3(0.82f, 0.06f, 0);
        }
        ring.Show(data);
    }

    void SetTrails(bool on, Color color, Material material = null)
    {
        if (trails == null)
        {
            trails = new TrailRenderer[3];
            for (int i = 0; i < trails.Length; i++)
            {
                var holder = new GameObject("Dash Trail").transform;
                holder.SetParent(transform, false);
                holder.localPosition = new Vector3((i - 1) * 0.45f, i == 1 ? 1.5f : 0.6f, -0.2f);
                var trail = holder.gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = material;
                trail.time = 0.28f;
                trail.minVertexDistance = 0.3f;
                trail.startWidth = 0.34f;
                trail.endWidth = 0f;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trails[i] = trail;
            }
        }
        foreach (var trail in trails)
        {
            trail.startColor = new Color(color.r, color.g, color.b, 0.85f);
            trail.endColor = new Color(1, 1, 1, 0);
            trail.Clear();
            trail.emitting = on;
        }
    }

    static void SpawnEffect(GameObject prefab, Vector3 position)
    {
        if (prefab)
        {
            Destroy(Instantiate(prefab, position, prefab.transform.rotation), 2f);
        }
    }

    void Play(AudioClip clip)
    {
        bool muted = SoundManager.Instance && SoundManager.Instance.IsMuted();
        if (clip && !muted)
        {
            audioSource.PlayOneShot(clip, 0.6f);
        }
    }
}
