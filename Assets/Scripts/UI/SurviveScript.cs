using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The rewarded "continue" panel (old HUD; the new HUD draws its own card on
/// top and drives this one). Shown by scaling to 1. Ends the run when the
/// countdown runs out, Back is pressed, or no ad can be shown.
/// </summary>
public class SurviveScript : MonoBehaviour
{
    public GameObject ProgressSurvive, LoadingPanel;
    public Text Score, FinalScore, HighScore;

    public static bool IsWatched = false;

    private GameObject Play;
    private ProgressOficial _countdown;
    private bool _wasShown;

    private void Awake()
    {
        IsWatched = false;
        Play = GameObject.FindWithTag("Player");
        if (ProgressSurvive != null) _countdown = ProgressSurvive.GetComponent<ProgressOficial>();
    }

    private bool IsShown { get { return transform.localScale.x > 0.99f; } }

    private void Update()
    {
        bool shown = IsShown;
        if (shown && !_wasShown && HighScore != null)
            HighScore.text = "High Score : " + PlayerPrefs.GetInt("HighScore");

        // Skip the first frame the panel is up: the ad state may still be from the menu.
        if (shown && _wasShown)
        {
            switch (Advertising.State)
            {
                case Advertising.Status.NoAdAvailable:
                case Advertising.Status.Error:
                case Advertising.Status.NoNetwork:
                case Advertising.Status.Expiring:
                    IsWatched = true;
                    Close();
                    break;
            }
        }
        _wasShown = shown;

        if (IsShown && (Input.GetKeyDown(KeyCode.Escape) || (_countdown != null && _countdown.Done)))
            Close();
    }

    private void Close()
    {
        transform.localScale = Vector3.zero;
        Time.timeScale = 1;
        UIHandler.ShowPauseMenu();
    }

    /// <summary>Called by Advertising when the rewarded video completed.</summary>
    public void Resume()
    {
        if (_countdown == null) _countdown = GetComponentInChildren<ProgressOficial>();
        if (_countdown != null) { _countdown.Speed = 0; _countdown.Renew(); }
        transform.localScale = Vector3.zero;
        Time.timeScale = 1;
        IsWatched = true;
        if (LoadingPanel != null) LoadingPanel.SetActive(false);
        UIHandler.ContinueWithAd(Play, gameObject);
        GameEvents.RaiseContinued();
    }
}
