#if CRAZYGAMES_SDK && UNITY_WEBGL
using System;
using CrazyGames;
using UnityEngine;

/// <summary>
/// Web ads on the CrazyGames portal. Only in the CrazyGames build: the SDK folder lives in Portal/CrazyGamesSDK~
/// (Unity ignores "~" folders) and build_crazygames.sh copies it in and builds with -defines CRAZYGAMES_SDK.
/// Why not in every web build: the SDK's SiteLock freezes the game on domains it does not know, and the
/// GitHub Pages version must stay ad-free (ADS_RDY.md).
/// Portal rules followed: nothing during a race or on menu/shop buttons, midgame at most every 3 minutes
/// (the portal enforces it too: "adCooldown" just means no ad), reward only when the ad finished.
/// The SDK pauses the game (timeScale 0) during the ad; online is safe because AdsService never asks while in a room.
/// </summary>
public class CrazyGamesNetwork : IAdNetwork
{
    bool adsDisabled; // portal answered "ads disabled" (Basic Launch): stop offering video buttons
    bool adRunning;   // one request at a time (double taps)

    public void Start()
    {
        if (CrazySDK.IsAvailable) CrazySDK.Init(() => Debug.Log("[Ads] CrazyGames SDK ready"));
    }

    bool Usable => !adsDisabled && !adRunning && CrazySDK.IsAvailable && CrazySDK.IsInitialized
                   && CrazySDK.Ad.AdblockStatus != AdblockStatus.Present;

    public bool RewardedReady => Usable;

    public void ShowRewarded(Action onReward, Action onFail) => Request(CrazyAdType.Rewarded, null, onReward, onFail);

    public void ShowInterstitial(Action onShown, Action onDone) => Request(CrazyAdType.Midgame, onShown, onDone, onDone);

    void Request(CrazyAdType type, Action onStarted, Action onFinished, Action onFail)
    {
        if (!Usable) { onFail?.Invoke(); return; }
        adRunning = true;
        CrazySDK.Ad.RequestAd(type,
            () => onStarted?.Invoke(),
            error =>
            {
                adRunning = false;
                Debug.Log($"[Ads] no ad: {error?.code} {error?.message}");
                if (error?.code != null && error.code.StartsWith("adsDisabled")) adsDisabled = true;
                onFail?.Invoke();
            },
            () => { adRunning = false; onFinished?.Invoke(); });
    }

    public void GameplayStart() { if (CrazySDK.IsInitialized) CrazySDK.Game.GameplayStart(); }
    public void GameplayStop() { if (CrazySDK.IsInitialized) CrazySDK.Game.GameplayStop(); }
}
#endif
