using System;
using System.Collections.Generic;
using TapsellSDK;
using UnityEngine;

// Tapsell exposes a single reward listener for all placements.
public static class AdService
{
    public enum TestPlacement { None, GameContinue, VideoCoin }

    private const string TestZone = "61731c3d9b4c384116e4b865";
    private static readonly Dictionary<string, (string AdId, Action Reward)> PendingRewards = new();
    private static TestPlacement _testPlacement;

    public static bool IsInitialized { get; private set; }

    public static void Initialize(string key, bool debug, TestPlacement testPlacement)
    {
        if (IsInitialized || string.IsNullOrEmpty(key)) return;
        _testPlacement = Debug.isDebugBuild ? testPlacement : TestPlacement.None;
        Tapsell.Initialize(key);
        Tapsell.SetDebugMode(debug || _testPlacement != TestPlacement.None);
        Tapsell.SetRewardListener(OnAdFinished);
        IsInitialized = true;
    }

    public static string GetZone(string productionZone, TestPlacement placement)
    {
        if (_testPlacement == TestPlacement.None) return productionZone;
        return _testPlacement == placement ? TestZone : null;
    }

    public static void ShowRewarded(TapsellAd ad, TapsellShowOptions options, Action onRewarded)
    {
        PendingRewards[ad.zoneId] = (ad.adId, onRewarded);
        Tapsell.ShowAd(ad, options);
    }

    private static void OnAdFinished(TapsellAdFinishedResult result)
    {
        if (result == null || string.IsNullOrEmpty(result.zoneId) ||
            !PendingRewards.TryGetValue(result.zoneId, out var pending) || pending.AdId != result.adId)
            return;

        PendingRewards.Remove(result.zoneId);
#if UNITY_ANDROID && !UNITY_EDITOR
        // Android 4.9.10 sends onRewarded's success flag as "completed".
        if (result.completed) pending.Reward();
#else
        if (result.completed && result.rewarded) pending.Reward();
#endif
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        PendingRewards.Clear();
        IsInitialized = false;
        _testPlacement = TestPlacement.None;
    }
}
