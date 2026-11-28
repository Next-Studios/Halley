using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// A checksum over the values worth cheating on (coins, high score,
/// ownership). It only deters casual PlayerPrefs editing: the key ships in
/// the app. On a mismatch nothing is wiped; the save is flagged
/// ("halley.tampered" = 1) so a future server can decide what to trust.
/// </summary>
public static class SaveGuard
{
    private const string SealKey = "halley.seal";
    private const string TamperedKey = "halley.tampered";
    private static readonly byte[] Salt = Encoding.UTF8.GetBytes("halley/next-studios/comet/v1");

    public static bool IsTampered { get { return PlayerPrefs.GetInt(TamperedKey, 0) == 1; } }

    /// <summary>Recompute after any guarded value changes.</summary>
    public static void Seal()
    {
        PlayerPrefs.SetString(SealKey, Compute());
    }

    /// <summary>Check the save once at startup. A save without a seal (first launch, or 2.1.0) is sealed as-is.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Verify()
    {
        string stored = PlayerPrefs.GetString(SealKey, "");
        if (stored.Length == 0) { Seal(); PlayerPrefs.Save(); return; }
        if (stored == Compute()) return;
        PlayerPrefs.SetInt(TamperedKey, 1);
        Seal();
        PlayerPrefs.Save();
        Debug.LogWarning("[Halley] Save checksum mismatch; the save was flagged.");
    }

    private static string Compute()
    {
        string payload = PlayerPrefs.GetInt("Coin", 0) + "|" + PlayerPrefs.GetInt("HighScore", 0) + "|" + HalleyStore.OwnershipFingerprint();
        byte[] key = new byte[Salt.Length];
        byte[] id = Encoding.UTF8.GetBytes(Application.identifier ?? "");
        for (int i = 0; i < key.Length; i++) key[i] = (byte)(Salt[i] ^ (id.Length > 0 ? id[i % id.Length] : 0));
        using (var hmac = new HMACSHA256(key))
            return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));
    }
}
