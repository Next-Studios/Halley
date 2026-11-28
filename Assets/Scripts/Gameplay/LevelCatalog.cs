using Halley.Core;
using UnityEngine;

/// <summary>
/// Every level in store order, plus game-wide tuning. Lives at
/// Assets/Resources/Halley/LevelCatalog.asset (Halley > Build Levels makes it).
/// When it's missing the game falls back to the original three levels as
/// they are wired on GameController, with the original rules.
/// </summary>
[CreateAssetMenu(menuName = "Halley/Level Catalog", fileName = "LevelCatalog")]
public class LevelCatalog : ScriptableObject
{
    public const string ResourcePath = "Halley/LevelCatalog";

    [Tooltip("Index = saved level number. Append only.")]
    public LevelDefinition[] Levels = new LevelDefinition[0];

    [Header("Feel")]
    [Tooltip("Seconds you can lift your finger before the run ends. The game does not slow down meanwhile.")]
    [Range(0f, 1f)] public float GraceSeconds = 0.3f;
    [Tooltip("Sweep the comet's path between frames so fast swipes can't pass through bars.")]
    public bool SweptCollision = true;
    [Tooltip("Passing this close (world units) to a bar counts as a near miss.")]
    public float NearMissDistance = 0.25f;
    [Tooltip("Flash and chime every N points. 0 = off.")]
    public int MilestoneEvery = 25;
    [Tooltip("Camera shake on a hit, in world units.")]
    public float HitShake = 0.18f;
    [Tooltip("Pause after a hit before the continue offer or results.")]
    public float HitPause = 0.4f;

    [Header("Pickups")]
    [Range(0f, 1f)] public float PickupChance = 0.12f;
    public int PickupFromScore = 10;
    [Tooltip("Unused: pickup durations come from the store upgrades (PowerUps).")]
    public int DoubleCoinPasses = 10;

    private static LevelCatalog _instance;
    private static bool _loaded;

    /// <summary>The catalog asset, or null if it hasn't been built yet.</summary>
    public static LevelCatalog Instance
    {
        get
        {
            if (!_loaded)
            {
                _instance = Resources.Load<LevelCatalog>(ResourcePath);
                _loaded = true;
            }
            return _instance;
        }
    }

    public static int Count
    {
        get
        {
            LevelCatalog c = Instance;
            return c != null && c.Levels != null && c.Levels.Length > 0 ? c.Levels.Length : LegacySave.OriginalLevelCount;
        }
    }

    /// <summary>The level at <paramref name="index"/>, or null (use the legacy wiring).</summary>
    public static LevelDefinition Get(int index)
    {
        LevelCatalog c = Instance;
        if (c == null || c.Levels == null || index < 0 || index >= c.Levels.Length) return null;
        return c.Levels[index];
    }

    /// <summary>Rules for a level; the original game's numbers when no catalog exists.</summary>
    public static LevelRules RulesFor(int index)
    {
        LevelDefinition def = Get(index);
        return def != null && def.Rules != null ? def.Rules : OriginalRules();
    }

    /// <summary>The 2.1.0 game: speed 10 + 0.5*sqrt(t), spacing 8, 1 in 4 rows sliding.</summary>
    public static LevelRules OriginalRules()
    {
        return new LevelRules
        {
            StartSpeed = 10f, Acceleration = 0.5f, MaxSpeed = 30f,
            GapStart = 2.08f, GapMin = 2.08f, SpacingStart = 8f, SpacingMin = 8f, RampScore = 0,
            MaxLateralStep = 10f,
            Patterns = new[] { new PatternRule(PatternKind.Static, 0, 3f), new PatternRule(PatternKind.Slider, 1, 1f) },
            SliderSpeed = 2f, CoinMultiplier = 1f, PassesPerCoin = 2, NearMissBonus = 0,
        };
    }

    // Global feel settings with defaults when no catalog exists.
    public static float Grace { get { return Instance != null ? Instance.GraceSeconds : 0.3f; } }
    public static bool Swept { get { return Instance == null || Instance.SweptCollision; } }
    public static float NearMiss { get { return Instance != null ? Instance.NearMissDistance : 0.25f; } }
    public static int MilestoneStep { get { return Instance != null ? Instance.MilestoneEvery : 25; } }

#if UNITY_EDITOR
    /// <summary>Lets the level builder refresh the cache after creating the asset.</summary>
    public static void ClearCache() { _instance = null; _loaded = false; }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { _instance = null; _loaded = false; }
}
