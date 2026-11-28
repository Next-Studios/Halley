using UnityEngine;

/// <summary>
/// Coins, catalog and ownership for the menu UI.
///
/// The old code stored trail AND level ownership in the same PlayerPrefs keys
/// ("0".."4"), so buying one could silently un-buy the other. This store uses
/// its own keys and migrates the old values once.
///
/// Coins are kept in sync with Player.Coin, because Player.EndGo writes
/// "Player.Coin + run coins" back to PlayerPrefs at the end of every run.
/// Spending only from PlayerPrefs would be refunded after the next run.
/// </summary>
public static class HalleyStore
{
    public struct Item
    {
        public string Name;
        public int Price;
        public Item(string name, int price) { Name = name; Price = price; }
    }

    // Index = GameController.SetLevel(index) and the order of GameController.Block[].
    public static readonly Item[] Levels =
    {
        new Item("World of color", 0),
        new Item("Hell", 1000),
        new Item("Iceland", 1750),
    };

    // Index = ShopController.enable(index) and ScreenAndCamera.MainPlayer[].
    public static readonly Item[] Trails =
    {
        new Item("Simple", 0),
        new Item("Color spark", 250),
        new Item("Stars", 1500),
        new Item("Line spark", 800),
        new Item("Fire", 1800),
    };

    private const string MigratedKey = "halley.store.migrated.v1";
    private const string LevelKey = "halley.level.owned.";
    private const string TrailKey = "halley.trail.owned.";

    // ---- Coins ----------------------------------------------------------------

    public static int Coins
    {
        get { return PlayerPrefs.GetInt("Coin", 0); }
    }

    public static bool TrySpend(int amount)
    {
        int coins = Coins;
        if (amount < 0 || coins < amount) return false;
        SetCoins(coins - amount);
        return true;
    }

    public static void Add(int amount)
    {
        SetCoins(Coins + amount);
    }

    private static void SetCoins(int value)
    {
        Player.Coin = value;
        PlayerPrefs.SetInt("Coin", value);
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
        if (IsLevelOwned(index)) return true;
        if (!TrySpend(Levels[index].Price)) return false;
        PlayerPrefs.SetInt(LevelKey + index, 1);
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
        if (IsTrailOwned(index)) return true;
        if (!TrySpend(Trails[index].Price)) return false;
        PlayerPrefs.SetInt(TrailKey + index, 1);
        PlayerPrefs.Save();
        return true;
    }

    // ---- Rewards --------------------------------------------------------------

    public static bool IsTelegramClaimed { get { return PlayerPrefs.GetInt("tel", 0) == 1; } }
    public static bool IsInstagramClaimed { get { return PlayerPrefs.GetInt("ins", 0) == 1; } }

    // ---- Migration --------------------------------------------------------------

    private static void EnsureMigrated()
    {
        if (PlayerPrefs.GetInt(MigratedKey, 0) == 1) return;

        // Old LevelBuy: index 0 = Hell (level 1), index 1 = Iceland (level 2).
        for (int level = 1; level < Levels.Length; level++)
        {
            if (PlayerPrefs.GetString((level - 1).ToString()) == "LevelBuaght")
                PlayerPrefs.SetInt(LevelKey + level, 1);
        }

        // Old ShopController: index = trail index.
        for (int trail = 1; trail < Trails.Length; trail++)
        {
            if (PlayerPrefs.GetString(trail.ToString()) == "TrailBuaght")
                PlayerPrefs.SetInt(TrailKey + trail, 1);
        }

        // Whatever is currently in use was obviously owned.
        PlayerPrefs.SetInt(LevelKey + PlayerPrefs.GetInt("Level", 0), 1);
        PlayerPrefs.SetInt(TrailKey + PlayerPrefs.GetInt("Trail", 0), 1);

        PlayerPrefs.SetInt(MigratedKey, 1);
        PlayerPrefs.Save();
    }
}
