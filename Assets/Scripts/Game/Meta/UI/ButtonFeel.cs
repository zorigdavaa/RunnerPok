using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZPackage;

/// <summary>Squash on press, a click sound, and optionally a slow pulse that invites a tap.</summary>
public class ButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    [SerializeField] bool pulse;
    Selectable selectable;
    float target = 1, current = 1;

    void Awake() => selectable = GetComponent<Selectable>();
    void OnEnable() { target = current = 1; transform.localScale = Vector3.one; }

    public void OnPointerDown(PointerEventData eventData) { if (!selectable || selectable.IsInteractable()) target = 0.92f; }
    public void OnPointerUp(PointerEventData eventData) => target = 1;

    public void OnPointerClick(PointerEventData eventData)
    {
        var sound = SoundManager.Instance;
        if (sound && sound.button != null && sound.button.clip && (!selectable || selectable.IsInteractable())) sound.PlaySound(sound.button);
    }

    void Update()
    {
        current = Mathf.Lerp(current, target, 1 - Mathf.Exp(-22 * Time.unscaledDeltaTime));
        transform.localScale = Vector3.one * (current * (pulse ? 1 + 0.025f * Mathf.Sin(Time.unscaledTime * 4) : 1));
    }
}
