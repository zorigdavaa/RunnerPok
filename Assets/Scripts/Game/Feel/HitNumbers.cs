using TMPro;
using UnityEngine;

/// <summary>Damage numbers that jump out of an enemy. A fixed set of labels is used again and again.</summary>
public class HitNumbers : MonoBehaviour
{
    const int Count = 14;
    const float Seconds = 0.65f;
    static readonly Color Normal = Color.white, Critical = new Color(1f, 0.82f, 0.2f);

    readonly TextMeshPro[] labels = new TextMeshPro[Count];
    readonly float[] ages = new float[Count];
    readonly Vector3[] speeds = new Vector3[Count];
    readonly float[] sizes = new float[Count];
    Camera view;
    Transform ride; // a fight moves along the road, and so must its numbers
    int next;

    void Awake()
    {
        view = Camera.main;
        ride = ZPackage.Z.Player.Movement.playerParent;
        for (int i = 0; i < Count; i++)
        {
            var label = new GameObject("Number").AddComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.fontSize = 15;
            label.sortingOrder = 100;
            label.gameObject.SetActive(false);
            labels[i] = label;
        }
    }

    public void Show(Vector3 at, float damage, bool critical)
    {
        int i = next;
        next = (next + 1) % Count;
        labels[i].text = Mathf.Max(1, Mathf.RoundToInt(damage)) + (critical ? "!" : "");
        labels[i].color = critical ? Critical : Normal;
        labels[i].transform.SetParent(ride ? ride : transform, true);
        labels[i].transform.position = at + new Vector3(Random.Range(-0.5f, 0.5f), 0, -0.5f);
        labels[i].gameObject.SetActive(true);
        speeds[i] = new Vector3(Random.Range(-1.2f, 1.2f), 5f, 0);
        sizes[i] = critical ? 1.5f : 1f;
        ages[i] = 0;
        Place(i);
    }

    void LateUpdate()
    {
        for (int i = 0; i < Count; i++)
        {
            if (!labels[i].gameObject.activeSelf) continue;
            ages[i] += Time.deltaTime;
            if (ages[i] >= Seconds) { labels[i].gameObject.SetActive(false); continue; }
            speeds[i].y -= 11f * Time.deltaTime;
            labels[i].transform.position += speeds[i] * Time.deltaTime;
            Place(i);
        }
    }

    void Place(int i)
    {
        float t = ages[i] / Seconds;
        float grow = t < 0.2f ? Mathf.Lerp(0.4f, 1.25f, t / 0.2f) : Mathf.Lerp(1.25f, 1f, (t - 0.2f) / 0.15f);
        labels[i].transform.localScale = Vector3.one * (grow * sizes[i]);
        labels[i].transform.rotation = view.transform.rotation;
        labels[i].alpha = Mathf.Clamp01((1 - t) / 0.35f);
    }
}
