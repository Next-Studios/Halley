using UnityEngine;

/// <summary>
/// Power-up upgrade levels, bought in the store (Power-ups tab) and saved
/// as PlayerPrefs "halley.upgrade.Shield" / "halley.upgrade.DoubleCoins".
///
///   Shield        lasts 8 s at level 0, +2.4 s per level (20 s at max) and
///                 absorbs one hit while it lasts.
///   Double coins  lasts 10 rows at level 0, +4 rows per level (30 at max).
/// </summary>
public static class PowerUps
{
    public const int MaxLevel = 5;
    private const string Key = "halley.upgrade.";

    private static readonly int[] Costs = { 400, 800, 1400, 2200, 3200 };

    public static int Level(PickupKind kind)
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(Key + kind, 0), 0, MaxLevel);
    }

    public static void SetLevel(PickupKind kind, int level)
    {
        PlayerPrefs.SetInt(Key + kind, Mathf.Clamp(level, 0, MaxLevel));
    }

    /// <summary>Price of going from <paramref name="level"/> to the next one.</summary>
    public static int UpgradeCost(int level)
    {
        return level >= 0 && level < Costs.Length ? Costs[level] : 0;
    }

    public static float ShieldSeconds(int level) { return 8f + 2.4f * Mathf.Clamp(level, 0, MaxLevel); }
    public static int DoubleCoinRows(int level) { return 10 + 4 * Mathf.Clamp(level, 0, MaxLevel); }

    public static float ShieldSeconds() { return ShieldSeconds(Level(PickupKind.Shield)); }
    public static int DoubleCoinRows() { return DoubleCoinRows(Level(PickupKind.DoubleCoins)); }

    public static string Name(PickupKind kind) { return kind == PickupKind.Shield ? "Shield" : "Double coins"; }

    /// <summary>Duration text for a level, e.g. "12.8 s" or "18 rows".</summary>
    public static string Duration(PickupKind kind, int level)
    {
        return kind == PickupKind.Shield
            ? ShieldSeconds(level).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " s"
            : DoubleCoinRows(level) + " rows";
    }

    public static string Description(PickupKind kind)
    {
        return kind == PickupKind.Shield
            ? "Absorbs one hit while it lasts."
            : "Every coin counts twice.";
    }
}
