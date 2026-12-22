using UnityEngine;

/// <summary>Models, markers and effects shared by every enemy attack.</summary>
[CreateAssetMenu(fileName = "AttackKit", menuName = "Combat/Attack Kit")]
public class AttackKit : ScriptableObject
{
    [Header("Ground warnings")]
    public Sprite circle;
    public Sprite circleFill;
    public Sprite strip;
    public Color warningColor = new Color(1f, 0.25f, 0.2f, 0.9f);
    [Header("Models")]
    public GameObject feather;
    public GameObject seed;
    public GameObject webBall;
    public GameObject webPatch;
    public GameObject orb;
    public GameObject fireball;
    public GameObject sonic;
    public GameObject spike;
    [Header("Effects")]
    public GameObject poof;
    public GameObject seedBurst;
    public GameObject fireBurst;
    public GameObject magicBurst;
    public GameObject slam;
}
