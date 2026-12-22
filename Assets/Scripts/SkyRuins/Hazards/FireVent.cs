using UnityEngine;

/// <summary>A floor vent that flickers as a warning, burns for a moment and goes out again.</summary>
public class FireVent : MonoBehaviour
{
    public Transform flame;
    public Collider burn;
    public float cycle = 2.6f;
    [Tooltip("Where in the cycle it starts, 0 to 1. Vents half a cycle apart take turns.")]
    [Range(0, 1)] public float phase;

    // Parts of one cycle: out, warning flicker, burning.
    const float WarnAt = 0.34f, BurnAt = 0.55f, FadeAt = 0.93f;
    float clock;

    void OnEnable() => clock = phase * cycle;

    void Update()
    {
        if (!flame) return;
        clock += Time.deltaTime;
        float t = Mathf.Repeat(clock / cycle, 1f);
        float size;
        if (t < WarnAt) size = 0;
        else if (t < BurnAt) size = 0.14f + 0.08f * Mathf.Sin(clock * 45f);
        else if (t < FadeAt) size = Mathf.Min(1f, 0.2f + (t - BurnAt) * 14f);
        else size = Mathf.InverseLerp(1f, FadeAt, t);

        burn.enabled = size > 0.6f;
        float wobble = 1f + 0.08f * Mathf.Sin(clock * 23f);
        flame.localScale = new Vector3(Mathf.Lerp(0.5f, 1f, size), Mathf.Max(0.001f, size * wobble), Mathf.Lerp(0.5f, 1f, size));
        flame.localRotation = Quaternion.Euler(0, Mathf.Sin(clock * 9f) * 14f, 0);
    }
}
