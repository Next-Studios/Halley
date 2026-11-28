using UnityEngine;

/// <summary>Audio switches, studio links and version.</summary>
public class HalleySettingsScreen : HalleyScreen
{
    public HalleyToggle MusicToggle;
    public HalleyToggle EffectsToggle;
    public UnityEngine.UI.Button TelegramButton;
    public UnityEngine.UI.Button InstagramButton;
    public UnityEngine.UI.Button WebsiteButton;
    public TMPro.TextMeshProUGUI VersionLabel;

    private void Awake()
    {
        MusicToggle.Changed += on => Bridge.SetMusic(on);
        EffectsToggle.Changed += on => Bridge.SetEffects(on);
        TelegramButton.onClick.AddListener(() => Bridge.OpenTelegram());
        InstagramButton.onClick.AddListener(() => Bridge.OpenInstagram());
        WebsiteButton.onClick.AddListener(() => Bridge.OpenWebsite());
    }

    protected override void OnShow()
    {
        MusicToggle.Set(Bridge.MusicOn, false, false);
        EffectsToggle.Set(Bridge.EffectsOn, false, false);
        if (VersionLabel != null) VersionLabel.text = "Halley " + Application.version + "  ·  NEXT Studios";
    }
}
