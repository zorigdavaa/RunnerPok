using System;
using CandyKitSDK;
using UnityEngine;

/// <summary>
/// Real-money purchases. Content is handed out in one place, when the store confirms a purchase,
/// so one that finishes late or after a restart still arrives, and a failed one gives nothing.
/// </summary>
public static class StoreService
{
    /// <summary>Paid content just arrived.</summary>
    public static event Action<ShopOffer> Granted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        Granted = null;
        CkIAPManager.GrantPurchase = Grant;
    }

    public static bool IsReady => CandyKit.m_IAPManager && CandyKit.m_IAPManager.IsInitialized();

    public static string PriceOf(ShopOffer offer)
    {
#if UNITY_EDITOR
        return offer.editorPrice;
#else
        return IsReady ? CandyKit.m_IAPManager.GetProductPrice(offer.productId) : "...";
#endif
    }

    public static bool IsOwned(ShopOffer offer) =>
        offer.oneTime && (PlayerProfile.HasProduct(offer.productId) || (offer.removesAds && CandyKit.IsNoAds()));

    /// <summary>The callback only reports the outcome. The content itself arrives through Granted.</summary>
    public static void Buy(ShopOffer offer, Action<bool> done)
    {
        if (IsOwned(offer)) { done(false); return; }
#if UNITY_EDITOR
        // No store in the editor: treat it as a completed purchase.
        done(Grant(offer.productId, "editor-" + Guid.NewGuid()));
#else
        if (!IsReady) { done(false); return; }
        CandyKit.BuyProduct(offer.productId, success => done(success));
#endif
    }

    public static bool Restore()
    {
        if (!IsReady) return false;
        CandyKit.RestorePurchase();
        return true;
    }

    /// <summary>True once the purchase is safely saved, or was saved before. False makes the store deliver it again.</summary>
    static bool Grant(string productId, string transactionId)
    {
        var offer = GameCatalog.Instance ? GameCatalog.Instance.FindOffer(productId) : null;
        if (offer == null)
        {
            Debug.LogError("Store: no offer in GameCatalog for " + productId);
            return false;
        }
        if (offer.oneTime ? PlayerProfile.HasProduct(productId) : PlayerProfile.HasTransaction(transactionId)) return true;

        PlayerProfile.GrantOffer(offer, transactionId);
        if (offer.removesAds)
        {
            PlayerPrefs.SetInt(CkConstants.PremiumUserPref, 1);
            PlayerPrefs.Save();
            CandyKit.DisableAds();
        }
        Granted?.Invoke(offer);
        return true;
    }
}
