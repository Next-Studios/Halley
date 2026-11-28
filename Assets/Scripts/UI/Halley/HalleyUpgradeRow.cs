using UnityEngine;

/// <summary>One power-up in the Power-ups tab: duration now and next, level pips, upgrade button.</summary>
public class HalleyUpgradeRow : MonoBehaviour
{
    public PickupKind Kind;
    public TMPro.TextMeshProUGUI NameLabel;
    public TMPro.TextMeshProUGUI DetailLabel;
    public TMPro.TextMeshProUGUI DurationLabel;
    public UnityEngine.UI.Image[] Pips;
    public UnityEngine.UI.Button ActionButton;
    public UnityEngine.UI.Image ActionBackground;
    public TMPro.TextMeshProUGUI ActionLabel;

    public void Refresh()
    {
        int level = PowerUps.Level(Kind);
        bool maxed = level >= PowerUps.MaxLevel;
        Color tint = Kind == PickupKind.Shield ? HalleyTheme.Accent : HalleyTheme.Coin;

        NameLabel.text = PowerUps.Name(Kind);
        DetailLabel.text = PowerUps.Description(Kind);
        DurationLabel.text = maxed
            ? PowerUps.Duration(Kind, level) + "   max"
            : PowerUps.Duration(Kind, level) + "  >  " + PowerUps.Duration(Kind, level + 1);
        DurationLabel.color = tint;

        for (int i = 0; i < Pips.Length; i++)
            if (Pips[i] != null) Pips[i].color = i < level ? tint : HalleyTheme.SurfaceStrong;

        if (maxed)
        {
            ActionLabel.text = "Maxed";
            ActionBackground.color = HalleyTheme.Surface;
            ActionLabel.color = HalleyTheme.TextSecondary;
        }
        else
        {
            int cost = PowerUps.UpgradeCost(level);
            ActionLabel.text = HalleyTheme.Number(cost);
            bool afford = HalleyStore.Coins >= cost;
            ActionBackground.color = afford ? HalleyTheme.Coin : HalleyTheme.WithAlpha(HalleyTheme.Coin, 0.35f);
            ActionLabel.color = HalleyTheme.OnCoin;
        }
    }
}
