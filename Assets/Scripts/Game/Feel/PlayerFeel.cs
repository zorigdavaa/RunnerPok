using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using ZPackage;
using Random = UnityEngine.Random;

/// <summary>
/// Answers what happens in a run with sound, camera, time and motion. Game code only reports what happened;
/// nothing here changes the outcome of a run. The numbers are in the FeelSettings asset.
/// </summary>
public class PlayerFeel : MonoBehaviour
{
    static readonly int[] Scale = { 0, 2, 4, 7, 9, 12 }; // semitones: any run of coins sounds like a tune
    const float MinAirTime = 0.25f;

    static PlayerFeel current;
    /// <summary>Set while burning does its damage, which gets no reaction of its own.</summary>
    public static bool Quiet;
    /// <summary>True while a hit has slowed the game down.</summary>
    public static bool SlowingTime { get; private set; }

    FeelSettings set;
    SoundManager sounds;
    Player player;
    PlayerMovement movement;
    ScreenFeel screen;
    PlayerPowerUps powerUps;
    HitNumbers numbers;
    CinemachineImpulseSource impulse;
    readonly Dictionary<GameObject, ParticleSystem> effects = new Dictionary<GameObject, ParticleSystem>();

    float[] views;
    float viewKick;
    Transform figure;
    Vector3 figureSize;
    float stretch, stretchSpeed;

    BaseMovementState lastState;
    bool wasLaunched, crit;
    float airTime, launchedUntil;
    int coinStep;
    float lastCoin = -10;

    bool Playing => GameManager.Instance.State == GameState.Playing;

    void Awake()
    {
        current = this;
        set = FeelSettings.Instance;
        sounds = SoundManager.Instance;
        player = GetComponent<Player>();
        movement = GetComponent<PlayerMovement>();
        figure = transform.GetChild(0);
        figureSize = figure.localScale;
        screen = ScreenFeel.Create(set.hurtColor);
        numbers = new GameObject("Hit Numbers").AddComponent<HitNumbers>();

        impulse = gameObject.AddComponent<CinemachineImpulseSource>();
        impulse.ImpulseDefinition = new CinemachineImpulseDefinition
        {
            ImpulseChannel = 1,
            ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
            ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Rumble,
            ImpulseDuration = 0.3f
        };
        views = new float[player.cameras.Count];
        for (int i = 0; i < views.Length; i++)
        {
            CinemachineCamera view = player.cameras[i];
            views[i] = view.Lens.FieldOfView;
            if (view.GetComponent<CinemachineImpulseListener>()) continue;
            var listener = view.gameObject.AddComponent<CinemachineImpulseListener>();
            listener.ChannelMask = 1;
            listener.Gain = 1;
            listener.UseCameraSpace = true;
        }

        player.OnShoot += OnShoot;
        player.OnStateChanged += OnStateChanged;
        GameManager.Instance.OnGamePlay += OnGamePlay;
        GameManager.Instance.GameOverEvent += OnGameOver;
        GameManager.Instance.LevelCompleted += OnWon;
        if (sounds) sounds.PlayMusic(sounds.menuMusic);
    }

    void OnDestroy()
    {
        if (SlowingTime) EndSlow(); // time must not stay slow in the next level
        if (current == this) current = null;
    }

    // ---------- what the game reports ----------

    public static void Hurt(float shareOfHealth) { if (current && shareOfHealth > 0.001f) current.OnHurt(); }
    public static void Splash(Vector3 at) { if (current) current.OnSplash(at); }
    public static void PickedUp(Vector3 at) { if (current) current.OnPickedUp(); }
    public static void CoinArrived() { if (current) current.screen.PopCoins(); }
    public static void NextHitIsCrit() { if (current) current.crit = true; }
    public static void EnemyHit(Animal enemy, float damage) { if (current && damage > 0 && !Quiet) current.OnEnemyHit(enemy, damage); }
    public static void EnemyDown(Animal enemy) { if (current) current.OnEnemyDown(enemy); }
    public static void Smashed() { if (current) { current.Shake(current.set.smashShake); current.Slow(current.set.stopSpeed, current.set.killStop); } }

    // the horde: hundreds of hits a minute, so each one gets a small answer and none stops time
    public static void CrowdHit(Vector3 at, float damage, bool big) { if (current && !Quiet) current.OnCrowdHit(at, damage, big); }
    public static void CrowdDown(bool big, int combo) { if (current) current.OnCrowdDown(big, combo); }
    public static void AreaHit(float shake) { if (current) { current.Shake(shake); current.sounds.Play(current.sounds.launch, 0.35f, Random.Range(0.6f, 0.75f), 0.12f); } }
    public static void MegaBlast()
    {
        if (!current) return;
        current.sounds.Duck(1.2f);
        current.sounds.Play(current.sounds.bossDown, 1f, 0.85f);
        current.Shake(current.set.bossShake * 1.2f, 0.9f);
        current.Slow(current.set.bossSlowSpeed, 0.45f);
        current.screen.Flash(Color.white, 0.8f);
        Haptics.Play(150);
    }

    public static void Revived()
    {
        if (!current) return;
        current.sounds.Play(current.sounds.unlock);
        current.screen.Flash(Color.white, 0.5f);
    }

    // ---------- the answers ----------

    void OnGamePlay(object sender, EventArgs e)
    {
        sounds.Play(sounds.go, 0.8f);
        sounds.PlayMusic(sounds.background);
    }

    void OnStateChanged(object sender, PlayerState state)
    {
        if (state == PlayerState.Fight) sounds.PlayMusic(sounds.fightMusic);
        else if (state != PlayerState.Wait) sounds.PlayMusic(sounds.background);
    }

    void OnWon(object sender, LevelCompletedEventArgs e)
    {
        sounds.Duck(2.4f);
        sounds.PlayMusic(sounds.menuMusic);
        Haptics.Play(40);
    }

    void OnGameOver(object sender, EventArgs e)
    {
        sounds.Duck(2f);
        sounds.Play(sounds.gameOver, 0.9f);
        sounds.PlayMusic(sounds.menuMusic);
        Shake(set.hurtShake);
        Haptics.Play(90);
    }

    void OnShoot(object sender, List<Shuriken> blades) => sounds.Play(sounds.Swing, 0.3f, Random.Range(0.92f, 1.08f));

    void OnHurt()
    {
        sounds.Play(sounds.hurt, 0.9f, Random.Range(0.95f, 1.05f), 0.1f);
        Shake(set.hurtShake);
        Slow(set.stopSpeed, set.hurtStop);
        screen.Hurt();
        Haptics.Play(35);
    }

    void OnSplash(Vector3 at)
    {
        sounds.Play(sounds.splash, 0.9f);
        Effect(set.splash, at);
    }

    void OnPickedUp()
    {
        coinStep = Time.time - lastCoin < set.coinChain ? Mathf.Min(coinStep + 1, Scale.Length - 1) : 0;
        lastCoin = Time.time;
        sounds.Play(sounds.coin, 0.45f, Mathf.Pow(2, Scale[coinStep] / 12f));
    }

    void OnEnemyHit(Animal enemy, float damage)
    {
        bool isCrit = crit;
        crit = false;
        if (isCrit) sounds.Play(sounds.crit, 0.7f);
        else sounds.Play(sounds.hit, 0.5f, Random.Range(0.9f, 1.12f));
        numbers.Show(enemy.transform.position + Vector3.up * (enemy.isBoss ? 3.2f : 2f), damage, isCrit);
        if (enemy.IsAlive) EnemyStatus.For(enemy).Struck();
    }

    float nextCrowdNumber, nextCrowdShake;

    void OnCrowdHit(Vector3 at, float damage, bool big)
    {
        bool isCrit = crit;
        crit = false;
        sounds.Play(isCrit ? sounds.crit : sounds.hit, 0.3f, Random.Range(0.9f, 1.15f), 0.07f);
        if (!isCrit && !big && Time.time < nextCrowdNumber) return;
        nextCrowdNumber = Time.time + 0.06f;
        numbers.Show(at, damage, isCrit);
    }

    /// <summary>The longer the combo, the higher the pops climb.</summary>
    void OnCrowdDown(bool big, int combo)
    {
        sounds.Play(sounds.enemyDown, big ? 0.8f : 0.4f, (big ? 0.7f : 0.95f + Mathf.Min(combo, 60) * 0.008f) * Random.Range(0.97f, 1.03f), 0.05f);
        if (Time.time < nextCrowdShake) return;
        nextCrowdShake = Time.time + (big ? 0.05f : 0.15f);
        Shake(set.killShake * (big ? 2f : 0.5f));
    }

    void OnEnemyDown(Animal enemy)
    {
        Vector3 at = enemy.transform.position + Vector3.up;
        if (!enemy.isBoss)
        {
            sounds.Play(sounds.enemyDown, 0.7f, Random.Range(0.92f, 1.08f));
            Effect(set.enemyDown, at);
            Shake(set.killShake);
            Slow(set.stopSpeed, set.killStop);
            return;
        }
        sounds.Duck(1.6f);
        sounds.Play(sounds.bossDown);
        Effect(set.bossDown, at);
        Effect(set.enemyDown, at);
        Shake(set.bossShake, 0.8f);
        Slow(set.bossSlowSpeed, set.bossSlowSeconds);
        screen.Flash(Color.white, 0.6f);
        Haptics.Play(120);
    }

    // ---------- the runner's own moves ----------

    void Update()
    {
        if (!Playing) { lastState = movement.movementState; airTime = 0; return; }

        BaseMovementState state = movement.movementState;
        if (state != lastState)
        {
            if (state == movement.jumpingState) { sounds.Play(sounds.jump, 0.5f, Random.Range(0.95f, 1.05f)); Stretch(set.squash); Dust(); }
            if (state == movement.slideState) { sounds.Play(sounds.slide, 0.5f); Dust(); }
            lastState = state;
        }

        bool launched = movement.JustLaunched;
        if (launched && !wasLaunched)
        {
            sounds.Play(sounds.launch, 0.7f, Random.Range(0.96f, 1.04f));
            Stretch(set.squash * 1.3f);
            launchedUntil = Time.time + 0.9f;
        }
        wasLaunched = launched;

        bool grounded = movement.isGrounded || player.GetState() == PlayerState.Fight;
        if (!grounded) airTime += Time.deltaTime;
        else
        {
            if (airTime > MinAirTime)
            {
                sounds.Play(sounds.land, 0.55f, Random.Range(0.92f, 1.06f));
                Stretch(-set.squash);
                Shake(set.landShake);
                Dust();
            }
            airTime = 0;
        }
        screen.Danger(player.IsAlive && player.Stats.Health.GetPercent() < set.lowHealth);
    }

    void LateUpdate()
    {
        // A spring: overshoots once or twice and settles at its usual size.
        float step = Mathf.Min(Time.deltaTime, 1f / 30f);
        stretchSpeed += (-420f * stretch - 22f * stretchSpeed) * step;
        stretch += stretchSpeed * step;
        float tall = Mathf.Clamp(1f + stretch, 0.6f, 1.5f), wide = 1f / Mathf.Sqrt(tall);
        figure.localScale = Vector3.Scale(figureSize, new Vector3(wide, tall, wide));

        if (!powerUps) powerUps = PlayerPowerUps.For(player);
        PowerUpData power = powerUps.Active;
        bool fast = Playing && (Time.time < launchedUntil || power && power.kind == PowerUpKind.SmashDash);
        viewKick = Mathf.Lerp(viewKick, fast ? set.speedView : 0, 1 - Mathf.Exp(-(fast ? 7f : 3f) * Time.deltaTime));
        for (int i = 0; i < views.Length; i++) player.cameras[i].Lens.FieldOfView = views[i] + viewKick;
    }

    void Stretch(float amount)
    {
        stretch = amount;
        stretchSpeed = 0;
    }

    void Dust() => Effect(set.dust, transform.position);

    // ---------- tools ----------

    void Shake(float metres, float seconds = 0.3f)
    {
        impulse.ImpulseDefinition.ImpulseDuration = seconds;
        impulse.GenerateImpulseWithVelocity(new Vector3(Random.Range(-0.6f, 0.6f), Random.value < 0.5f ? -1 : 1, 0).normalized * metres);
    }

    /// <summary>One copy of each effect is made and then replayed.</summary>
    void Effect(GameObject prefab, Vector3 at)
    {
        if (!prefab) return;
        if (!effects.TryGetValue(prefab, out ParticleSystem effect) || !effect)
        {
            effect = Instantiate(prefab, at, prefab.transform.rotation).GetComponent<ParticleSystem>();
            effects[prefab] = effect;
            if (!effect) return;
        }
        effect.transform.position = at;
        effect.Play(true);
    }

    float slowUntil, slowSpeed;
    void Slow(float speed, float seconds)
    {
        if (SlowingTime)
        {
            // A small stop during a boss's slow fall must not cut it short.
            slowUntil = Mathf.Max(slowUntil, Time.unscaledTime + seconds);
            slowSpeed = Mathf.Max(slowSpeed, speed);
            return;
        }
        if (Time.timeScale != 1f) return; // paused, or the tutorial holds the game
        slowUntil = Time.unscaledTime + seconds;
        slowSpeed = speed;
        SlowingTime = true;
        StartCoroutine(Run());
        IEnumerator Run()
        {
            float set = Time.timeScale = slowSpeed;
            while (Time.unscaledTime < slowUntil)
            {
                yield return null;
                if (Time.timeScale != set) { SlowingTime = false; yield break; } // someone else took over
                set = Time.timeScale = slowSpeed;
            }
            EndSlow();
        }
    }

    static void EndSlow()
    {
        SlowingTime = false;
        Time.timeScale = 1f;
    }
}
