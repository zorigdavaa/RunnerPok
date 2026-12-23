using UnityEngine;
using UnityEngine.UI;
using ZPackage;

/// <summary>Red edges when hurt, a slow red pulse when health is low, full flashes, and the coin counter's pop.</summary>
public class ScreenFeel : MonoBehaviour
{
    Image edges, flash;
    Color edgeColor;
    float hurt, danger, pop;
    bool inDanger;

    public static ScreenFeel Create(Color edgeColor)
    {
        var canvas = new GameObject("Screen Feel").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // under the menus and the HUD
        var feel = canvas.gameObject.AddComponent<ScreenFeel>();
        feel.edgeColor = edgeColor;
        feel.edges = feel.Layer("Edges", Vignette());
        feel.flash = feel.Layer("Flash", null);
        return feel;
    }

    Image Layer(string name, Sprite sprite)
    {
        var image = new GameObject(name).AddComponent<Image>();
        image.transform.SetParent(transform, false);
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        image.rectTransform.sizeDelta = Vector2.zero;
        image.sprite = sprite;
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    static Sprite vignette;
    static Sprite Vignette()
    {
        if (vignette) return vignette;
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 from = new Vector2(x + 0.5f, y + 0.5f) / size * 2 - Vector2.one;
                float edge = Mathf.InverseLerp(0.65f, 1.3f, from.magnitude);
                texture.SetPixel(x, y, new Color(1, 1, 1, edge * edge * (3 - 2 * edge)));
            }
        texture.Apply(false, true);
        return vignette = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f);
    }

    public void Hurt() => hurt = 1;
    public void Danger(bool on) => inDanger = on;
    public void PopCoins() => pop = 1;

    float flashLeft;
    public void Flash(Color color, float strength)
    {
        color.a = strength;
        flash.color = color;
        flashLeft = strength;
    }

    void Update()
    {
        float step = Time.unscaledDeltaTime;
        hurt = Mathf.MoveTowards(hurt, 0, step * 2.6f);
        bool playing = GameManager.Instance.State == GameState.Playing;
        danger = Mathf.MoveTowards(danger, inDanger && playing ? 1 : 0, step * 2f);
        float alpha = Mathf.Max(hurt * 0.6f, danger * (0.3f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f)));
        edges.enabled = alpha > 0.003f;
        edges.color = new Color(edgeColor.r, edgeColor.g, edgeColor.b, alpha);

        flashLeft = Mathf.MoveTowards(flashLeft, 0, step * 2.2f);
        flash.enabled = flashLeft > 0.003f;
        if (flash.enabled) flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, flashLeft);

        if (pop <= 0) return;
        pop = Mathf.MoveTowards(pop, 0, step * 6f);
        if (Z.CanM) Z.CanM.Coin.transform.localScale = Vector3.one * (1 + 0.22f * Mathf.Sin(pop * Mathf.PI));
    }
}
