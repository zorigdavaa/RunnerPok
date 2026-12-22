using UnityEngine;

/// <summary>One jagged bolt between two points. It flickers into a new shape several times and is gone in a moment.</summary>
public class LightningBolt : MonoBehaviour
{
    [Tooltip("The same path drawn on top of itself, from the wide dark edge to the thin white core.")]
    public LineRenderer[] layers;
    [Tooltip("Short side branches.")]
    public LineRenderer[] forks;
    public GameObject impact;
    public float life = 0.32f;
    public float jag = 0.55f;

    const float Reshape = 0.05f, PointSpacing = 1.1f;
    Transform from, to;
    Vector3 start, end;
    float age, nextShape;
    Vector3[] path;
    float[] layerWidths;
    float forkWidth;

    public void Strike(Transform from, Vector3 fromPosition, Transform to)
    {
        this.from = from;
        this.to = to;
        start = fromPosition + Vector3.up;
        layerWidths = System.Array.ConvertAll(layers, x => x.widthMultiplier);
        forkWidth = forks.Length > 0 ? forks[0].widthMultiplier : 0;
        Follow();
        Shape();
        if (impact) Destroy(Instantiate(impact, end, Quaternion.identity, to.parent), 2f);
    }

    void LateUpdate()
    {
        age += Time.deltaTime;
        if (age >= life) { Destroy(gameObject); return; }
        Follow();
        if (age >= nextShape) Shape();
        float width = 1f - Mathf.Pow(age / life, 3f);
        for (int i = 0; i < layers.Length; i++) layers[i].widthMultiplier = layerWidths[i] * width;
        foreach (var fork in forks) fork.widthMultiplier = forkWidth * width;
    }

    // Either end may be destroyed while the bolt is showing; it then stays where it was.
    void Follow()
    {
        Vector3 movedStart = from ? from.position + Vector3.up : start;
        Vector3 movedEnd = to ? to.position + Vector3.up : end;
        if (path != null)
        {
            // Fights ride on a moving road, so the shape has to travel along.
            for (int i = 0; i < path.Length; i++)
                path[i] += Vector3.Lerp(movedStart - start, movedEnd - end, i / (path.Length - 1f));
            foreach (var layer in layers) layer.SetPositions(path);
        }
        start = movedStart;
        end = movedEnd;
    }

    void Shape()
    {
        nextShape = age + Reshape;
        Vector3 along = end - start;
        int points = Mathf.Clamp(Mathf.RoundToInt(along.magnitude / PointSpacing) + 1, 5, 18);
        Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
        path = new Vector3[points];
        for (int i = 0; i < points; i++)
        {
            path[i] = Vector3.Lerp(start, end, i / (points - 1f));
            if (i == 0 || i == points - 1) continue;
            path[i] += side * Random.Range(-jag, jag) + Vector3.up * Random.Range(-0.4f, 0.4f) * jag;
        }
        foreach (var layer in layers)
        {
            layer.positionCount = points;
            layer.SetPositions(path);
        }
        foreach (var fork in forks)
        {
            Vector3 root = path[Random.Range(1, points - 1)];
            Vector3 out1 = side * (Random.value < 0.5f ? -1 : 1) + along.normalized * Random.Range(0.3f, 1f);
            fork.positionCount = 3;
            fork.SetPosition(0, root);
            fork.SetPosition(1, root + out1 * 0.7f);
            fork.SetPosition(2, root + out1 * 1.3f + side * Random.Range(-0.4f, 0.4f));
        }
    }
}
