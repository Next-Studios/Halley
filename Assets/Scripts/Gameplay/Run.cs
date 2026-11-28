using Halley.Core;
using UnityEngine;

/// <summary>
/// State of the current run, shared by gameplay and HUD. Reset by
/// <see cref="Begin"/> when a scene loads; the scene reloads after every run.
/// </summary>
public static class Run
{
    public static int Level { get; private set; }
    public static LevelRules Rules { get; private set; }
    public static RunEconomy Economy { get; private set; }
    /// <summary>The equipped trail's perk for this run.</summary>
    public static TrailAbility Ability { get; private set; } = TrailAbility.None;
    /// <summary>Crashes the trail ability can still absorb this run.</summary>
    public static int RevivesLeft;
    /// <summary>Level multiplier x trail bonus.</summary>
    public static float CoinMultiplier { get { return (Rules != null ? Rules.CoinMultiplier : 1f) * Ability.CoinScale; } }

    public static int Score;
    /// <summary>Rows passed close to a bar, in a row.</summary>
    public static int NearMissCombo;
    /// <summary>Seconds of shield left (0 = none). Counts down while flying.</summary>
    public static float ShieldTimeLeft;
    /// <summary>Full length of the current shield, for the HUD timer.</summary>
    public static float ShieldDuration;
    public static bool HasShield { get { return ShieldTimeLeft > 0f; } }
    public static int DoubleCoinPassesLeft;
    /// <summary>Rows the current double-coins pickup started with, for the HUD timer.</summary>
    public static int DoubleCoinPassesTotal;
    /// <summary>Seconds of actual flying (excludes the hold screen and the continue offer).</summary>
    public static float FlightTime;

    /// <summary>Coins the previous run earned, for the Home screen after the reload.</summary>
    public static int LastRunCoins { get; private set; }
    public static bool HasPlayed { get; private set; }
    /// <summary>True once the run has ended for good (results shown or reloading).</summary>
    public static bool Finished { get; private set; }

    /// <summary>
    /// New scene, new run. The Home screen reads <see cref="LastRunCoins"/> in
    /// Awake, before this runs from Player.Start, then it's cleared so a level
    /// switch (which also reloads) doesn't show the old run's coins again.
    /// </summary>
    public static void Begin(int level)
    {
        LastRunCoins = 0;
        Finished = false;
        Level = level;
        Rules = LevelCatalog.RulesFor(level);
        Ability = TrailCatalog.Get(HalleyStore.EquippedTrail).Ability ?? TrailAbility.None;
        RevivesLeft = Ability.Revives;
        Economy = new RunEconomy(CoinMultiplier, Rules.PassesPerCoin);
        Score = 0;
        NearMissCombo = 0;
        ShieldTimeLeft = 0f;
        ShieldDuration = 0f;
        DoubleCoinPassesLeft = 0;
        DoubleCoinPassesTotal = 0;
        FlightTime = 0f;
    }

    /// <summary>Called once the run is really over, before the scene reloads.</summary>
    public static void Finish()
    {
        HasPlayed = true;
        Finished = true;
        LastRunCoins = Economy != null ? Economy.Earned : 0;
    }

    public static int CoinsThisRun { get { return Economy != null ? Economy.Earned : 0; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Economy = null; Rules = null; Ability = TrailAbility.None; RevivesLeft = 0; LastRunCoins = 0; HasPlayed = false; Finished = false;
        Score = 0; NearMissCombo = 0; ShieldTimeLeft = 0f; ShieldDuration = 0f; DoubleCoinPassesLeft = 0; DoubleCoinPassesTotal = 0; FlightTime = 0f;
    }
}
