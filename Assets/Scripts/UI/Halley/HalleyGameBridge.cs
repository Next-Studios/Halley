using System.Text;
using UnityEngine;

/// <summary>
/// The only place the new menu touches the existing game code. Each method
/// reproduces exactly what the old menu buttons did (same calls, same order),
/// so gameplay, ads and audio behave as before.
/// Lookups are by type, not by object path, so moving or restyling the old
/// canvases doesn't break anything.
/// </summary>
public class HalleyGameBridge
{
    public readonly UIHandler UIHandler;
    public readonly ShopController Shop;
    public readonly GameController Game;
    public readonly ScreenAndCamera ScreenAndCamera;
    public readonly AudioManager Audio;
    public readonly AD RewardedAd;
    public readonly SocialMedia Social;
    public readonly NextAndPre TrailPreview;
    public readonly Behaviour CameraBlur;
    public readonly UnityEngine.UI.Text HudScore;
    public readonly GameObject HoldPanel;
    public readonly SurviveScript Survive;
    public readonly ProgressOficial SurviveCountdown;
    public readonly Advertising ContinueAds;

    public HalleyGameBridge()
    {
        UIHandler = Find<UIHandler>();
        Shop = Find<ShopController>();
        Game = Find<GameController>();
        ScreenAndCamera = Find<ScreenAndCamera>();
        Audio = Find<AudioManager>();
        RewardedAd = Find<AD>();
        Social = Find<SocialMedia>();
        TrailPreview = Find<NextAndPre>();
        Survive = Find<SurviveScript>();
        if (Survive != null) SurviveCountdown = Survive.GetComponentInChildren<ProgressOficial>(true);
        ContinueAds = Find<Advertising>();

        if (ScreenAndCamera != null)
            CameraBlur = ScreenAndCamera.GetComponent<UnityStandardAssets.ImageEffects.BlurOptimized>();

        GameObject hud = GameObject.Find("Dynamic Canvas");
        if (hud != null)
        {
            Transform score = FindDeep(hud.transform, "Score");
            if (score != null) HudScore = score.GetComponent<UnityEngine.UI.Text>();
            Transform hold = FindDeep(hud.transform, "HoldPanel");
            if (hold != null) HoldPanel = hold.gameObject;
        }

        // NextAndPre.trailnum is static and survives scene reloads, but the preview
        // strip itself reloads at the first trail. Resync so the shop labels match.
        NextAndPre.trailnum = 0;

        // AudioManager only reacts when both keys are "Mute"/"UnMute"; on a fresh
        // install they're empty, so the first toggle would silently do nothing.
        if (string.IsNullOrEmpty(PlayerPrefs.GetString("MuteSFX"))) PlayerPrefs.SetString("MuteSFX", "UnMute");
        if (string.IsNullOrEmpty(PlayerPrefs.GetString("MuteAudioEffects"))) PlayerPrefs.SetString("MuteAudioEffects", "UnMute");

        ReportMissing();
    }

    // ---- Run ------------------------------------------------------------------

    /// <summary>Same sequence as the old Play button.</summary>
    public void StartRun()
    {
        UIManager.isplay = true;
        if (HudScore != null) HudScore.enabled = true;
        if (UIHandler != null) UIHandler.Play();
        if (ScreenAndCamera != null) ScreenAndCamera.ChangeState(1);
        if (HoldPanel != null) HoldPanel.SetActive(true);
        if (CameraBlur != null) CameraBlur.enabled = false;
        if (Shop != null) Shop.ShowPlayer();
    }

    // ---- In-run state (read by the HUD) ----------------------------------------------

    /// <summary>"Hold your finger" phase: the old HoldPanel is shown at full scale.</summary>
    public bool IsWaitingForHold
    {
        get { return HoldPanel != null && HoldPanel.activeInHierarchy && HoldPanel.transform.localScale.x > 0.5f; }
    }

    /// <summary>The game offers a rewarded continue (SurviveScript shows its panel by scaling it to 1).</summary>
    public bool IsContinueOffered
    {
        get
        {
            if (Survive == null) return false;
            Vector3 s = Survive.transform.localScale;
            return s.x > 0.99f && s.y > 0.99f;
        }
    }

    /// <summary>Remaining continue time, 1..0, read from the original countdown bar.</summary>
    public float ContinueTimeLeft
    {
        get
        {
            if (SurviveCountdown == null || SurviveCountdown.LoadingBar == null) return 0f;
            return SurviveCountdown.LoadingBar.fillAmount;
        }
    }

    /// <summary>Same as the old Survive button.</summary>
    public void ContinueWithAd()
    {
        if (ContinueAds != null) ContinueAds.ShowAd();
    }

    /// <summary>Same as SurviveScript when the countdown runs out: end the run.</summary>
    public void DeclineContinue()
    {
        if (Survive == null) return;
        Survive.transform.localScale = Vector3.zero;
        Time.timeScale = 1f;
        UIHandler.ShowPauseMenu();
    }

    // ---- Menu backdrop ----------------------------------------------------------

    /// <summary>The player orb floats behind the menu; hide it where it would overlap content.</summary>
    public void SetPlayerVisible(bool visible)
    {
        if (Shop == null) return;
        if (visible) Shop.ShowPlayer(); else Shop.HidePlayer();
    }

    public void SetBlur(bool on)
    {
        LevelPostFx.SetMenuBlur(on);   // URP
        if (CameraBlur != null && !LevelPostFx.UrpActive) CameraBlur.enabled = on;   // Built-in
    }

    private TrailShowcase _showcase;
    private int _previewIndex;

    /// <summary>Shop opens: live preview of the selected trail, comet hidden, no blur.</summary>
    public void EnterShop()
    {
        // The old fixed strip of five previews is replaced by the live showcase.
        if (TrailPreview != null) TrailPreview.gameObject.SetActive(false);
        _previewIndex = HalleyStore.EquippedTrail;
        if (_showcase == null && ScreenAndCamera != null)
            _showcase = TrailShowcase.Create(ScreenAndCamera.GetComponent<Camera>(), ScreenAndCamera.MainPlayer);
        if (_showcase != null) { _showcase.gameObject.SetActive(true); _showcase.Show(_previewIndex); }
        SetPlayerVisible(false);
        SetBlur(false);
    }

    /// <summary>Shop closes.</summary>
    public void ExitShop()
    {
        if (TrailPreview != null) TrailPreview.gameObject.SetActive(false);
        if (_showcase != null) _showcase.gameObject.SetActive(false);
        SetBlur(true);
    }

    // ---- Trails ---------------------------------------------------------------

    public int PreviewIndex
    {
        get { return Mathf.Clamp(_previewIndex, 0, HalleyStore.Trails.Length - 1); }
    }

    public void PreviewNext()
    {
        if (_previewIndex < HalleyStore.Trails.Length - 1) _previewIndex++;
        if (_showcase != null) _showcase.Show(_previewIndex);
    }

    public void PreviewPrevious()
    {
        if (_previewIndex > 0) _previewIndex--;
        if (_showcase != null) _showcase.Show(_previewIndex);
    }

    public void EquipTrail(int index)
    {
        if (Shop != null) Shop.enable(index);
        else PlayerPrefs.SetInt("Trail", index);
    }

    // ---- Levels ---------------------------------------------------------------

    /// <summary>Saves the level and reloads the scene, like the old level cards.</summary>
    public void PlayLevel(int index)
    {
        if (Game != null) Game.SetLevel(index);
    }

    // ---- Audio ------------------------------------------------------------------

    // The old menu labelled the music channel "SFX" and the effects channel "Effect".
    public bool MusicOn { get { return PlayerPrefs.GetString("MuteSFX") != "Mute"; } }
    public bool EffectsOn { get { return PlayerPrefs.GetString("MuteAudioEffects") != "Mute"; } }

    public void SetMusic(bool on)
    {
        if (Audio != null) { if (on) Audio.UnMuteSFXAction(); else Audio.MuteSFXAction(); }
        else PlayerPrefs.SetString("MuteSFX", on ? "UnMute" : "Mute");
    }

    public void SetEffects(bool on)
    {
        if (Audio != null) { if (on) Audio.UnMuteAudioEffectsAction(); else Audio.MuteAudioEffectsAction(); }
        else PlayerPrefs.SetString("MuteAudioEffects", on ? "UnMute" : "Mute");
    }

    // ---- Rewards and links ----------------------------------------------------------

    public int VideoReward { get { return RewardedAd != null ? RewardedAd.coin : 100; } }

    public bool IsVideoReady { get { return RewardedAd != null && RewardedAd.IsReady; } }

    public void WatchRewardedVideo()
    {
        if (RewardedAd != null) RewardedAd.ShowAd();
    }

    public void ClaimTelegram()
    {
        OpenTelegram();
        if (RewardedAd != null) RewardedAd.AchiveThat(250); else HalleyStore.Add(250);
        if (Social != null) Social.HasSeen(0); else PlayerPrefs.SetInt("tel", 1);
    }

    public void ClaimInstagram()
    {
        OpenInstagram();
        if (RewardedAd != null) RewardedAd.AchiveThat(250); else HalleyStore.Add(250);
        if (Social != null) Social.HasSeen(1); else PlayerPrefs.SetInt("ins", 1);
    }

    public void OpenTelegram() { if (Social != null) Social.telegram(); else Application.OpenURL("https://t.me/NEXTStudios"); }
    public void OpenInstagram() { if (Social != null) Social.Instagram(); else Application.OpenURL("https://www.instagram.com/nextstudios.ir"); }
    public void OpenWebsite() { if (Social != null) Social.Website(); else Application.OpenURL("http://nextstudios.ir"); }

    public void Quit()
    {
        PlayerPrefs.Save();
        Application.Quit();
    }

    // ---- Helpers --------------------------------------------------------------

    private static T Find<T>() where T : Object
    {
        return Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform hit = FindDeep(root.GetChild(i), name);
            if (hit != null) return hit;
        }
        return null;
    }

    private void ReportMissing()
    {
        var missing = new StringBuilder();
        if (UIHandler == null) missing.Append(" UIHandler");
        if (Shop == null) missing.Append(" ShopController");
        if (Game == null) missing.Append(" GameController");
        if (ScreenAndCamera == null) missing.Append(" ScreenAndCamera");
        if (Audio == null) missing.Append(" AudioManager");
        if (RewardedAd == null) missing.Append(" AD");
        if (Social == null) missing.Append(" SocialMedia");
        if (TrailPreview == null) missing.Append(" NextAndPre");
        if (CameraBlur == null) missing.Append(" BlurOptimized");
        if (HudScore == null) missing.Append(" 'Dynamic Canvas/Score'");
        if (HoldPanel == null) missing.Append(" 'Dynamic Canvas/HoldPanel'");
        if (missing.Length > 0)
            Debug.LogError("[Halley UI] Couldn't find:" + missing + ". Those menu actions will do nothing.");
    }
}
