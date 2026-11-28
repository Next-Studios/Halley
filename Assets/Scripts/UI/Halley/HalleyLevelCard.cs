using UnityEngine;

/// <summary>One level row in the Levels screen.</summary>
public class HalleyLevelCard : MonoBehaviour
{
    public int Index;
    public UnityEngine.UI.Button Button;
    public UnityEngine.UI.Image Outline;
    public TMPro.TextMeshProUGUI NameLabel;
    public TMPro.TextMeshProUGUI StatusLabel;
    public TMPro.TextMeshProUGUI DetailLabel;
    public GameObject PriceChip;
    public TMPro.TextMeshProUGUI PriceLabel;
    public GameObject LockShade;
    public GameObject CurrentBadge;

    public void Refresh()
    {
        bool owned = HalleyStore.IsLevelOwned(Index);
        bool current = HalleyStore.CurrentLevel == Index;
        int price = HalleyStore.Levels[Index].Price;

        HalleyStore.Item item = HalleyStore.Levels[Index];
        NameLabel.text = item.Name;
        if (DetailLabel != null)
        {
            string detail = item.Difficulty ?? "";
            if (item.CoinMultiplier > 1.01f)
                detail += (detail.Length > 0 ? "  ·  " : "") + "x" + item.CoinMultiplier.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " coins";
            DetailLabel.text = detail;
        }
        Outline.color = current ? HalleyTheme.WithAlpha(HalleyTheme.Accent, 0.9f) : Color.clear;
        if (CurrentBadge != null) CurrentBadge.SetActive(current);
        if (LockShade != null) LockShade.SetActive(!owned);
        if (PriceChip != null) PriceChip.SetActive(!owned);
        if (PriceLabel != null) PriceLabel.text = HalleyTheme.Number(price);

        if (current) { StatusLabel.text = "Playing now"; StatusLabel.color = HalleyTheme.Accent; }
        else if (owned) { StatusLabel.text = "Tap to switch"; StatusLabel.color = HalleyTheme.TextSecondary; }
        else
        {
            bool canAfford = HalleyStore.Coins >= price;
            StatusLabel.text = canAfford ? "Tap to unlock" : "Locked";
            StatusLabel.color = HalleyTheme.TextSecondary;
        }
    }
}
