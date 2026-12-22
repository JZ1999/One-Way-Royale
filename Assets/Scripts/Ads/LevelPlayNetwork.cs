#if UNITY_ANDROID
using System;
using Unity.Services.LevelPlay;
using UnityEngine;

/// <summary>
/// Android ads through Unity LevelPlay (Unity Ads is a network inside it). Replaces the old Unity Ads/Mediation
/// packages, unsupported since 2026-01-31. Keys come from the LevelPlay dashboard (app com.Joseph.ReadyDash);
/// they are not secrets (they ship in the APK) but Alejandro fills them in: while empty, no SDK starts and the
/// game runs without ads.
/// </summary>
public class LevelPlayNetwork : IAdNetwork
{
    // TODO(Alejandro): LevelPlay dashboard -> app com.Joseph.ReadyDash -> App Key and the two ad unit ids.
    public const string AppKey = "";
    public const string RewardedUnitId = "";
    public const string InterstitialUnitId = "";

    // Fixed retry after a failed load (no fill / no network): ads are minutes apart, so 30 s never spams.
    const float LoadRetrySeconds = 30f;

    public static bool Configured => AppKey != "" && RewardedUnitId != "" && InterstitialUnitId != "";

    readonly MonoBehaviour host;
    LevelPlayRewardedAd rewarded;
    LevelPlayInterstitialAd interstitial;
    bool started, rewardEarned;
    Action pendingReward, pendingFail, pendingShown, pendingDone;

    public LevelPlayNetwork(MonoBehaviour host) { this.host = host; }

    /// <summary>Starts the SDK. Must run only after the privacy answer is applied (PrivacyConsent.ApplyToSdk).</summary>
    public void Start()
    {
        if (started || !Configured) return;
        started = true;
        LevelPlay.OnInitSuccess += OnInitSuccess;
        LevelPlay.OnInitFailed += error => Debug.LogWarning("[Ads] LevelPlay init failed: " + error.ErrorMessage); // runs without ads this launch
        LevelPlay.Init(AppKey);
    }

    void OnInitSuccess(LevelPlayConfiguration config)
    {
        // Ad objects only after init succeeded (LevelPlay rule).
        rewarded = new LevelPlayRewardedAd(RewardedUnitId);
        rewarded.OnAdLoadFailed += e => Retry(() => rewarded.LoadAd(), e);
        rewarded.OnAdRewarded += (info, reward) => rewardEarned = true;
        rewarded.OnAdDisplayFailed += (info, e) => FinishRewarded();
        rewarded.OnAdClosed += info => FinishRewarded();
        rewarded.LoadAd();

        interstitial = new LevelPlayInterstitialAd(InterstitialUnitId);
        interstitial.OnAdLoadFailed += e => Retry(() => interstitial.LoadAd(), e);
        interstitial.OnAdDisplayed += info => { pendingShown?.Invoke(); pendingShown = null; };
        interstitial.OnAdDisplayFailed += (info, e) => FinishInterstitial();
        interstitial.OnAdClosed += info => FinishInterstitial();
        interstitial.LoadAd();
        Debug.Log("[Ads] LevelPlay ready");
    }

    void Retry(Action load, LevelPlayAdError error)
    {
        Debug.Log("[Ads] load failed: " + error.ErrorMessage + ", retry in " + LoadRetrySeconds + " s");
        host.StartCoroutine(After(LoadRetrySeconds, load));
    }

    static System.Collections.IEnumerator After(float seconds, Action then)
    {
        yield return new WaitForSecondsRealtime(seconds);
        then();
    }

    public bool RewardedReady => rewarded != null && rewarded.IsAdReady();

    public void ShowRewarded(Action onReward, Action onFail)
    {
        if (!RewardedReady) { onFail?.Invoke(); return; }
        rewardEarned = false; pendingReward = onReward; pendingFail = onFail;
        rewarded.ShowAd();
    }

    // The reward event can come before or after "closed": decide only when the ad is gone.
    void FinishRewarded()
    {
        Action next = rewardEarned ? pendingReward : pendingFail;
        pendingReward = pendingFail = null;
        next?.Invoke();
        rewarded.LoadAd();
    }

    public void ShowInterstitial(Action onShown, Action onDone)
    {
        if (interstitial == null || !interstitial.IsAdReady()) { onDone?.Invoke(); return; }
        pendingShown = onShown; pendingDone = onDone;
        interstitial.ShowAd();
    }

    void FinishInterstitial()
    {
        Action next = pendingDone;
        pendingShown = pendingDone = null;
        next?.Invoke();
        interstitial.LoadAd();
    }

    public void GameplayStart() { }
    public void GameplayStop() { }
}
#endif
