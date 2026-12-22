#if UNITY_ANDROID
using Unity.Services.LevelPlay;
using UnityEngine;

/// <summary>
/// The player's answer about personalized ads, forwarded to LevelPlay (copied from Tinted Showdown, 2026-12-22).
/// One question covers GDPR and CCPA and is asked to everyone: telling who is in the EU/California would need
/// geolocation, more personal data for no benefit.
/// Not covered: AdMob demand in the EEA/UK needs Google UMP (IAB TCF) first; COPPA stays unset because the game
/// does not target children under 13 (if Play Console's audience ever includes them, SetCOPPA(true) here).
/// </summary>
public static class PrivacyConsent
{
    // Bump the suffix when ad partners or data uses change: old answers do not cover new ones.
    const string AnswerKey = "Ads_PrivacyConsent_v1";

    public static bool HasAnswered => PlayerPrefs.HasKey(AnswerKey);

    /// <summary>False until the player explicitly accepts (no answer is never a yes).</summary>
    public static bool IsGranted => PlayerPrefs.GetInt(AnswerKey, 0) == 1;

    public static void Save(bool granted)
    {
        PlayerPrefs.SetInt(AnswerKey, granted ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>Before LevelPlay.Init. Safe to call again: a change applies to future ad requests.</summary>
    public static void ApplyToSdk()
    {
        LevelPlayPrivacySettings.SetGDPRConsent(IsGranted);
        LevelPlayPrivacySettings.SetCCPA(!IsGranted); // inverted: true = opted OUT of data sale
    }
}
#endif
