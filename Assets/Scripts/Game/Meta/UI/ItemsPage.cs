using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>The character with six gear slots on top, every item in the game below.</summary>
public class ItemsPage : MonoBehaviour
{
    [Serializable] public class Slot { public WhereSlot where; public ItemCard card; }

    [SerializeField] List<Slot> slots;
    [SerializeField] ItemCard cardPrefab;
    [SerializeField] Transform content;
    [SerializeField] ItemDetail detail;
    [Tooltip("Films the character on this page. Off elsewhere, to save the extra rendering.")]
    [SerializeField] Camera previewCamera;
    readonly List<ItemCard> cards = new List<ItemCard>();

    void Awake()
    {
        foreach (var item in GameCatalog.Instance.items)
        {
            var card = Instantiate(cardPrefab, content);
            card.Clicked += detail.Show;
            card.Set(item);
            cards.Add(card);
        }
        foreach (var slot in slots) slot.card.Clicked += detail.Show;
    }

    void OnEnable() { PlayerProfile.Changed += Refresh; Refresh(); if (previewCamera) previewCamera.enabled = true; }
    void OnDisable() { PlayerProfile.Changed -= Refresh; detail.Hide(); if (previewCamera) previewCamera.enabled = false; }

    void Refresh()
    {
        foreach (var card in cards) card.Refresh();
        foreach (var slot in slots) slot.card.Set(PlayerProfile.EquippedIn(slot.where));
    }
}
