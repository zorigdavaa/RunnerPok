using ZKitSDK;
using UnityEngine;

/// <summary>Keeps its content clear of notches, rounded corners and the banner ad.</summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    [SerializeField] bool avoidBanner = true;
    Rect applied;
    Vector2Int screen;
    float bannerHeight, nextCheck;

    void OnEnable() => Apply();

    void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.5f;
        if (applied != Screen.safeArea || screen.x != Screen.width || screen.y != Screen.height || bannerHeight != Banner()) Apply();
    }

    // The bottom banner is 50 dp on phones and 90 dp on tablets, plus a little air.
    float Banner()
    {
        if (!avoidBanner || !ZKit.m_ZkLevelPlay || ZKit.IsNoAds()) return 0;   // no LevelPlay = no ads in this build
        float density = Screen.dpi > 0 ? Screen.dpi / 160f : 2f;
        bool tablet = Mathf.Min(Screen.width, Screen.height) / density >= 600;
        return (tablet ? 96 : 56) * density;
    }

    void Apply()
    {
        if (Screen.width == 0 || Screen.height == 0) return;
        applied = Screen.safeArea;
        screen = new Vector2Int(Screen.width, Screen.height);
        bannerHeight = Banner();
        var rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(applied.xMin / screen.x, Mathf.Clamp01((applied.yMin + bannerHeight) / screen.y));
        rect.anchorMax = new Vector2(applied.xMax / screen.x, applied.yMax / screen.y);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
