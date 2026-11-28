using UnityEngine;

/// <summary>
/// Trail shop. The selected trail flies a figure-eight behind this screen
/// (TrailShowcase, world space), so the middle stays transparent; the
/// arrows step through TrailCatalog.
/// </summary>
public class HalleyShopScreen : HalleyScreen
{
    public UnityEngine.UI.Button PreviousButton;
    public UnityEngine.UI.Button NextButton;
    public TMPro.TextMeshProUGUI NameLabel;
    public TMPro.TextMeshProUGUI StatusLabel;
    public TMPro.TextMeshProUGUI AbilityLabel;
    public UnityEngine.UI.Image[] Dots;
    public UnityEngine.UI.Button ActionButton;
    public UnityEngine.UI.Image ActionBackground;
    public TMPro.TextMeshProUGUI ActionLabel;

    private void Awake()
    {
        PreviousButton.onClick.AddListener(() => { Bridge.PreviewPrevious(); Refresh(); });
        NextButton.onClick.AddListener(() => { Bridge.PreviewNext(); Refresh(); });
        ActionButton.onClick.AddListener(OnAction);
    }

    protected override void OnShow()
    {
        Bridge.EnterShop();
        Refresh();
    }

    protected override void OnHide()
    {
        Bridge.ExitShop();
    }

    private int _shownIndex = -1;

    private void Update()
    {
        // NextAndPre resets its index in Start, a frame after the shop opens.
        if (IsVisible && Bridge != null && Bridge.PreviewIndex != _shownIndex) Refresh();
    }

    private void Refresh()
    {
        int i = Bridge.PreviewIndex;
        _shownIndex = i;
        int count = HalleyStore.Trails.Length;
        HalleyStore.Item trail = HalleyStore.Trails[i];
        bool owned = HalleyStore.IsTrailOwned(i);
        bool equipped = HalleyStore.EquippedTrail == i;

        NameLabel.text = trail.Name;
        if (AbilityLabel != null)
        {
            TrailAbility ability = TrailCatalog.Get(i).Ability;
            AbilityLabel.text = ability == null || string.IsNullOrEmpty(ability.Title) ? ""
                : "<color=#" + ColorUtility.ToHtmlStringRGB(HalleyTheme.Accent) + ">" + ability.Title.ToUpperInvariant() + "</color>\n" + ability.Description;
        }
        PreviousButton.gameObject.SetActive(i > 0);
        NextButton.gameObject.SetActive(i < count - 1);

        for (int d = 0; d < Dots.Length; d++)
        {
            bool on = d == i;
            Dots[d].color = on ? HalleyTheme.Accent : HalleyTheme.WithAlpha(HalleyTheme.TextSecondary, 0.5f);
            Dots[d].rectTransform.localScale = on ? Vector3.one * 1.3f : Vector3.one;
        }

        if (equipped)
        {
            StatusLabel.text = "Equipped";
            ActionLabel.text = "Equipped";
            ActionBackground.color = HalleyTheme.Surface;
            ActionLabel.color = HalleyTheme.TextSecondary;
        }
        else if (owned)
        {
            StatusLabel.text = "Owned";
            ActionLabel.text = "Equip";
            ActionBackground.color = HalleyTheme.Accent;
            ActionLabel.color = HalleyTheme.OnAccent;
        }
        else
        {
            StatusLabel.text = HalleyTheme.Number(trail.Price) + " coins";
            ActionLabel.text = "Buy for " + HalleyTheme.Number(trail.Price);
            ActionBackground.color = HalleyTheme.Coin;
            ActionLabel.color = HalleyTheme.OnCoin;
        }
    }

    private void OnAction()
    {
        int i = Bridge.PreviewIndex;
        HalleyStore.Item trail = HalleyStore.Trails[i];

        if (HalleyStore.EquippedTrail == i)
        {
            Router.Toast(trail.Name + " is already equipped");
            return;
        }

        if (HalleyStore.IsTrailOwned(i))
        {
            Bridge.EquipTrail(i);
            Router.Toast(trail.Name + " equipped", true);
            Refresh();
            return;
        }

        if (HalleyStore.Coins < trail.Price)
        {
            int missing = trail.Price - HalleyStore.Coins;
            Router.Dialog.Show("Not enough coins",
                "You need " + HalleyTheme.Number(missing) + " more coins for " + trail.Name + ".",
                "Get coins", HalleyDialog.Style.Accent, () => Router.Open(Router.Rewards));
            return;
        }

        Router.Dialog.Show("Buy " + trail.Name + "?",
            "This costs " + HalleyTheme.Number(trail.Price) + " coins. It's equipped right away.",
            "Buy", HalleyDialog.Style.Coin, () =>
            {
                if (HalleyStore.TryBuyTrail(i))
                {
                    Bridge.EquipTrail(i);
                    Router.Toast(trail.Name + " is yours", true);
                    Refresh();
                }
            });
    }
}
