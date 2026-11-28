using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Glue between gameplay and the old HUD/menu: run start, the rewarded
/// continue panel, and the end of a run (results screen, then scene reload).
/// </summary>
public class UIHandler : MonoBehaviour
{
    public enum CurruntPanel { Pause, Survive, Start };

    public static CurruntPanel status;
    public static int Quality;
    public static string Music = "Unmute";

    public GameObject SurvivePanel, hold, CoinPlusobj;
    public Text CoinPlus;
    public Text CoinText;
    public AudioMixer AudioMixer;

    private int _shownRunCoins = -1;

    private void Start()
    {
        if (AudioMixer != null) AudioMixer.SetFloat("LowPass", 0);
        if (CoinText != null) CoinText.text = PlayerPrefs.GetInt("Coin", 0).ToString();
    }

    private void Update()
    {
        // Old HUD's "+N coins" label; only rewrite the text when it changes.
        int coins = Run.CoinsThisRun;
        if (coins != _shownRunCoins && CoinPlus != null)
        {
            _shownRunCoins = coins;
            CoinPlus.text = "+ " + coins;
        }
    }

    /// <summary>
    /// The run is over. Shows the results screen if one is listening (the new
    /// HUD); otherwise reloads straight away like the original game.
    /// </summary>
    public static void ShowPauseMenu()
    {
        if (Run.Finished) return;   // the countdown and the decline button can both get here
        Time.timeScale = 1f;
        PlayerPrefs.Save();

        int best = PlayerPrefs.GetInt("HighScore", 0);
        var summary = new RunSummary
        {
            Score = Run.Score,
            Best = best,
            NewBest = Run.Score > RunBootstrap.BestAtSceneLoad,
            Coins = Run.CoinsThisRun,
            CoinMultiplier = Run.Rules != null ? Run.Rules.CoinMultiplier : 1f,
            Level = Run.Level,
        };
        Run.Finish();
        LocalBests.Record(Run.Level, Run.Score);
        HalleyOnline.Service.SubmitScore(Run.Score);

        GameEvents.RaiseRunEnded(summary);
        if (!GameEvents.TryShowResults(summary)) Reload(false);
    }

    /// <summary>Reload the scene. <paramref name="playAgain"/> skips the menu and starts the next run.</summary>
    public static void Reload(bool playAgain)
    {
        Time.timeScale = 1f;
        PlayerPrefs.Save();
        RunBootstrap.AutoStart = playAgain;
        SceneManager.LoadScene(0);
    }

    public static bool StartGame(GameObject HoldPanel)
    {
        if (HoldPanel == null) return false;
        HoldPanel.SetActive(false);
        return HoldPanel.activeSelf;
    }

    public void Exit()
    {
        PlayerPrefs.Save();
        Application.Quit();
    }

    public static void ContinueWithAd(GameObject Play, GameObject SurvivePanel)
    {
        Player.State = Player.GameStatus.Continue;
        if (Player.TheCollisionedBlock != null) Destroy(Player.TheCollisionedBlock);
        SurvivePanel.transform.localScale = Vector3.zero;
    }

    public static void ShowSurvivePanel(GameObject SurvivePanel)
    {
        status = CurruntPanel.Survive;
        SurvivePanel.transform.localScale = Vector3.one;
        ProgressOficial countdown = SurvivePanel.GetComponentInChildren<ProgressOficial>();
        if (countdown != null) countdown.Speed = 40;
    }

    public void Play()
    {
        if (AudioMixer != null) AudioMixer.SetFloat("LowPass", -80);
        if (hold != null) hold.transform.localScale = Vector3.one;
        if (CoinPlusobj != null) CoinPlusobj.transform.localScale = Vector3.one;
    }

    public void closeGameObject(GameObject Close)
    {
        Close.transform.localScale = Vector3.zero;
    }

    public void OpenGameObject(GameObject Close)
    {
        Close.transform.localScale = Vector3.one;
    }
}
