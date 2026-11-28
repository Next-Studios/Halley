/// <summary>Ways to earn free coins: rewarded video and social follows.</summary>
public class HalleyRewardsScreen : HalleyScreen
{
    public HalleyRewardRow VideoRow;
    public HalleyRewardRow TelegramRow;
    public HalleyRewardRow InstagramRow;

    private const int SocialReward = 250;

    private void Awake()
    {
        VideoRow.ActionButton.onClick.AddListener(() =>
        {
            bool ready = Bridge.IsVideoReady;
            Bridge.WatchRewardedVideo(); // also requests a new ad when none is loaded
            if (!ready) Router.Toast("No video yet. Try again in a moment.");
        });

        TelegramRow.ActionButton.onClick.AddListener(() =>
        {
            if (HalleyStore.IsTelegramClaimed) { Bridge.OpenTelegram(); return; }
            Bridge.ClaimTelegram();
            Router.Toast("+" + SocialReward + " coins", true);
            OnShow();
        });

        InstagramRow.ActionButton.onClick.AddListener(() =>
        {
            if (HalleyStore.IsInstagramClaimed) { Bridge.OpenInstagram(); return; }
            Bridge.ClaimInstagram();
            Router.Toast("+" + SocialReward + " coins", true);
            OnShow();
        });
    }

    protected override void OnShow()
    {
        VideoRow.SetState("Watch", Bridge.VideoReward, false);
        TelegramRow.SetState("Join", SocialReward, HalleyStore.IsTelegramClaimed);
        InstagramRow.SetState("Follow", SocialReward, HalleyStore.IsInstagramClaimed);
    }

    public bool HasUnclaimed
    {
        get { return !HalleyStore.IsTelegramClaimed || !HalleyStore.IsInstagramClaimed; }
    }
}
