using UnityEngine;

/// <summary>Scales up with a small overshoot whenever it is switched on.</summary>
public class PopIn : MonoBehaviour
{
    [SerializeField] float delay;
    [SerializeField] float time = 0.28f;
    float clock;

    void OnEnable() { clock = -delay; Show(0); }

    void Update()
    {
        if (clock >= time) return;
        clock += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        Show(Mathf.Clamp01(clock / time));
    }

    void Show(float t)
    {
        float k = t - 1;
        transform.localScale = Vector3.one * (t <= 0 ? 0 : 1 + 2.4f * k * k * k + 1.4f * k * k);
    }
}
