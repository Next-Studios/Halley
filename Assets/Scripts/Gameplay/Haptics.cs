using UnityEngine;

/// <summary>
/// Short vibration pulses on Android (VibrationEffect, API 26+, which is the
/// game's minimum). Off when the player turns Vibration off in Settings.
/// </summary>
public static class Haptics
{
    private const string Key = "halley.haptics";

    public static bool Enabled
    {
        get { return PlayerPrefs.GetInt(Key, 1) == 1; }
        set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject _vibrator;
    private static AndroidJavaClass _effect;
    private static bool _failed;
#endif

    /// <param name="milliseconds">Pulse length.</param>
    /// <param name="amplitude">1-255, or -1 for the device default.</param>
    public static void Pulse(long milliseconds, int amplitude = -1)
    {
        if (!Enabled || milliseconds <= 0) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (_failed) return;
        try
        {
            if (_vibrator == null)
            {
                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                _effect = new AndroidJavaClass("android.os.VibrationEffect");
            }
            if (_vibrator == null) { _failed = true; return; }
            using (AndroidJavaObject effect = _effect.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude))
                _vibrator.Call("vibrate", effect);
        }
        catch (System.Exception)
        {
            _failed = true;
            // Also makes Unity add the VIBRATE permission to the Android manifest.
            Handheld.Vibrate();
        }
#endif
    }
}
