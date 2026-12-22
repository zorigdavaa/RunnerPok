using UnityEngine;

/// <summary>Burning and chilled enemies: damage over time and the colour that shows it.</summary>
public class EnemyStatus : MonoBehaviour
{
    const float TickSeconds = 0.5f;
    static readonly int Tint = Shader.PropertyToID("_Color");
    static readonly Color Fire = new Color(1f, 0.62f, 0.42f), Ice = new Color(0.55f, 0.85f, 1f), Rage = new Color(1f, 0.72f, 0.72f);

    Enemy enemy;
    Renderer[] skins;
    MaterialPropertyBlock block;
    GameObject effect;
    float burnPerSecond, burnFor, tick, chillFor;
    Color shown = Color.white;

    public static EnemyStatus For(Enemy enemy)
    {
        var status = enemy.GetComponent<EnemyStatus>();
        return status ? status : enemy.gameObject.AddComponent<EnemyStatus>();
    }

    void Awake()
    {
        enemy = GetComponent<Enemy>();
        skins = GetComponentsInChildren<SkinnedMeshRenderer>();
        block = new MaterialPropertyBlock();
    }

    /// <summary>A stronger burn replaces a weaker one; burns do not add up.</summary>
    public void Burn(float totalDamage, float seconds, GameObject effectPrefab)
    {
        burnPerSecond = Mathf.Max(burnFor > 0 ? burnPerSecond : 0, totalDamage / seconds);
        burnFor = seconds;
        effect = effectPrefab;
    }

    public void Chill(float seconds) => chillFor = Mathf.Max(chillFor, seconds);

    void Update()
    {
        if (!enemy.IsAlive)
        {
            Show(Color.white);
            enabled = false;
            return;
        }
        chillFor -= Time.deltaTime;
        Refresh();
        if (burnFor <= 0) return;
        burnFor -= Time.deltaTime;
        tick += Time.deltaTime;
        if (tick < TickSeconds) return;
        tick -= TickSeconds;
        PlayerCombat.Effect(effect, transform.position + Vector3.up);
        enemy.TakeDamage(-burnPerSecond * TickSeconds);
    }

    public void Refresh()
    {
        bool angry = enemy is Animal animal && animal.Angry;
        Show(chillFor > 0 ? Ice : burnFor > 0 ? Fire : angry ? Rage : Color.white);
    }

    void Show(Color color)
    {
        if (color == shown) return;
        shown = color;
        foreach (Renderer skin in skins)
        {
            skin.GetPropertyBlock(block);
            block.SetColor(Tint, color);
            skin.SetPropertyBlock(block);
        }
    }
}
