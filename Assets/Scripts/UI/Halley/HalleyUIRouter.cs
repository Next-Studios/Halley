using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the menu: which screen is open, the top bar and tab bar, Back/Escape,
/// dialogs, toasts and the coin counter. Hides itself when a run starts; the
/// scene reloads after every run, so the menu always comes back fresh.
/// </summary>
public class HalleyUIRouter : MonoBehaviour
{
    public HalleyUIKit Kit = new HalleyUIKit();

    [Header("Root")]
    public Canvas Canvas;
    public CanvasGroup RootGroup;
    public UnityEngine.UI.Image Scrim;

    [Header("Screens")]
    public HalleyHomeScreen Home;
    public HalleyLevelsScreen Levels;
    public HalleyShopScreen Shop;
    public HalleyBoostsScreen Boosts;
    public HalleySettingsScreen Settings;
    public HalleyRewardsScreen Rewards;
    public HalleyAccountScreen Account;
    public HalleyLeaderboardScreen Leaderboard;

    [Header("Top bar")]
    public TMPro.TextMeshProUGUI TitleLabel;
    public UnityEngine.UI.Button BackButton;
    public UnityEngine.UI.Button ProfileButton;
    public UnityEngine.UI.Button LeaderboardButton;
    public UnityEngine.UI.Button GiftButton;
    public GameObject GiftBadge;
    public UnityEngine.UI.Button CoinPill;
    public TMPro.TextMeshProUGUI CoinLabel;

    [Header("Tab bar")]
    public GameObject TabBar;
    public HalleyTab[] Tabs;

    [Header("Overlays")]
    public HalleyDialog Dialog;
    public HalleyToast ToastView;

    public HalleyGameBridge Bridge { get; private set; }

    private HalleyScreen _current;
    private readonly Stack<HalleyScreen> _history = new Stack<HalleyScreen>();
    private bool _inRun;
    private float _shownCoins;
    private float _scrimTarget;

    private HalleyScreen[] AllScreens
    {
        get { return new HalleyScreen[] { Home, Levels, Shop, Boosts, Settings, Rewards, Account, Leaderboard }; }
    }

    private void Awake()
    {
        Bridge = new HalleyGameBridge();

        foreach (HalleyScreen s in AllScreens)
        {
            if (s == null) continue;
            s.Router = this;
            if (s != Home) s.Hide(false);
        }

        foreach (HalleyTab tab in Tabs)
        {
            HalleyTab t = tab;
            t.Button.onClick.AddListener(() => Open(t.Target));
        }

        BackButton.onClick.AddListener(Back);
        ProfileButton.onClick.AddListener(() => Open(Account));
        if (LeaderboardButton != null) LeaderboardButton.onClick.AddListener(() => Open(Leaderboard));
        GiftButton.onClick.AddListener(() => Open(Rewards));
        CoinPill.onClick.AddListener(() => Open(Rewards));
    }

    private void Start()
    {
        _shownCoins = HalleyStore.Coins;
        CoinLabel.text = HalleyTheme.Number(HalleyStore.Coins);
        _current = null;
        Open(Home, false);
        if (Scrim != null) Scrim.color = HalleyTheme.WithAlpha(HalleyTheme.Scrim, _scrimTarget);

        // "Play again" on the results screen reloads the scene and skips the menu.
        if (RunBootstrap.ConsumeAutoStart()) StartRun();
    }

    // ---- Navigation ---------------------------------------------------------------

    public void Open(HalleyScreen screen) { Open(screen, true); }

    public void Open(HalleyScreen screen, bool animate)
    {
        if (screen == null || screen == _current) return;
        if (Dialog != null && Dialog.IsOpen) Dialog.Close();

        bool isTab = IsTabRoot(screen);
        if (_current != null)
        {
            if (isTab) _history.Clear();
            else _history.Push(_current);
            _current.Hide(animate);
        }

        _current = screen;
        ApplyChrome(screen);
        screen.Show(animate);
    }

    public void Back()
    {
        if (_inRun) return;
        if (Dialog != null && Dialog.IsOpen) { Dialog.Close(); return; }
        if (_current != null && _current.OnBack()) return;

        if (_history.Count > 0)
        {
            HalleyScreen previous = _history.Pop();
            _current.Hide(true);
            _current = previous;
            ApplyChrome(previous);
            previous.Show(true);
            return;
        }

        if (_current != Home) { Open(Home); return; }

        Dialog.Show("Quit Halley?", "", "Quit", HalleyDialog.Style.Danger, Bridge.Quit, "Stay");
    }

    public void Toast(string message, bool positive = false)
    {
        if (ToastView != null) ToastView.Show(message, positive);
    }

    // ---- Run --------------------------------------------------------------------

    public void StartRun()
    {
        if (_inRun) return;
        _inRun = true;
        if (Dialog != null) Dialog.Close();
        StartCoroutine(StartRunRoutine());
    }

    private IEnumerator StartRunRoutine()
    {
        RootGroup.interactable = false;
        RootGroup.blocksRaycasts = false;
        float start = RootGroup.alpha;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.15f;
            RootGroup.alpha = Mathf.Lerp(start, 0f, Mathf.Clamp01(t));
            yield return null;
        }
        RootGroup.alpha = 0f;
        if (_current != null) _current.Hide(false);
        Canvas.enabled = false;
        Bridge.SetPlayerVisible(true);
        Bridge.StartRun();
    }

    // ---- Frame ------------------------------------------------------------------

    private void Update()
    {
        if (_inRun) return;

        if (Input.GetKeyDown(KeyCode.Escape)) Back();

        // Coins can change behind our back (rewarded ads, social rewards), so poll.
        int coins = HalleyStore.Coins;
        if (!Mathf.Approximately(_shownCoins, coins))
        {
            _shownCoins = Mathf.MoveTowards(_shownCoins, coins, Mathf.Max(1f, Mathf.Abs(coins - _shownCoins) * 6f * Time.unscaledDeltaTime));
            CoinLabel.text = HalleyTheme.Number(Mathf.RoundToInt(_shownCoins));
        }

        if (Scrim != null)
        {
            Color c = Scrim.color;
            c.a = Mathf.MoveTowards(c.a, _scrimTarget, Time.unscaledDeltaTime * 2.5f);
            Scrim.color = c;
        }
    }

    // ---- Chrome -------------------------------------------------------------------

    private bool IsTabRoot(HalleyScreen screen)
    {
        foreach (HalleyTab tab in Tabs) if (tab.Target == screen) return true;
        return false;
    }

    private void ApplyChrome(HalleyScreen screen)
    {
        TitleLabel.text = screen.Title;
        TabBar.SetActive(screen.ShowTabBar);
        BackButton.gameObject.SetActive(screen.ShowBackButton);
        ProfileButton.gameObject.SetActive(screen.ShowProfileButton);
        if (LeaderboardButton != null) LeaderboardButton.gameObject.SetActive(screen.ShowProfileButton);
        GiftButton.gameObject.SetActive(screen.ShowGiftButton);
        if (GiftBadge != null) GiftBadge.SetActive(Rewards != null && Rewards.HasUnclaimed);

        // The coin pill sits left of the gift button, or takes its place when it's hidden.
        var pill = (RectTransform)CoinPill.transform;
        float right = HalleyTheme.Gutter - 24f;
        if (screen.ShowGiftButton) right += HalleyTheme.IconButton;
        pill.anchoredPosition = new Vector2(-right, pill.anchoredPosition.y);

        foreach (HalleyTab tab in Tabs) tab.SetSelected(tab.Target == screen);

        _scrimTarget = HalleyTheme.ScrimAlpha(screen.ScrimAlpha);
        if (screen != Shop)
        {
            Bridge.SetPlayerVisible(screen.ShowPlayer);
            Bridge.SetBlur(screen.CameraBlur);
        }
    }
}
