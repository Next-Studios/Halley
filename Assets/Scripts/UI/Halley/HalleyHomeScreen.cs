using UnityEngine;

/// <summary>
/// Landing screen: best score, the Play triangle and a one-line run summary.
///
/// The player comet idles behind the menu and its animation traces the Play
/// triangle, so this screen keeps that triangle exactly where and how big it
/// always was (screen center, original art) and puts nothing on top of it.
/// </summary>
public class HalleyHomeScreen : HalleyScreen
{
    public UnityEngine.UI.Button PlayButton;
    public TMPro.TextMeshProUGUI HintLabel;
    public TMPro.TextMeshProUGUI BestCaption;
    public TMPro.TextMeshProUGUI BestLabel;
    public TMPro.TextMeshProUGUI LastLabel;
    public GameObject RunCoinsGroup;
    public TMPro.TextMeshProUGUI RunCoinsLabel;

    private int _lastRunCoins;

    private void Awake()
    {
        // Player.Start resets "coinplus" to 0 for the new run; Awake runs before
        // any Start, so the coins earned in the run that just ended are still here.
        _lastRunCoins = PlayerPrefs.GetInt("coinplus", 0);
        if (PlayButton != null) PlayButton.onClick.AddListener(() => Router.StartRun());
    }

    protected override void OnShow()
    {
        int best = PlayerPrefs.GetInt("HighScore", 0);
        int last = PlayerPrefs.GetInt("LastScore", 0);
        bool justPlayed = _lastRunCoins > 0 || last > 0;
        bool newBest = justPlayed && last > 0 && last >= best;

        BestLabel.text = best.ToString();
        BestCaption.text = newBest ? "New best" : "Best score";
        BestCaption.color = newBest ? HalleyTheme.Accent : HalleyTheme.TextSecondary;

        LastLabel.gameObject.SetActive(last > 0);
        LastLabel.text = "Last run  " + last;
        if (RunCoinsGroup != null) RunCoinsGroup.SetActive(_lastRunCoins > 0);
        if (RunCoinsLabel != null) RunCoinsLabel.text = "+" + _lastRunCoins;
    }

    private void Update()
    {
        // The only motion on Home besides the comet: a slow breathing hint.
        if (HintLabel != null)
        {
            float a = 0.45f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f));
            HintLabel.color = HalleyTheme.WithAlpha(HalleyTheme.TextSecondary, a);
        }
    }
}
