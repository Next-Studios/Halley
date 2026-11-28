using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>App-wide startup settings and the one-shot "play again" flag.</summary>
public static class RunBootstrap
{
    /// <summary>Set by Retry on the results screen; the menu starts the next run right away.</summary>
    public static bool AutoStart;

    /// <summary>High score when the current scene loaded, to tell whether this run set a new best.</summary>
    public static int BestAtSceneLoad { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        // Android defaults to 30 fps; the comet follows the finger, so 60 feels much better.
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        Input.multiTouchEnabled = true;
        AutoStart = false;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        BestAtSceneLoad = PlayerPrefs.GetInt("HighScore", 0);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BestAtSceneLoad = PlayerPrefs.GetInt("HighScore", 0);
    }

    /// <summary>Returns the play-again flag and clears it.</summary>
    public static bool ConsumeAutoStart()
    {
        bool value = AutoStart;
        AutoStart = false;
        return value;
    }
}
