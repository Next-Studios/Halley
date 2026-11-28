using UnityEngine;

/// <summary>
/// In-run HUD. The game's own HUD objects keep running underneath (the
/// gameplay scripts drive them) but are invisible; this draws the run in
/// the new style: score, coins this run, callouts (near miss, milestones,
/// pickups, "Hold!"), power-up status, the rewarded continue offer and the
/// results screen. Uses unscaled time because the continue offer pauses time.
/// </summary>
public class HalleyHud : MonoBehaviour
{
    public HalleyUIRouter Router;
    public CanvasGroup Group;

    [Header("Score")]
    public RectTransform ScoreRoot;
    public TMPro.TextMeshProUGUI ScoreLabel;
    public TMPro.TextMeshProUGUI BestLabel;

    [Header("Coins this run")]
    public CanvasGroup CoinsGroup;
    public TMPro.TextMeshProUGUI CoinsLabel;

    [Header("Callouts and status")]
    public TMPro.TextMeshProUGUI CalloutLabel;
    public TMPro.TextMeshProUGUI StatusLabel;
    public HalleyPowerUpChip ShieldChip;
    public HalleyPowerUpChip CoinChip;
    public UnityEngine.UI.Image Flash;

    [Header("Hold to start")]
    public CanvasGroup HoldHint;
    public RectTransform HoldPulse;

    [Header("Continue offer")]
    public CanvasGroup ContinueGroup;
    public RectTransform ContinueCard;
    public UnityEngine.UI.Image CountdownFill;
    public TMPro.TextMeshProUGUI ContinueScore;
    public UnityEngine.UI.Button WatchButton;
    public UnityEngine.UI.Button DeclineButton;

    [Header("Results")]
    public CanvasGroup ResultsGroup;
    public RectTransform ResultsCard;
    public TMPro.TextMeshProUGUI ResultsTitle;
    public TMPro.TextMeshProUGUI ResultsScore;
    public TMPro.TextMeshProUGUI ResultsBest;
    public TMPro.TextMeshProUGUI ResultsCoins;
    public UnityEngine.UI.Button RetryButton;
    public UnityEngine.UI.Button HomeButton;

    private int _shownScore = -1;
    private int _startBest = -1;
    private int _shownCoins = -1;
    private float _pop;
    private float _coinPop;
    private float _adWaitUntil;
    private UnityEngine.UI.Image _holdPulseImage;

    private string _callout = "";
    private Color _calloutColor = Color.white;
    private float _calloutTime = -1f;
    private float _calloutHold;
    private bool _grace;
    private float _flash;

    private bool _resultsShown;
    private float _resultsTime;
    private RunSummary _summary;

    private HalleyGameBridge Bridge { get { return Router != null ? Router.Bridge : null; } }

    private void Awake()
    {
        Group.alpha = 0f;
        Group.blocksRaycasts = false;
        SetGroup(ContinueGroup, 0f, false);
        SetGroup(HoldHint, 0f, false);
        SetGroup(ResultsGroup, 0f, false);
        if (CoinsGroup != null) CoinsGroup.alpha = 0f;
        if (CalloutLabel != null) CalloutLabel.alpha = 0f;
        if (StatusLabel != null) StatusLabel.text = "";
        if (Flash != null) Flash.color = new Color(1f, 1f, 1f, 0f);
        if (HoldPulse != null) _holdPulseImage = HoldPulse.GetComponent<UnityEngine.UI.Image>();

        WatchButton.onClick.AddListener(() =>
        {
            if (Bridge == null) return;
            // Step aside so the game's own ad-loading screen is visible; come back
            // if the ad never plays, so the player can still decline.
            _adWaitUntil = Time.unscaledTime + 8f;
            Bridge.ContinueWithAd();
        });
        DeclineButton.onClick.AddListener(() => { if (Bridge != null) Bridge.DeclineContinue(); });
        if (RetryButton != null) RetryButton.onClick.AddListener(() => UIHandler.Reload(true));
        if (HomeButton != null) HomeButton.onClick.AddListener(() => UIHandler.Reload(false));
    }

    private void Start()
    {
        // Bright levels (Iceland) get dark ink; white text vanishes on snow.
        if (!HalleyTheme.IsBrightLevel) return;
        ScoreLabel.color = HalleyHudInk.Text;
        if (CoinsLabel != null) CoinsLabel.color = HalleyHudInk.Readable(HalleyTheme.Coin);
        foreach (UnityEngine.UI.Shadow s in GetComponentsInChildren<UnityEngine.UI.Shadow>(true))
            if (s.GetComponent<TMPro.TextMeshProUGUI>() != null && s.transform.IsChildOf(ScoreRoot.parent)) s.effectColor = new Color(1f, 1f, 1f, 0.45f);
        if (HoldHint != null)
        {
            foreach (TMPro.TextMeshProUGUI t in HoldHint.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) t.color = HalleyHudInk.Text;
            foreach (UnityEngine.UI.Image i in HoldHint.GetComponentsInChildren<UnityEngine.UI.Image>(true)) i.color = HalleyHudInk.Text;
        }
    }

    private void OnEnable()
    {
        GameEvents.Scored += OnScored;
        GameEvents.Milestone += OnMilestone;
        GameEvents.GraceChanged += OnGrace;
        GameEvents.PickedUp += OnPickedUp;
        GameEvents.ShieldBroken += OnShieldBroken;
        // Only take over the end of the run if this HUD has a results screen.
        if (ResultsGroup != null) GameEvents.ResultsPresenter = ShowResults;
    }

    private void OnDisable()
    {
        GameEvents.Scored -= OnScored;
        GameEvents.Milestone -= OnMilestone;
        GameEvents.GraceChanged -= OnGrace;
        GameEvents.PickedUp -= OnPickedUp;
        GameEvents.ShieldBroken -= OnShieldBroken;
        if (GameEvents.ResultsPresenter == (System.Func<RunSummary, bool>)ShowResults) GameEvents.ResultsPresenter = null;
    }

    // ---- Events -------------------------------------------------------------------

    private void OnScored(int score, bool nearMiss, int combo)
    {
        if (!nearMiss) return;
        Callout(combo > 1 ? "Close!  x" + combo : "Close!", HalleyTheme.Accent, 0.7f);
    }

    private void OnMilestone(int score)
    {
        Callout(score.ToString(), HalleyTheme.Coin, 0.9f);
        _flash = 0.35f;
    }

    private void OnGrace(bool lifted)
    {
        _grace = lifted;
        if (lifted) Callout("Hold!", HalleyTheme.Danger, 10f);
        else if (_callout == "Hold!") _calloutHold = 0f;
    }

    private void OnPickedUp(PickupKind kind)
    {
        Callout(kind == PickupKind.Shield ? "Shield" : "Double coins", kind == PickupKind.Shield ? HalleyTheme.Accent : HalleyTheme.Coin, 0.8f);
    }

    private void OnShieldBroken(Vector3 at)
    {
        Callout("Saved!", HalleyTheme.Accent, 0.7f);
        _flash = 0.25f;
    }

    private void Callout(string text, Color color, float hold)
    {
        _callout = text;
        _calloutColor = color;
        _calloutTime = 0f;
        _calloutHold = hold;
        if (CalloutLabel != null) { CalloutLabel.text = text; CalloutLabel.color = HalleyHudInk.Readable(color); }
    }

    private bool ShowResults(RunSummary summary)
    {
        if (ResultsGroup == null) return false;
        _summary = summary;
        _resultsShown = true;
        _resultsTime = 0f;
        SetGroup(ContinueGroup, 0f, false);
        if (ResultsTitle != null)
        {
            ResultsTitle.text = summary.NewBest ? "New best!" : "Run over";
            ResultsTitle.color = summary.NewBest ? HalleyTheme.Coin : HalleyTheme.Text;
        }
        if (ResultsScore != null) ResultsScore.text = "0";
        if (ResultsBest != null) ResultsBest.text = "Best  " + HalleyTheme.Number(summary.Best);
        if (ResultsCoins != null)
        {
            string mult = summary.CoinMultiplier > 1.01f ? "   (x" + summary.CoinMultiplier.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " level bonus)" : "";
            ResultsCoins.text = "+" + HalleyTheme.Number(summary.Coins) + " coins" + mult;
        }
        return true;
    }

    // ---- Frame --------------------------------------------------------------------

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool running = UIManager.isplay;

        Group.alpha = Mathf.MoveTowards(Group.alpha, running ? 1f : 0f, dt * 6f);
        if (!running || Bridge == null) { Group.blocksRaycasts = false; return; }
        Group.blocksRaycasts = true;

        if (_resultsShown) { UpdateResults(dt); return; }

        if (_startBest < 0) _startBest = RunBootstrap.BestAtSceneLoad;

        // Score with a small pop on every point
        int score = Player.score;
        if (score != _shownScore)
        {
            if (_shownScore >= 0) _pop = 1f;
            _shownScore = score;
            ScoreLabel.text = score.ToString();
        }
        _pop = Mathf.MoveTowards(_pop, 0f, dt * 5f);
        float s = 1f + 0.14f * _pop * _pop;
        ScoreRoot.localScale = new Vector3(s, s, 1f);

        bool newBest = _startBest > 0 && score > _startBest;
        BestLabel.text = newBest ? "New best" : (_startBest > 0 ? "Best  " + _startBest : "");
        BestLabel.color = newBest ? HalleyHudInk.Readable(HalleyTheme.Accent) : HalleyTheme.WithAlpha(HalleyHudInk.Secondary, 0.85f);

        // Coins earned this run
        int coins = Run.CoinsThisRun;
        if (coins != _shownCoins)
        {
            if (_shownCoins >= 0 && coins > _shownCoins) _coinPop = 1f;
            _shownCoins = coins;
            CoinsLabel.text = "+" + coins;
        }
        _coinPop = Mathf.MoveTowards(_coinPop, 0f, dt * 4f);
        if (CoinsGroup != null)
        {
            CoinsGroup.alpha = Mathf.MoveTowards(CoinsGroup.alpha, coins > 0 ? 1f : 0f, dt * 6f);
            float c = 1f + 0.18f * _coinPop * _coinPop;
            CoinsGroup.transform.localScale = new Vector3(c, c, 1f);
        }

        UpdateCallout(dt);
        UpdateStatus(dt);

        if (Flash != null)
        {
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 1.6f);
            Flash.color = new Color(1f, 1f, 1f, _flash);
        }

        // Hold-to-start hint
        bool hold = Bridge.IsWaitingForHold && !Bridge.IsContinueOffered;
        HoldHint.alpha = Mathf.MoveTowards(HoldHint.alpha, hold ? 1f : 0f, dt * 5f);
        if (HoldPulse != null)
        {
            float k = (Time.unscaledTime * 0.8f) % 1f;
            HoldPulse.localScale = Vector3.one * (0.6f + k * 0.7f);
            if (_holdPulseImage != null) _holdPulseImage.color = HalleyTheme.WithAlpha(HalleyHudInk.Text, 0.5f * (1f - k));
        }

        // Rewarded continue
        bool offer = Bridge.IsContinueOffered && Time.unscaledTime >= _adWaitUntil;
        float target = offer ? 1f : 0f;
        ContinueGroup.alpha = Mathf.MoveTowards(ContinueGroup.alpha, target, dt * 7f);
        ContinueGroup.blocksRaycasts = offer;
        ContinueGroup.interactable = offer;
        if (ContinueCard != null)
        {
            float cs = Mathf.Lerp(0.94f, 1f, HalleyScreen.EaseOut(ContinueGroup.alpha));
            ContinueCard.localScale = new Vector3(cs, cs, 1f);
        }
        if (offer)
        {
            CountdownFill.fillAmount = Bridge.ContinueTimeLeft;
            ContinueScore.text = score.ToString();
        }
    }

    private void UpdateCallout(float dt)
    {
        if (CalloutLabel == null) return;
        if (_calloutTime < 0f) { CalloutLabel.alpha = 0f; return; }

        _calloutTime += dt;
        if (_grace && _callout == "Hold!")
        {
            // Pulses until the finger comes back.
            float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f);
            CalloutLabel.alpha = 0.6f + 0.4f * p;
            CalloutLabel.rectTransform.localScale = Vector3.one * (1f + 0.08f * p);
            return;
        }

        const float pop = 0.12f, fade = 0.3f;
        float scale = _calloutTime < pop ? Mathf.Lerp(1.35f, 1f, HalleyScreen.EaseOut(_calloutTime / pop)) : 1f;
        float alpha = _calloutTime < _calloutHold ? 1f : 1f - (_calloutTime - _calloutHold) / fade;
        CalloutLabel.rectTransform.localScale = new Vector3(scale, scale, 1f);
        CalloutLabel.alpha = Mathf.Clamp01(alpha);
        if (alpha <= 0f) _calloutTime = -1f;
    }

    private void UpdateStatus(float dt)
    {
        if (ShieldChip != null)
            ShieldChip.Show(Run.ShieldDuration > 0f ? Run.ShieldTimeLeft / Run.ShieldDuration : 0f, Mathf.CeilToInt(Run.ShieldTimeLeft) + "s", dt);
        if (CoinChip != null)
            CoinChip.Show(Run.DoubleCoinPassesTotal > 0 ? Run.DoubleCoinPassesLeft / (float)Run.DoubleCoinPassesTotal : 0f, "x2  " + Run.DoubleCoinPassesLeft, dt);
        if (StatusLabel == null) return;
        string text = "";
        if (Run.HasShield) text = "Shield";
        if (Run.DoubleCoinPassesLeft > 0) text += (text.Length > 0 ? "    " : "") + "2x coins  " + Run.DoubleCoinPassesLeft;
        if (StatusLabel.text != text) StatusLabel.text = text;
    }

    private void UpdateResults(float dt)
    {
        _resultsTime += dt;
        float a = Mathf.Clamp01(_resultsTime / 0.25f);
        ResultsGroup.alpha = a;
        ResultsGroup.blocksRaycasts = true;
        ResultsGroup.interactable = a > 0.6f;
        SetGroup(ContinueGroup, 0f, false);
        HoldHint.alpha = 0f;
        if (CalloutLabel != null) CalloutLabel.alpha = 0f;
        if (ResultsCard != null)
        {
            float cs = Mathf.Lerp(0.92f, 1f, HalleyScreen.EaseOut(a));
            ResultsCard.localScale = new Vector3(cs, cs, 1f);
        }
        // Count the score up.
        if (ResultsScore != null)
        {
            float k = HalleyScreen.EaseOut(Mathf.Clamp01((_resultsTime - 0.15f) / 0.6f));
            ResultsScore.text = Mathf.RoundToInt(_summary.Score * k).ToString();
        }
        if (Input.GetKeyDown(KeyCode.Escape)) UIHandler.Reload(false);
    }

    private static void SetGroup(CanvasGroup g, float alpha, bool interactive)
    {
        if (g == null) return;
        g.alpha = alpha;
        g.blocksRaycasts = interactive;
        g.interactable = interactive;
    }
}
