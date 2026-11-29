using TapsellSDK;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tapsell setup (key) and the rewarded "continue the run" ad. Initialises
/// Tapsell in Awake, which runs even though ScreenAndCamera disables this
/// component in the menu, so the menu video can request ads too.
/// </summary>
public class Advertising : MonoBehaviour
{
    public enum Status { OnAdAvailable, NoAdAvailable, Error, NoNetwork, Expiring, Nothing, Shown }
    private enum MobileRotation { LockedPortrait, LockedLandscape, Unlocked, ReversedPortrait, ReversedLandscape }
    private enum AchievementMode { ResumeGame, AddCoin }

    [SerializeField] private string tapsellKey, zoneID;
    [SerializeField] private bool cashed, debugMode;
    [Tooltip("Use the Tapsell test zone for one placement in a Development Build.")]
    [SerializeField] private AdService.TestPlacement testPlacement;
    [Tooltip("Stop the Android Back button from closing the ad.")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("EnableBack")] private bool DisableBack;
    [SerializeField] private bool ImmersiveMode;
    [SerializeField] private MobileRotation Rotation;
    [SerializeField] private AchievementMode Achieve;
    [SerializeField] private GameObject SurvivePanel;
    [SerializeField] private Animator loading;
    [SerializeField] private Text CoinText;

    private TapsellAd adID;
    private bool _requesting;

    public static Status State;

    public bool Cashed { get { return cashed; } set { cashed = value; } }
    public string TapsellKey { get { return tapsellKey; } set { tapsellKey = value; } }
    public TapsellAd ID { get { return adID; } }
    public bool DebugMode { get { return debugMode; } set { debugMode = value; } }

    private void Awake()
    {
        State = Status.Nothing;
        AdService.Initialize(tapsellKey, debugMode, testPlacement);
    }

    private void Start()
    {
        RequestAd();
    }

    private void OnRewarded()
    {
        if (this == null) return;
        State = Status.Shown;
        if (SurvivePanel != null)
        {
            SurviveScript survive = SurvivePanel.GetComponent<SurviveScript>();
            if (survive != null) survive.Resume();
        }
        adID = null;
        RequestAd();
    }

    public void RequestAd()
    {
        if (_requesting) return;
        string zone = AdService.GetZone(zoneID, AdService.TestPlacement.GameContinue);
        if (!AdService.IsInitialized || string.IsNullOrEmpty(zone)) { State = Status.Error; return; }
        _requesting = true;
        Tapsell.RequestAd(zone, cashed,
            result => { _requesting = false; adID = result; State = Status.OnAdAvailable; },
            unused => { _requesting = false; State = Status.NoAdAvailable; },
            error => { _requesting = false; State = Status.Error; },
            unused => { _requesting = false; State = Status.NoNetwork; },
            result => { _requesting = false; adID = null; State = Status.Expiring; RequestAd(); });
    }

    public void ShowAd()
    {
        if (Achieve == AchievementMode.ResumeGame && loading != null) loading.SetTrigger("Load");
        if (adID == null) { RequestAd(); return; }
        TapsellShowOptions options = new TapsellShowOptions();
        options.backDisabled = DisableBack;
        options.immersiveMode = ImmersiveMode;
        options.showDialog = true;
        options.rotationMode = AD.TapsellRotation((int)Rotation);
        TapsellAd ad = adID;
        adID = null;
        AdService.ShowRewarded(ad, options, OnRewarded);
    }
}
