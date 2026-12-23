using UnityEngine;

/// <summary>Every number and effect behind the game's feedback, in one place to tune while playing.</summary>
[CreateAssetMenu(menuName = "SkyRuins/Feel Settings")]
public class FeelSettings : ScriptableObject
{
    static FeelSettings instance;
    public static FeelSettings Instance => instance ? instance : instance = Resources.Load<FeelSettings>("FeelSettings");

    [Header("Camera shake, in metres")]
    public float hurtShake = 0.35f;
    public float killShake = 0.12f;
    public float bossShake = 0.7f;
    public float smashShake = 0.22f;
    public float landShake = 0.08f;

    [Header("Time, in real seconds")]
    [Tooltip("How slow the game runs during a stop.")]
    public float stopSpeed = 0.05f;
    public float hurtStop = 0.06f;
    public float killStop = 0.035f;
    public float bossSlowSpeed = 0.25f;
    public float bossSlowSeconds = 0.7f;

    [Header("Player")]
    [Tooltip("Stretch on a jump and squash on a landing, as a share of its height.")]
    public float squash = 0.22f;
    [Tooltip("Degrees added to the view while dashing or thrown by a jump pad.")]
    public float speedView = 9f;
    [Range(0, 1)] public float lowHealth = 0.3f;
    public Color hurtColor = new Color(1f, 0.16f, 0.2f);

    [Header("Coins")]
    [Tooltip("Coins picked up within this many seconds of each other climb in pitch.")]
    public float coinChain = 0.7f;

    [Header("Effects")]
    public GameObject dust;
    public GameObject splash;
    public GameObject enemyDown;
    public GameObject bossDown;
}
