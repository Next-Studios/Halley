using UnityEngine;

/// <summary>Audio and vibration switches, developer tools (dev builds only), studio links and version.</summary>
public class HalleySettingsScreen : HalleyScreen
{
    public HalleyToggle MusicToggle;
    public HalleyToggle EffectsToggle;
    public HalleyToggle VibrationToggle;
    public UnityEngine.UI.Button TelegramButton;
    public UnityEngine.UI.Button InstagramButton;
    public UnityEngine.UI.Button WebsiteButton;
    public TMPro.TextMeshProUGUI VersionLabel;

    [Header("Developer (Editor and Development builds only)")]
    public GameObject DeveloperGroup;
    public HalleyToggle InfiniteCoinsToggle;
    public UnityEngine.UI.Button UnlockAllButton;

    private void Awake()
    {
        MusicToggle.Changed += on => Bridge.SetMusic(on);
        EffectsToggle.Changed += on => Bridge.SetEffects(on);
        if (VibrationToggle != null) VibrationToggle.Changed += on => { Haptics.Enabled = on; if (on) Haptics.Pulse(25, 160); };
        if (InfiniteCoinsToggle != null) InfiniteCoinsToggle.Changed += on =>
        {
            DevMode.InfiniteCoins = on;
            Router.Toast(on ? "Infinite coins on: purchases are free" : "Infinite coins off", on);
        };
        if (UnlockAllButton != null) UnlockAllButton.onClick.AddListener(() =>
        {
            HalleyStore.DevUnlockAll();
            Router.Toast("Every level and trail unlocked", true);
        });
        TelegramButton.onClick.AddListener(() => Bridge.OpenTelegram());
        InstagramButton.onClick.AddListener(() => Bridge.OpenInstagram());
        WebsiteButton.onClick.AddListener(() => Bridge.OpenWebsite());
    }

    protected override void OnShow()
    {
        MusicToggle.Set(Bridge.MusicOn, false, false);
        EffectsToggle.Set(Bridge.EffectsOn, false, false);
        if (VibrationToggle != null) VibrationToggle.Set(Haptics.Enabled, false, false);
        if (DeveloperGroup != null) DeveloperGroup.SetActive(DevMode.Available);
        if (InfiniteCoinsToggle != null) InfiniteCoinsToggle.Set(DevMode.InfiniteCoins, false, false);
        if (VersionLabel != null)
            VersionLabel.text = "Halley " + Application.version + "  ·  NEXT Studios" + (DevMode.Available ? "  ·  dev" : "");
    }
}
