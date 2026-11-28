using UnityEngine;

/// <summary>
/// Developer switches for testing the store. Only active in the Editor and
/// in Development builds, so a release build can never turn them on, even
/// if the PlayerPrefs key is set.
///
/// Infinite coins: every price is affordable and nothing is deducted; the
/// real wallet is left untouched, so turning it off restores the real count.
/// Toggle from Halley > Developer in the Editor, or Settings > Developer in
/// a Development build.
/// </summary>
public static class DevMode
{
    private const string InfiniteKey = "halley.dev.infiniteCoins";
    public const int ShownCoins = 999999;

    /// <summary>True when developer tools may be used at all (Editor or Development build).</summary>
    public static bool Available
    {
        get { return Application.isEditor || Debug.isDebugBuild; }
    }

    public static bool InfiniteCoins
    {
        get { return Available && PlayerPrefs.GetInt(InfiniteKey, 0) == 1; }
        set
        {
            if (!Available) return;
            PlayerPrefs.SetInt(InfiniteKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
