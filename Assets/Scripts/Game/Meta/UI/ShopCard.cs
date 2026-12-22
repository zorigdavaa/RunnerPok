using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopCard : MonoBehaviour
{
    [SerializeField] string productId;
    [SerializeField] Button button;
    [SerializeField] Image buttonImage;
    [SerializeField] Image icon;
    [SerializeField] TextMeshProUGUI title;
    [SerializeField] TextMeshProUGUI subtitle;
    [SerializeField] TextMeshProUGUI price;
    [SerializeField] GameObject ribbon;
    [SerializeField] TextMeshProUGUI ribbonLabel;
    [SerializeField] Color buyColor = Color.green;
    [SerializeField] Color ownedColor = Color.grey;
    ShopOffer offer;

    public void Set(Action<ShopOffer> buy)
    {
        offer = GameCatalog.Instance.FindOffer(productId);
        if (offer == null)
        {
            Debug.LogError("Shop: no offer for " + productId, this);
            gameObject.SetActive(false);
            return;
        }
        icon.sprite = offer.icon;
        title.text = offer.title.ToUpper();
        if (subtitle) subtitle.text = offer.subtitle;
        if (ribbon) ribbon.SetActive(!string.IsNullOrEmpty(offer.ribbon));
        if (ribbonLabel) ribbonLabel.text = offer.ribbon;
        button.onClick.AddListener(() => buy(offer));
    }

    public void Refresh()
    {
        if (offer == null) return;
        bool owned = StoreService.IsOwned(offer);
        price.text = owned ? "OWNED" : StoreService.PriceOf(offer);
        button.interactable = !owned;
        buttonImage.color = owned ? ownedColor : buyColor;
    }
}
