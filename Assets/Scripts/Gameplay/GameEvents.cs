using System;
using UnityEngine;

/// <summary>What happened in a finished run. Shown on the results screen.</summary>
public struct RunSummary
{
    public int Score;
    public int Best;
    public bool NewBest;
    public int Coins;
    public float CoinMultiplier;
    public int Level;
}

public enum PickupKind { Shield, DoubleCoins }

/// <summary>
/// Gameplay announcements. The gameplay scripts raise these; feedback (sound,
/// shake, haptics) and UI listen. Listeners must unsubscribe in OnDisable or
/// OnDestroy: the events are static and outlive the scene reload after each run.
/// </summary>
public static class GameEvents
{
    /// <summary>The finger went down and the comet started flying.</summary>
    public static event Action RunStarted;
    /// <summary>A row was passed. Args: new score, passed close to a bar, near-miss combo.</summary>
    public static event Action<int, bool, int> Scored;
    /// <summary>The score reached a multiple of the milestone step.</summary>
    public static event Action<int> Milestone;
    /// <summary>The comet hit a bar (and had no shield). Arg: where.</summary>
    public static event Action<Vector3> Hit;
    /// <summary>A shield absorbed a hit. Arg: where.</summary>
    public static event Action<Vector3> ShieldBroken;
    public static event Action<PickupKind> PickedUp;
    /// <summary>The finger lifted (true) or came back during the grace window (false).</summary>
    public static event Action<bool> GraceChanged;
    /// <summary>A rewarded ad finished and the run continues.</summary>
    public static event Action Continued;
    /// <summary>The run is over for good.</summary>
    public static event Action<RunSummary> RunEnded;

    public static void RaiseRunStarted() { if (RunStarted != null) RunStarted(); }
    public static void RaiseScored(int score, bool nearMiss, int combo) { if (Scored != null) Scored(score, nearMiss, combo); }
    public static void RaiseMilestone(int score) { if (Milestone != null) Milestone(score); }
    public static void RaiseHit(Vector3 at) { if (Hit != null) Hit(at); }
    public static void RaiseShieldBroken(Vector3 at) { if (ShieldBroken != null) ShieldBroken(at); }
    public static void RaisePickedUp(PickupKind kind) { if (PickedUp != null) PickedUp(kind); }
    public static void RaiseGraceChanged(bool lifted) { if (GraceChanged != null) GraceChanged(lifted); }
    public static void RaiseContinued() { if (Continued != null) Continued(); }

    public static void RaiseRunEnded(RunSummary summary) { if (RunEnded != null) RunEnded(summary); }

    /// <summary>
    /// Set by the results screen (HalleyHud). Returns true if it took over; the
    /// caller then leaves the reload to its Retry/Home buttons.
    /// </summary>
    public static Func<RunSummary, bool> ResultsPresenter;

    public static bool TryShowResults(RunSummary summary)
    {
        return ResultsPresenter != null && ResultsPresenter(summary);
    }

    /// <summary>Clears every listener when entering Play Mode with domain reload disabled.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        RunStarted = null; Scored = null; Milestone = null; Hit = null; ShieldBroken = null;
        PickedUp = null; GraceChanged = null; Continued = null; RunEnded = null; ResultsPresenter = null;
    }
}
