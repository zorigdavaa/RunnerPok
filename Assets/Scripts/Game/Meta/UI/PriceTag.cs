using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A buy button with a coin price. It turns grey when the player can't afford it.</summary>
public class PriceTag : MonoBehaviour
{
    public Button button;
    [SerializeField] Image background;
    [SerializeField] GameObject coinIcon;
    [SerializeField] TextMeshProUGUI label;
    [SerializeField] Color affordable = Color.green;
    [SerializeField] Color tooExpensive = Color.grey;
    [SerializeField] Color done = Color.blue;

    public void ShowPrice(int price, string verb = "")
    {
        bool can = PlayerProfile.Coins >= price;
        coinIcon.SetActive(true);
        label.text = verb + price.ToString("N0");
        background.color = can ? affordable : tooExpensive;
        button.interactable = true; // a tap still explains what is missing
    }

    public void ShowText(string text, bool enabled)
    {
        coinIcon.SetActive(false);
        label.text = text;
        background.color = enabled ? affordable : done;
        button.interactable = enabled;
    }
}
