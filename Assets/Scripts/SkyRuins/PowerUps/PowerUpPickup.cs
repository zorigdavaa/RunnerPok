using UnityEngine;

/// <summary>A power-up lying on the road. The player's own trigger handler calls CollisionAction.</summary>
public class PowerUpPickup : MonoBehaviour, ICollisionAction
{
    public PowerUpData data;
    [SerializeField] Transform visual;
    [SerializeField] float bobHeight = 0.15f;
    [SerializeField] float swayAngle = 32f;

    Vector3 restPosition;
    float phase;
    bool taken;

    void Start()
    {
        restPosition = visual.localPosition;
        phase = transform.position.z * 0.3f;
    }

    void Update()
    {
        // Sways rather than spins, so the icon never turns edge-on to the runner.
        float t = Time.time * 2.4f + phase;
        visual.localPosition = restPosition + Vector3.up * (Mathf.Sin(t) * bobHeight);
        visual.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 0.8f) * swayAngle, 0);
    }

    public void CollisionAction(Character character)
    {
        if (taken || !(character is Player player))
        {
            return;
        }
        taken = true;
        PlayerPowerUps.For(player).Collect(data);
        Destroy(gameObject);
    }
}
