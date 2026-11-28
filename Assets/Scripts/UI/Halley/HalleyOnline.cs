using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The menu UI talks to online features only through this interface, so a
/// new backend can be plugged in without touching any screen code.
///
/// To connect your own service:
///   1. Write a class that implements IHalleyOnlineService.
///   2. Before the menu opens (e.g. in a bootstrap Awake), set
///      HalleyOnline.Service = new MyService();
/// Until then the offline placeholder is used, and the Account and
/// Leaderboard screens show a "coming soon" state.
/// </summary>
public interface IHalleyOnlineService
{
    /// <summary>False hides sign-in forms and shows the offline state.</summary>
    bool IsAvailable { get; }

    /// <summary>Signed-in player, or null when signed out.</summary>
    HalleyProfile CurrentUser { get; }

    void SignIn(string username, string password, Action<HalleyOnlineResult> done);
    void SignUp(string username, string password, Action<HalleyOnlineResult> done);
    void ContinueAsGuest(Action<HalleyOnlineResult> done);
    void SignOut();

    void GetLeaderboard(int count, Action<HalleyOnlineResult, List<HalleyLeaderboardEntry>> done);
    void SubmitScore(int score);
}

[Serializable]
public class HalleyProfile
{
    public string Username;
    public int Rank;      // 0 = unranked
    public int BestScore;
}

[Serializable]
public class HalleyLeaderboardEntry
{
    public int Rank;
    public string Username;
    public int Score;
}

public struct HalleyOnlineResult
{
    public bool Ok;
    /// <summary>Player-facing message. Say what happened and what to do.</summary>
    public string Message;

    public static HalleyOnlineResult Success() { return new HalleyOnlineResult { Ok = true }; }
    public static HalleyOnlineResult Fail(string message) { return new HalleyOnlineResult { Ok = false, Message = message }; }
}

public static class HalleyOnline
{
    private static IHalleyOnlineService _service;

    public static IHalleyOnlineService Service
    {
        get { return _service ?? (_service = new OfflineHalleyOnlineService()); }
        set { _service = value; }
    }
}

/// <summary>Placeholder used until a real backend is connected.</summary>
public class OfflineHalleyOnlineService : IHalleyOnlineService
{
    private const string Unavailable = "Online features aren't available yet.";

    public bool IsAvailable { get { return false; } }
    public HalleyProfile CurrentUser { get { return null; } }

    public void SignIn(string username, string password, Action<HalleyOnlineResult> done) { done(HalleyOnlineResult.Fail(Unavailable)); }
    public void SignUp(string username, string password, Action<HalleyOnlineResult> done) { done(HalleyOnlineResult.Fail(Unavailable)); }
    public void ContinueAsGuest(Action<HalleyOnlineResult> done) { done(HalleyOnlineResult.Fail(Unavailable)); }
    public void SignOut() { }

    public void GetLeaderboard(int count, Action<HalleyOnlineResult, List<HalleyLeaderboardEntry>> done)
    {
        done(HalleyOnlineResult.Fail(Unavailable), new List<HalleyLeaderboardEntry>());
    }

    public void SubmitScore(int score) { }
}
