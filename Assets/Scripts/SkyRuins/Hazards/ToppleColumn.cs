using System.Collections;
using UnityEngine;
using ZPackage;

/// <summary>
/// A column beside the road that shakes and then falls across it as the player gets close.
/// It is down before the player arrives: jump over it, or pass its far end.
/// </summary>
public class ToppleColumn : MonoBehaviour
{
    [Tooltip("Turns around its own Z axis to fall.")]
    public Transform hinge;
    public ParticleSystem dust;
    [Tooltip("Seconds before the player gets here at which it starts to shake.")]
    public float warning = 1.75f;
    public float shakeTime = 0.45f;
    public float fallTime = 0.6f;
    public float fallAngle = -90f;

    void Update()
    {
        Player player = Z.Player;
        if (!player) return;
        float speed = Mathf.Max(20f, player.rb.linearVelocity.z);
        if (transform.position.z - player.transform.position.z < speed * warning)
        {
            enabled = false;
            StartCoroutine(Topple());
        }
    }

    IEnumerator Topple()
    {
        for (float time = 0; time < shakeTime; time += Time.deltaTime)
        {
            SetAngle(Mathf.Sin(time * 60f) * 1.6f);
            yield return null;
        }
        for (float time = 0; time < fallTime; time += Time.deltaTime)
        {
            float t = time / fallTime;
            SetAngle(fallAngle * t * t);
            yield return null;
        }
        if (dust) dust.Play();
        for (float time = 0; time < 0.25f; time += Time.deltaTime)
        {
            SetAngle(fallAngle * (1f - 0.05f * Mathf.Sin(time / 0.25f * Mathf.PI)));
            yield return null;
        }
        SetAngle(fallAngle);
    }

    void SetAngle(float angle) => hinge.localRotation = Quaternion.Euler(0, 0, angle);
}
