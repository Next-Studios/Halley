using System;
using System.Collections.Generic;
using TapsellSDK;
using UnityEngine;

/// <summary>
/// The one owner of Tapsell's global state. Tapsell has a single reward
/// listener, and the menu video (AD) and the run continue (Advertising) used
/// to each set it, so whichever started last silently stole the other's
/// rewards. Each component now registers a handler for its own zone.
/// </summary>
public static class AdService
{
    private static readonly Dictionary<string, Action> RewardHandlers = new Dictionary<string, Action>();
    private static bool _initialized;

    public static bool IsInitialized { get { return _initialized; } }

    public static void Initialize(string key, bool debug)
    {
        if (_initialized || string.IsNullOrEmpty(key)) return;
        _initialized = true;
        Tapsell.Initialize(key);
        Tapsell.SetDebugMode(debug);
        Tapsell.SetRewardListener(OnAdFinished);
    }

    /// <summary>Called when an ad from <paramref name="zoneId"/> finishes with a reward. Replaces any previous handler for that zone.</summary>
    public static void SetRewardHandler(string zoneId, Action onRewarded)
    {
        if (string.IsNullOrEmpty(zoneId)) return;
        if (onRewarded == null) RewardHandlers.Remove(zoneId);
        else RewardHandlers[zoneId] = onRewarded;
    }

    private static void OnAdFinished(TapsellAdFinishedResult result)
    {
        if (result == null || !result.completed || !result.rewarded) return;
        Action handler;
        if (result.zoneId != null && RewardHandlers.TryGetValue(result.zoneId, out handler) && handler != null)
            handler();
        else
            Debug.LogWarning("[Ads] Reward from zone " + result.zoneId + " has no handler.");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        RewardHandlers.Clear();
        _initialized = false;
    }
}
