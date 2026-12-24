using UnityEngine;
using ZKitSDK;

/// <summary>
/// Starts only the purchase part of ZKit: no ads, and no second GameAnalytics or Facebook start (TinySauce starts those,
/// after its consent popup). Used while Preload.unity is not in the build. To get ads back, put Preload.unity in the
/// scene list after TSPreloadScene and delete this file: ZKit.Initialize does nothing once this has run.
/// </summary>
public static class PurchasesOnly
{
    // After the first scene loads: StoreService has registered its purchase handler by then.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Start()
    {
        if (ZKit.m_IsInitialized) return;
        ZKit.m_IsInitialized = true;   // restoring purchases and Analytics.Design check this
        ZKit.SetInstallDate();

        var root = new GameObject("ZKit purchases");
        Object.DontDestroyOnLoad(root);
        root.AddComponent<ZkUnityGamingServiceObject>().Initialize(
            () =>
            {
                ZKit.m_IAPManager = root.AddComponent<ZkIAPManager>();
                _ = ZKit.m_IAPManager.Initialize();   // logs its own errors
            },
            error => Debug.LogWarning("Purchases are off, Unity Services did not start: " + error));
    }
}
