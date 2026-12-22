using System;

/// <summary>One ad provider (LevelPlay on Android, CrazyGames on its web portal). AdsService picks one per build.</summary>
public interface IAdNetwork
{
    /// <summary>A rewarded ad can be shown right now (SDK ready, ad loaded, no adblock).</summary>
    bool RewardedReady { get; }

    /// <summary>onReward only when watched to the end; onFail otherwise. One of the two is always called.</summary>
    void ShowRewarded(Action onReward, Action onFail);

    /// <summary>onDone is always called (shown, failed or nothing loaded): the game never waits on an ad.</summary>
    void ShowInterstitial(Action onShown, Action onDone);

    /// <summary>The player starts or stops playing (CrazyGames requires it; no-op elsewhere).</summary>
    void GameplayStart();
    void GameplayStop();
}
