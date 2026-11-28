using UnityEngine;

/// <summary>
/// In-run HUD. The game's own HUD objects keep running underneath (the
/// gameplay scripts drive them) but are invisible; this mirrors their state
/// in the new style: score, coins earned this run, the hold-to-start hint and
/// the rewarded continue offer. Uses unscaled time because the game sets
/// timeScale to 0 while the continue offer is up.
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

    private int _shownScore = -1;
    private int _startBest = -1;
    private int _shownCoins = -1;
    private float _pop;
    private float _coinPop;
    private float _adWaitUntil;

    private HalleyGameBridge Bridge { get { return Router != null ? Router.Bridge : null; } }

    private void Awake()
    {
        Group.alpha = 0f;
        Group.blocksRaycasts = false;
        SetGroup(ContinueGroup, 0f, false);
        SetGroup(HoldHint, 0f, false);
        if (CoinsGroup != null) CoinsGroup.alpha = 0f;

        WatchButton.onClick.AddListener(() =>
        {
            if (Bridge == null) return;
            // Step aside so the game's own ad-loading screen is visible; come back
            // if the ad never plays, so the player can still decline.
            _adWaitUntil = Time.unscaledTime + 8f;
            Bridge.ContinueWithAd();
        });
        DeclineButton.onClick.AddListener(() => { if (Bridge != null) Bridge.DeclineContinue(); });
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool running = UIManager.isplay;

        Group.alpha = Mathf.MoveTowards(Group.alpha, running ? 1f : 0f, dt * 6f);
        if (!running || Bridge == null) { Group.blocksRaycasts = false; return; }
        Group.blocksRaycasts = true;

        if (_startBest < 0) _startBest = PlayerPrefs.GetInt("HighScore", 0);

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
        BestLabel.color = newBest ? HalleyTheme.Accent : HalleyTheme.WithAlpha(HalleyTheme.TextSecondary, 0.85f);

        // Coins earned this run
        int coins = PlayerPrefs.GetInt("coinplus", 0);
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

        // Hold-to-start hint
        bool hold = Bridge.IsWaitingForHold && !Bridge.IsContinueOffered;
        HoldHint.alpha = Mathf.MoveTowards(HoldHint.alpha, hold ? 1f : 0f, dt * 5f);
        if (HoldPulse != null)
        {
            float k = (Time.unscaledTime * 0.8f) % 1f;
            HoldPulse.localScale = Vector3.one * (0.6f + k * 0.7f);
            var img = HoldPulse.GetComponent<UnityEngine.UI.Image>();
            if (img != null) img.color = HalleyTheme.WithAlpha(HalleyTheme.Text, 0.5f * (1f - k));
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

    private static void SetGroup(CanvasGroup g, float alpha, bool interactive)
    {
        if (g == null) return;
        g.alpha = alpha;
        g.blocksRaycasts = interactive;
        g.interactable = interactive;
    }
}
