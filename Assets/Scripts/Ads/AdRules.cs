using System;
using UnityEngine;

/// <summary>
/// WHEN an ad may show. Knows nothing about ad SDKs: AdsService asks here first, so the numbers can be tuned
/// without touching ad code. Starting values from _salas_publicas/ADS_RDY.md (2026-12-22), not measured yet:
///   - interstitial: none in the player's first 3 runs, then at most one every 3 runs and 3 real minutes;
///   - rewarded "+10 coins": 3 minutes apart, 5 a day;
///   - rewarded "continue": once per run (the death screen decides that, see DeatchScreenButtons).
/// State lives in PlayerPrefs so closing and reopening the game does not reset the limits.
/// </summary>
public static class AdRules
{
    public const int FirstRunsWithoutAds = 3;
    public const int RunsBetweenInterstitials = 3;
    public const double MinutesBetweenInterstitials = 3;
    public const double MinutesBetweenCoinRewards = 3;
    public const int CoinRewardsPerDay = 5;
    public const int CoinsPerReward = 10;

    const string RunsKey = "Ads_Runs";
    const string RunsSinceAdKey = "Ads_RunsSinceInterstitial";
    // Ticks do not fit in an int, so stored as string (PlayerPrefs has no long).
    const string LastInterstitialKey = "Ads_LastInterstitialTicks";
    const string LastCoinRewardKey = "Ads_LastCoinRewardTicks";
    const string CoinRewardDayKey = "Ads_CoinRewardDay";
    const string CoinRewardsTodayKey = "Ads_CoinRewardsToday";

    /// <summary>A run ended (solo death or online result).</summary>
    public static void RunFinished()
    {
        PlayerPrefs.SetInt(RunsKey, PlayerPrefs.GetInt(RunsKey) + 1);
        PlayerPrefs.SetInt(RunsSinceAdKey, PlayerPrefs.GetInt(RunsSinceAdKey) + 1);
        PlayerPrefs.Save();
    }

    public static bool CanShowInterstitial =>
        PlayerPrefs.GetInt(RunsKey) > FirstRunsWithoutAds
        && PlayerPrefs.GetInt(RunsSinceAdKey) >= RunsBetweenInterstitials
        && MinutesSince(LastInterstitialKey) >= MinutesBetweenInterstitials;

    /// <summary>Only after an interstitial was really shown, so a failed one does not use up the player's quota.</summary>
    public static void InterstitialShown()
    {
        PlayerPrefs.SetInt(RunsSinceAdKey, 0);
        PlayerPrefs.SetString(LastInterstitialKey, DateTime.UtcNow.Ticks.ToString());
        PlayerPrefs.Save();
    }

    public static bool CanOfferCoinReward =>
        MinutesSince(LastCoinRewardKey) >= MinutesBetweenCoinRewards && CoinRewardsToday() < CoinRewardsPerDay;

    public static void CoinRewardGiven()
    {
        PlayerPrefs.SetString(LastCoinRewardKey, DateTime.UtcNow.Ticks.ToString());
        PlayerPrefs.SetString(CoinRewardDayKey, Today);
        PlayerPrefs.SetInt(CoinRewardsTodayKey, CoinRewardsToday() + 1);
        PlayerPrefs.Save();
    }

    static string Today => DateTime.UtcNow.ToString("yyyy-MM-dd");

    static int CoinRewardsToday() => PlayerPrefs.GetString(CoinRewardDayKey) == Today ? PlayerPrefs.GetInt(CoinRewardsTodayKey) : 0;

    static double MinutesSince(string key)
    {
        // Missing or broken value = never: allow, instead of blocking ads forever.
        if (!long.TryParse(PlayerPrefs.GetString(key, ""), out long ticks)) return double.MaxValue;
        // Clock moved backwards: treat as long ago; the run rule still limits interstitials.
        double minutes = (DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc)).TotalMinutes;
        return minutes < 0 ? double.MaxValue : minutes;
    }
}
