using System;
using ZKitSDK;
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
        ZKit.SetPurchaseHandler(Grant);
        // "No Ads" bought while the game still ran on CandyKit.
        if (PlayerPrefs.GetInt("CkIsPremium", 0) == 1 && !ZKit.IsNoAds())
        {
            PlayerPrefs.SetInt(ZkConstants.PremiumUserPref, 1);
            PlayerPrefs.Save();
        }
    }

    public static bool IsReady => ZKit.m_IAPManager && ZKit.m_IAPManager.isConnected;

    public static string PriceOf(ShopOffer offer)
    {
#if UNITY_EDITOR
        return offer.editorPrice;
#else
        // ZKit answers "N/A" until the store has sent its product list.
        string price = IsReady ? ZKit.m_IAPManager.GetProductPrice(offer.productId) : "N/A";
        return price == "N/A" ? "..." : price;
#endif
    }

    public static bool IsOwned(ShopOffer offer) =>
        offer.oneTime && (PlayerProfile.HasProduct(offer.productId) || (offer.removesAds && ZKit.IsNoAds()));

    /// <summary>The callback only reports the outcome. The content itself arrives through Granted.</summary>
    public static void Buy(ShopOffer offer, Action<bool> done)
    {
        if (IsOwned(offer)) { done(false); return; }
        Analytics.Design("iap", "tapped", offer.productId);
        // In the editor ZKit treats it as a completed purchase and calls Grant itself.
        ZKit.BuyProduct(offer.productId, success => done(success));
    }

    public static bool Restore()
    {
        if (!IsReady) return false;
        ZKit.RestorePurchase();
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
            PlayerPrefs.SetInt(ZkConstants.PremiumUserPref, 1);
            PlayerPrefs.Save();
            ZKit.DisableAds();
        }
        Analytics.Design("iap", "granted", productId);
        Granted?.Invoke(offer);
        return true;
    }
}
