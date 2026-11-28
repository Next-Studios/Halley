using Halley.Core;
using UnityEngine;

/// <summary>
/// Coins, catalog and ownership. Every coin change in the game goes through
/// here (runs, rewarded videos, social rewards, purchases), so the wallet
/// can't be overwritten by a stale copy.
///
/// The old code stored trail AND level ownership in the same PlayerPrefs keys
/// ("0".."4"), so buying one could silently un-buy the other. This store uses
/// its own keys and migrates the old values once; levels added after 2.1.0
/// are never unlocked by the old keys (see LegacySave).
/// </summary>
public static class HalleyStore
{
    public struct Item
    {
        public string Name;
        public int Price;
        public string Difficulty;
        public float CoinMultiplier;

        public Item(string name, int price, string difficulty = "", float coinMultiplier = 1f)
        {
            Name = name; Price = price; Difficulty = difficulty; CoinMultiplier = coinMultiplier;
        }
    }

    /// <summary>Used when there is no LevelCatalog yet (index = PlayerPrefs "Level").</summary>
    private static readonly Item[] OriginalLevels =
    {
        new Item("World of color", 0, "Easy"),
        new Item("Hell", 1000, "Hard"),
        new Item("Iceland", 1750, "Hard"),
    };

    /// <summary>Every trail in store order (TrailCatalog). Index = PlayerPrefs "Trail" and the owned key.</summary>
    public static Item[] Trails { get { return TrailCatalog.StoreItems; } }

    private const string MigratedKey = "halley.store.migrated.v1";
    private const string LevelKey = "halley.level.owned.";
    private const string TrailKey = "halley.trail.owned.";

    // ---- Levels catalog -------------------------------------------------------

    private static Item[] _levels;
    private static LevelCatalog _levelsFrom;
    private static int _levelsCount = -1;

    /// <summary>Every level in store order. Index = saved level number.</summary>
    public static Item[] Levels
    {
        get
        {
            LevelCatalog catalog = LevelCatalog.Instance;
            int count = catalog != null && catalog.Levels != null ? catalog.Levels.Length : -1;
            if (_levels != null && catalog == _levelsFrom && count == _levelsCount) return _levels;

            _levelsFrom = catalog;
            _levelsCount = count;
            if (count <= 0) { _levels = OriginalLevels; return _levels; }

            _levels = new Item[count];
            for (int i = 0; i < count; i++)
            {
                LevelDefinition def = catalog.Levels[i];
                _levels[i] = def == null
                    ? (i < OriginalLevels.Length ? OriginalLevels[i] : new Item("Level " + (i + 1), 0))
                    : new Item(def.DisplayName, def.Price, def.Difficulty, def.Rules != null ? def.Rules.CoinMultiplier : 1f);
            }
            return _levels;
        }
    }

    // ---- Coins ----------------------------------------------------------------

    /// <summary>What the player can spend. With developer infinite coins this is DevMode.ShownCoins.</summary>
    public static int Coins
    {
        get { return DevMode.InfiniteCoins ? DevMode.ShownCoins : RealCoins; }
    }

    /// <summary>The saved wallet, whatever developer mode says.</summary>
    public static int RealCoins
    {
        get { return PlayerPrefs.GetInt("Coin", 0); }
    }

    public static bool TrySpend(int amount)
    {
        if (amount < 0) return false;
        if (DevMode.InfiniteCoins) return true;   // test purchases cost nothing
        int coins = RealCoins;
        if (coins < amount) return false;
        SetCoins(coins - amount);
        return true;
    }

    public static void Add(int amount)
    {
        if (amount <= 0) return;
        SetCoins(RealCoins + amount);
    }

    private static void SetCoins(int value)
    {
        Player.Coin = value;
        PlayerPrefs.SetInt("Coin", value);
        SaveGuard.Seal();
        PlayerPrefs.Save();
    }

    // ---- Levels ---------------------------------------------------------------

    public static int CurrentLevel
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("Level", 0), 0, Levels.Length - 1); }
    }

    public static bool IsLevelOwned(int index)
    {
        EnsureMigrated();
        return index == 0 || PlayerPrefs.GetInt(LevelKey + index, 0) == 1;
    }

    public static bool TryBuyLevel(int index)
    {
        if (index < 0 || index >= Levels.Length) return false;
        if (IsLevelOwned(index)) return true;
        if (!TrySpend(Levels[index].Price)) return false;
        PlayerPrefs.SetInt(LevelKey + index, 1);
        SaveGuard.Seal();
        PlayerPrefs.Save();
        return true;
    }

    // ---- Trails ---------------------------------------------------------------

    public static int EquippedTrail
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("Trail", 0), 0, Trails.Length - 1); }
    }

    public static bool IsTrailOwned(int index)
    {
        EnsureMigrated();
        return index == 0 || PlayerPrefs.GetInt(TrailKey + index, 0) == 1;
    }

    public static bool TryBuyTrail(int index)
    {
        if (index < 0 || index >= Trails.Length) return false;
        if (IsTrailOwned(index)) return true;
        if (!TrySpend(Trails[index].Price)) return false;
        PlayerPrefs.SetInt(TrailKey + index, 1);
        SaveGuard.Seal();
        PlayerPrefs.Save();
        return true;
    }

    // ---- Power-up upgrades ------------------------------------------------------

    /// <summary>Buys the next level of a power-up. False if maxed or not affordable.</summary>
    public static bool TryUpgrade(PickupKind kind)
    {
        int level = PowerUps.Level(kind);
        if (level >= PowerUps.MaxLevel) return false;
        if (!TrySpend(PowerUps.UpgradeCost(level))) return false;
        PowerUps.SetLevel(kind, level + 1);
        SaveGuard.Seal();
        PlayerPrefs.Save();
        return true;
    }

    // ---- Developer ----------------------------------------------------------------

    /// <summary>Developer only: owns every level and trail.</summary>
    public static void DevUnlockAll()
    {
        if (!DevMode.Available) return;
        EnsureMigrated();
        for (int i = 0; i < Levels.Length; i++) PlayerPrefs.SetInt(LevelKey + i, 1);
        for (int i = 0; i < Trails.Length; i++) PlayerPrefs.SetInt(TrailKey + i, 1);
        SaveGuard.Seal();
        PlayerPrefs.Save();
    }

    /// <summary>Developer only: adds real coins to the wallet.</summary>
    public static void DevGiveCoins(int amount)
    {
        if (DevMode.Available) Add(amount);
    }

    // ---- Rewards --------------------------------------------------------------

    public static bool IsTelegramClaimed { get { return PlayerPrefs.GetInt("tel", 0) == 1; } }
    public static bool IsInstagramClaimed { get { return PlayerPrefs.GetInt("ins", 0) == 1; } }

    // ---- Migration --------------------------------------------------------------

    private static void EnsureMigrated()
    {
        if (PlayerPrefs.GetInt(MigratedKey, 0) == 1) return;

        // Only the three original levels ever used the old string keys.
        foreach (int level in LegacySave.OwnedLevels(PlayerPrefs.GetString, Levels.Length))
            PlayerPrefs.SetInt(LevelKey + level, 1);

        foreach (int trail in LegacySave.OwnedTrails(PlayerPrefs.GetString, Trails.Length))
            PlayerPrefs.SetInt(TrailKey + trail, 1);

        // Whatever is currently in use was obviously owned.
        int currentLevel = PlayerPrefs.GetInt("Level", 0);
        if (currentLevel < LegacySave.OriginalLevelCount) PlayerPrefs.SetInt(LevelKey + currentLevel, 1);
        PlayerPrefs.SetInt(TrailKey + PlayerPrefs.GetInt("Trail", 0), 1);

        PlayerPrefs.SetInt(MigratedKey, 1);
        SaveGuard.Seal();
        PlayerPrefs.Save();
    }

    /// <summary>Ownership keys, for SaveGuard's checksum.</summary>
    internal static string OwnershipFingerprint()
    {
        var sb = new System.Text.StringBuilder();
        // Fixed length, so adding levels or trails later doesn't change the fingerprint.
        for (int i = 0; i < 16; i++) sb.Append(PlayerPrefs.GetInt(LevelKey + i, 0));
        sb.Append('|');
        for (int i = 0; i < 16; i++) sb.Append(PlayerPrefs.GetInt(TrailKey + i, 0));
        sb.Append('|').Append(PowerUps.Level(PickupKind.Shield)).Append(PowerUps.Level(PickupKind.DoubleCoins));
        return sb.ToString();
    }
}
