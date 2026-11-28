/// <summary>Pick or unlock a level. Choosing one reloads the scene with that level.</summary>
public class HalleyLevelsScreen : HalleyScreen
{
    public HalleyLevelCard[] Cards;

    private void Awake()
    {
        foreach (HalleyLevelCard card in Cards)
        {
            HalleyLevelCard c = card;
            c.Button.onClick.AddListener(() => OnCardTapped(c.Index));
        }
    }

    protected override void OnShow()
    {
        foreach (HalleyLevelCard card in Cards) card.Refresh();
    }

    private void OnCardTapped(int index)
    {
        HalleyStore.Item level = HalleyStore.Levels[index];

        if (HalleyStore.CurrentLevel == index)
        {
            Router.Toast("You're already playing " + level.Name);
            return;
        }

        if (HalleyStore.IsLevelOwned(index))
        {
            Bridge.PlayLevel(index);
            return;
        }

        if (HalleyStore.Coins < level.Price)
        {
            int missing = level.Price - HalleyStore.Coins;
            Router.Dialog.Show("Not enough coins",
                "You need " + HalleyTheme.Number(missing) + " more coins to unlock " + level.Name + ".",
                "Get coins", HalleyDialog.Style.Accent, () => Router.Open(Router.Rewards));
            return;
        }

        Router.Dialog.Show("Unlock " + level.Name + "?",
            "This costs " + HalleyTheme.Number(level.Price) + " coins.",
            "Unlock", HalleyDialog.Style.Coin, () =>
            {
                if (HalleyStore.TryBuyLevel(index))
                {
                    Router.Toast(level.Name + " unlocked", true);
                    OnShow();
                }
            });
    }
}
