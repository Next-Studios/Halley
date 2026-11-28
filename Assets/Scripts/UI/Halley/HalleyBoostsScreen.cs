using UnityEngine;

/// <summary>Store tab where coins make power-ups last longer.</summary>
public class HalleyBoostsScreen : HalleyScreen
{
    public HalleyUpgradeRow[] Rows;

    private void Awake()
    {
        foreach (HalleyUpgradeRow row in Rows)
        {
            HalleyUpgradeRow r = row;
            r.ActionButton.onClick.AddListener(() => OnUpgrade(r.Kind));
        }
    }

    protected override void OnShow()
    {
        foreach (HalleyUpgradeRow row in Rows) row.Refresh();
    }

    private void OnUpgrade(PickupKind kind)
    {
        int level = PowerUps.Level(kind);
        string name = PowerUps.Name(kind);
        if (level >= PowerUps.MaxLevel)
        {
            Router.Toast(name + " is fully upgraded");
            return;
        }

        int cost = PowerUps.UpgradeCost(level);
        if (HalleyStore.Coins < cost)
        {
            Router.Dialog.Show("Not enough coins",
                "You need " + HalleyTheme.Number(cost - HalleyStore.Coins) + " more coins to upgrade " + name + ".",
                "Get coins", HalleyDialog.Style.Accent, () => Router.Open(Router.Rewards));
            return;
        }

        Router.Dialog.Show("Upgrade " + name + "?",
            PowerUps.Duration(kind, level) + "  >  " + PowerUps.Duration(kind, level + 1) + " for " + HalleyTheme.Number(cost) + " coins.",
            "Upgrade", HalleyDialog.Style.Coin, () =>
            {
                if (HalleyStore.TryUpgrade(kind))
                {
                    Router.Toast(name + " now lasts " + PowerUps.Duration(kind, level + 1), true);
                    OnShow();
                }
            });
    }
}
