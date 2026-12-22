using TMPro;
using UnityEngine;

/// <summary>A short message that slides in over everything and leaves by itself.</summary>
public class Toast : MonoBehaviour
{
    [SerializeField] CanvasGroup group;
    [SerializeField] TextMeshProUGUI label;
    static Toast instance;
    float left;

    void Awake() { instance = this; group.alpha = 0; }

    public static void Show(string message)
    {
        if (!instance) return;
        instance.label.text = message;
        instance.left = 2.2f;
    }

    void Update()
    {
        left -= Time.unscaledDeltaTime;
        group.alpha = Mathf.MoveTowards(group.alpha, left > 0 ? 1 : 0, Time.unscaledDeltaTime * 6);
    }
}
