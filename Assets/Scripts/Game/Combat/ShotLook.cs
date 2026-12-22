using UnityEngine;

/// <summary>Makes a player projectile easy to follow: a bright disc behind it, always facing the camera, and a streak.</summary>
public class ShotLook : MonoBehaviour
{
    [Tooltip("Drawn behind the model, the first one farthest back.")]
    public Transform[] discs;
    public TrailRenderer trail;
    [Tooltip("How far behind the model the discs sit, so they never cut through it.")]
    public float behind = 1f;

    static Camera cam;

    // Projectiles are reused: without this the streak would be drawn from where the last throw ended.
    void OnEnable() => trail.Clear();

    void LateUpdate()
    {
        if (!cam) cam = Camera.main;
        if (!cam) return;
        Transform view = cam.transform;
        foreach (Transform disc in discs)
            disc.SetPositionAndRotation(transform.position + view.forward * behind, view.rotation);
    }
}
