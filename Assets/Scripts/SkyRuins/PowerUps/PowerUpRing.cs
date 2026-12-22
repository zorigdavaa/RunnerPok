using UnityEngine;
using UnityEngine.UI;

/// <summary>Countdown ring that sits beside the player's health bar.</summary>
public class PowerUpRing : MonoBehaviour
{
    [SerializeField] Image fill;
    [SerializeField] Image icon;

    public void Show(PowerUpData data)
    {
        fill.color = data.color;
        icon.color = data.color;
        icon.sprite = data.icon;
        SetRemaining(1f);
        gameObject.SetActive(true);
    }

    /// <param name="fraction">1 = just started, 0 = over.</param>
    public void SetRemaining(float fraction)
    {
        fill.fillAmount = fraction;
        // Pulse through the last quarter as a warning.
        float pulse = fraction < 0.25f ? 1f + 0.12f * Mathf.Abs(Mathf.Sin(Time.time * 10f)) : 1f;
        transform.localScale = Vector3.one * pulse;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
