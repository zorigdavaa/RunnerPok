using UnityEngine;

public enum PowerUpKind { CoinMagnet, SmashDash, Heart }

/// <summary>Everything a designer can tune about one power-up.</summary>
[CreateAssetMenu(menuName = "SkyRuins/Power Up")]
public class PowerUpData : ScriptableObject
{
    public PowerUpKind kind;
    [Tooltip("Seconds it lasts. 0 = happens at once.")]
    public float duration = 5f;
    public Color color = Color.white;
    public Sprite icon;
    [Tooltip("Magnet: reach in metres. Dash: speed multiplier. Heart: health restored.")]
    public float amount = 1f;

    [Header("Effects")]
    public GameObject pickupEffect;
    public GameObject smashEffect;
    [Tooltip("Dash only.")]
    public Material trailMaterial;
    public AudioClip pickupSound;
    public AudioClip smashSound;
    public PowerUpRing ring;
}
