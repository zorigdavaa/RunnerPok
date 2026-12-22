using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Real-money offers. The cards are laid out in the prefab, each one bound to a product id.</summary>
public class ShopPage : MonoBehaviour
{
    [SerializeField] List<ShopCard> cards;
    [SerializeField] Button restoreButton;
    [SerializeField] GameObject waiting;
    [SerializeField] Button closeWaiting;
    float nextRefresh;

    void Awake()
    {
        foreach (var card in cards) card.Set(Buy);
        restoreButton.onClick.AddListener(() => Toast.Show(StoreService.Restore() ? "Checking your purchases..." : "Store is not available right now"));
        closeWaiting.onClick.AddListener(() => waiting.SetActive(false));
    }

    void OnEnable()
    {
        waiting.SetActive(false);
        PlayerProfile.Changed += Refresh;
        Refresh();
    }

    void OnDisable() => PlayerProfile.Changed -= Refresh;

    void Update()
    {
        // Store prices arrive some time after the game starts.
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 1;
        Refresh();
    }

    void Refresh() { foreach (var card in cards) card.Refresh(); }

    void Buy(ShopOffer offer)
    {
        waiting.SetActive(true);
        StoreService.Buy(offer, success =>
        {
            if (this && waiting) waiting.SetActive(false);
            if (!success) Toast.Show("Purchase was not completed");
        });
    }
}
