using System.Collections.Generic;
using UnityEngine;

public class UpgradesPage : MonoBehaviour
{
    [SerializeField] UpgradeCard cardPrefab;
    [SerializeField] Transform content;
    readonly List<UpgradeCard> cards = new List<UpgradeCard>();

    void Awake()
    {
        foreach (var upgrade in GameCatalog.Instance.upgrades)
        {
            var card = Instantiate(cardPrefab, content);
            card.Set(upgrade);
            cards.Add(card);
        }
    }

    void OnEnable() { PlayerProfile.Changed += Refresh; Refresh(); }
    void OnDisable() => PlayerProfile.Changed -= Refresh;
    void Refresh() { foreach (var card in cards) card.Refresh(); }
}
