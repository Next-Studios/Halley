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
    [Tooltip("Stop the Android Back button from closing the ad.")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("EnableBack")] private bool DisableBack;
    [SerializeField] private bool ImmersiveMode;
    [SerializeField] private MobileRotation Rotation;
    [SerializeField] private AchievementMode Achieve;
    [SerializeField] private GameObject SurvivePanel;
    [SerializeField] private Animator loading;
    [SerializeField] private Text CoinText;

    private TapsellAd adID = null;

    public static Status State;

    public bool Cashed { get { return cashed; } set { cashed = value; } }
    public string TapsellKey { get { return tapsellKey; } set { tapsellKey = value; } }
    public TapsellAd ID { get { return adID; } }
    public bool DebugMode { get { return debugMode; } set { debugMode = value; } }

    private void Awake()
    {
        State = Status.Nothing;
        AdService.Initialize(tapsellKey, debugMode);
    }

    private void Start()
    {
        AdService.SetRewardHandler(zoneID, OnRewarded);
        RequestAd();
    }

    private void OnRewarded()
    {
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
        if (!AdService.IsInitialized) { State = Status.Error; return; }
        Tapsell.RequestAd(zoneID, cashed,
            result => { adID = result; State = Status.OnAdAvailable; },
            zone => { State = Status.NoAdAvailable; },
            error => { State = Status.Error; },
            zone => { State = Status.NoNetwork; },
            result => { adID = null; State = Status.Expiring; RequestAd(); });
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
        Tapsell.ShowAd(adID, options);
    }
}
