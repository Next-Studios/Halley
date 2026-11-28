using UnityEditor;
using UnityEngine;

/// <summary>
/// Halley > Developer: test the store without grinding coins. Works in and
/// out of Play Mode (the settings live in PlayerPrefs). Release builds
/// ignore all of it (DevMode.Available is false there).
/// </summary>
public static class HalleyDeveloperMenu
{
    private const string Infinite = "Halley/Developer/Infinite Coins";

    [MenuItem(Infinite, false, 100)]
    private static void ToggleInfinite()
    {
        DevMode.InfiniteCoins = !DevMode.InfiniteCoins;
        Debug.Log("[Halley Dev] Infinite coins " + (DevMode.InfiniteCoins ? "ON: purchases are free; the real wallet is untouched." : "OFF."));
    }

    [MenuItem(Infinite, true)]
    private static bool ToggleInfiniteValidate()
    {
        Menu.SetChecked(Infinite, DevMode.InfiniteCoins);
        return true;
    }

    [MenuItem("Halley/Developer/Unlock All Levels and Trails", false, 101)]
    private static void UnlockAll()
    {
        HalleyStore.DevUnlockAll();
        Debug.Log("[Halley Dev] Every level and trail is owned.");
    }

    [MenuItem("Halley/Developer/Max All Power-ups", false, 102)]
    private static void MaxPowerUps()
    {
        foreach (PickupKind kind in new[] { PickupKind.Shield, PickupKind.DoubleCoins })
            PowerUps.SetLevel(kind, PowerUps.MaxLevel);
        SaveGuard.Seal();
        PlayerPrefs.Save();
        Debug.Log("[Halley Dev] Power-ups at level " + PowerUps.MaxLevel + ".");
    }

    [MenuItem("Halley/Developer/Give 10,000 Coins", false, 103)]
    private static void GiveCoins()
    {
        HalleyStore.DevGiveCoins(10000);
        Debug.Log("[Halley Dev] Wallet: " + HalleyStore.RealCoins + " coins.");
    }

    [MenuItem("Halley/Developer/Reset Save Data...", false, 120)]
    private static void ResetSave()
    {
        if (!EditorUtility.DisplayDialog("Reset save data",
            "Delete every PlayerPrefs value for this project on this machine (coins, best score, unlocks, upgrades, settings)?\n\nThis can't be undone.",
            "Delete", "Cancel")) return;
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("[Halley Dev] Save data deleted.");
    }
}
