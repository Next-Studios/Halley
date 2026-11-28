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

    public static int Score;
    /// <summary>Rows passed close to a bar, in a row.</summary>
    public static int NearMissCombo;
    public static bool HasShield;
    public static int DoubleCoinPassesLeft;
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
        Economy = new RunEconomy(Rules.CoinMultiplier, Rules.PassesPerCoin);
        Score = 0;
        NearMissCombo = 0;
        HasShield = false;
        DoubleCoinPassesLeft = 0;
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
        Economy = null; Rules = null; LastRunCoins = 0; HasPlayed = false; Finished = false;
        Score = 0; NearMissCombo = 0; HasShield = false; DoubleCoinPassesLeft = 0; FlightTime = 0f;
    }
}
