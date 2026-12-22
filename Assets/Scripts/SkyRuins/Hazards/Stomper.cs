using UnityEngine;

/// <summary>A stone block that hangs over one lane, trembles, slams down and climbs back, over and over.</summary>
public class Stomper : MonoBehaviour
{
    public Transform block;
    public ParticleSystem dust;
    public float height = 4.7f;
    public float cycle = 2.4f;
    [Tooltip("Where in the cycle it starts, 0 to 1. Give the lanes of one row different values so a lane is always open.")]
    [Range(0, 1)] public float phase;

    // Parts of one cycle: hang, tremble, slam, stay down, climb.
    const float TrembleAt = 0.38f, SlamAt = 0.52f, DownAt = 0.58f, ClimbAt = 0.74f;
    float clock;
    bool landed;

    void OnEnable() => clock = phase * cycle;

    void Update()
    {
        if (!block) return;
        clock += Time.deltaTime;
        float t = Mathf.Repeat(clock / cycle, 1f);
        float y = height, x = 0;
        if (t < TrembleAt) landed = false;
        else if (t < SlamAt) x = Mathf.Sin(clock * 70f) * 0.07f;
        else if (t < DownAt) y = height * (1f - Mathf.Pow(Mathf.InverseLerp(SlamAt, DownAt, t), 2));
        else if (t < ClimbAt)
        {
            y = 0;
            if (!landed)
            {
                landed = true;
                if (dust && block.gameObject.activeSelf) dust.Play();
            }
        }
        else y = height * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ClimbAt, 1f, t));
        block.localPosition = new Vector3(x, y, 0);
    }
}
