using TapsellSDK;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Menu rewarded video: watch it, get <see cref="coin"/> coins.</summary>
public class AD : MonoBehaviour
{
    public int coin;
    private enum MobileRotation { LockedPortrait, LockedLandscape, Unlocked, ReversedPortrait, ReversedLandscape }

    [SerializeField] private string zoneID;
    [SerializeField] private bool cashed;
    [Tooltip("Stop the Android Back button from closing the ad.")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("EnableBack")] private bool DisableBack;
    [SerializeField] private bool ImmersiveMode;
    [SerializeField] private MobileRotation Rotation = MobileRotation.LockedPortrait;
    [SerializeField] private Text CoinText;

    private TapsellAd adID = null;
    private bool _requesting;

    /// <summary>True when a rewarded video is loaded and ShowAd() will play it.</summary>
    public bool IsReady { get { return adID != null; } }

    private void Start()
    {
        RequestAd();
    }

    public void RequestAd()
    {
        if (_requesting || !AdService.IsInitialized) return;
        string zone = AdService.GetZone(zoneID, AdService.TestPlacement.VideoCoin);
        if (string.IsNullOrEmpty(zone)) return;
        _requesting = true;
        Tapsell.RequestAd(zone, cashed,
            result => { adID = result; _requesting = false; },
            zone => { _requesting = false; },
            error => { _requesting = false; },
            zone => { _requesting = false; },
            result => { adID = null; _requesting = false; RequestAd(); });
    }

    public void ShowAd()
    {
        if (adID == null) { RequestAd(); return; }
        TapsellShowOptions options = new TapsellShowOptions();
        options.backDisabled = DisableBack;
        options.immersiveMode = ImmersiveMode;
        options.showDialog = true;
        options.rotationMode = TapsellRotation((int)Rotation);
        TapsellAd ad = adID;
        adID = null;
        AdService.ShowRewarded(ad, options, () =>
        {
            if (this == null) return;
            AchiveThat(coin);
            RequestAd();
        });
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused && adID == null && enabled) RequestAd();
    }

    /// <summary>Adds coins to the wallet (also used for the social rewards).</summary>
    public void AchiveThat(int value)
    {
        HalleyStore.Add(value);
        if (CoinText != null) CoinText.text = HalleyStore.Coins.ToString();
    }

    internal static int TapsellRotation(int rotation)
    {
        switch (rotation)
        {
            case 0: return TapsellShowOptions.ROTATION_LOCKED_PORTRAIT;
            case 1: return TapsellShowOptions.ROTATION_LOCKED_LANDSCAPE;
            case 3: return TapsellShowOptions.ROTATION_LOCKED_REVERSED_PORTRAIT;
            case 4: return TapsellShowOptions.ROTATION_LOCKED_REVERSED_LANDSCAPE;
            default: return TapsellShowOptions.ROTATION_UNLOCKED;
        }
    }
}
