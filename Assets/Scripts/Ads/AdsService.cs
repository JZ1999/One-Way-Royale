using System;
using UnityEngine;

/// <summary>
/// The one door to ads. Callers never check platforms: on GitHub Pages, PC and the Editor there is no network and
/// every call is a quiet no-op (rewarded buttons hide themselves through RewardedReady).
///
/// RULE, in this single place: NO AD WHILE IN AN ONLINE ROOM (list with a room, waiting, countdown, loading, race).
/// A full-screen ad pauses the player; MatchLink drops the rival after 10 s of silence and the Lobby heartbeats stop.
/// After an online race the order is: result -> leave the room -> menu -> interstitial (if due).
/// </summary>
public class AdsService : MonoBehaviour
{
    static AdsService instance;
    static IAdNetwork network;
    static bool runEndedSinceLastCheck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(AdsService));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AdsService>();
    }

    void Start()
    {
#if CRAZYGAMES_SDK && UNITY_WEBGL
        var crazy = new CrazyGamesNetwork();
        network = crazy;
        crazy.Start();
#elif UNITY_ANDROID
        if (!LevelPlayNetwork.Configured) { Debug.Log("[Ads] LevelPlay keys not set: no ads"); return; }
        var levelPlay = new LevelPlayNetwork(this);
        network = levelPlay;
        // The SDK never starts before the player's privacy answer is set.
        if (PrivacyConsent.HasAnswered) { PrivacyConsent.ApplyToSdk(); levelPlay.Start(); }
        else PrivacyConsentDialog.Show(granted => { PrivacyConsent.Save(granted); PrivacyConsent.ApplyToSdk(); levelPlay.Start(); });
#endif
    }

    /// <summary>True on builds that can show ads at all (the menu's "Privacy" button shows only then).</summary>
    public static bool HasNetwork => network != null;

    static bool Blocked => network == null || OnlineSession.InRoom;

    /// <summary>A rewarded ad can be offered now. Coin rewards also need AdRules.CanOfferCoinReward.</summary>
    public static bool RewardedReady => !Blocked && network.RewardedReady;

    public static void ShowRewarded(Action onReward, Action onFail)
    {
        if (!RewardedReady) { onFail?.Invoke(); return; }
        network.ShowRewarded(onReward, onFail);
    }

    /// <summary>A run ended (solo death or online result). Counts toward the interstitial rules.</summary>
    public static void RunFinished()
    {
        AdRules.RunFinished();
        runEndedSinceLastCheck = true;
        network?.GameplayStop();
    }

    /// <summary>
    /// Between runs (restart, back to the menu): shows an interstitial if one is due, then calls onDone.
    /// onDone always runs, right away when there is no ad.
    /// </summary>
    public static void BetweenRuns(Action onDone)
    {
        bool due = runEndedSinceLastCheck && AdRules.CanShowInterstitial;
        runEndedSinceLastCheck = false;
        if (Blocked || !due) { onDone?.Invoke(); return; }
        network.ShowInterstitial(AdRules.InterstitialShown, onDone);
    }

    public static void GameplayStart() => network?.GameplayStart();
    public static void GameplayStop() => network?.GameplayStop();
}
