using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the menu (HalleyUI) and the in-run HUD (HalleyHUD) in code.
/// Halley > Build New UI calls this in the Editor, so the result is a normal
/// scene hierarchy you can inspect. Re-running the builder replaces both
/// (changes made by hand are lost; tune HalleyTheme or this file instead).
///
/// Style: flat, minimal. One accent color, no outlines, line icons, lots of air.
/// </summary>
public static class HalleyUIFactory
{
    public const string RootName = "HalleyUI";
    public const string HudName = "HalleyHUD";
    private const int UILayer = 5;

    private static HalleyUIKit K;

    // =====================================================================
    // Menu root
    // =====================================================================

    public static HalleyUIRouter Build(HalleyUIKit kit)
    {
        K = kit;

        GameObject root = NewCanvas(RootName, 10);
        var rootGroup = root.AddComponent<CanvasGroup>();
        var router = root.AddComponent<HalleyUIRouter>();
        router.Kit = kit;
        router.Canvas = root.GetComponent<Canvas>();
        router.RootGroup = rootGroup;

        // Dims the scene behind sub-screens. Home sets it to 0 so the comet shows.
        router.Scrim = Img(root.transform, "Scrim", null, HalleyTheme.WithAlpha(HalleyTheme.Scrim, 0f));
        Fill(router.Scrim.rectTransform);

        // Home lives on a full-screen layer (not inside the safe area or between
        // the bars) so the Play triangle sits at the exact screen center, where
        // the idle comet animation traces it.
        RectTransform homeLayer = Rect("HomeLayer", root.transform);
        Fill(homeLayer);
        router.Home = BuildHome(homeLayer);

        RectTransform safe = Rect("SafeArea", root.transform);
        Fill(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        RectTransform screens = Rect("Screens", safe);
        Fill(screens, 0, HalleyTheme.TabBarHeight, 0, HalleyTheme.TopBarHeight);
        router.Levels = BuildLevels(screens);
        router.Shop = BuildShop(screens);
        router.Boosts = BuildBoosts(screens);
        router.Settings = BuildSettings(screens);
        router.Rewards = BuildRewards(screens);
        router.Account = BuildAccount(screens);
        router.Leaderboard = BuildLeaderboard(screens);

        BuildTopBar(safe, router);
        BuildTabBar(safe, router);
        router.ToastView = BuildToast(safe);
        router.Dialog = BuildDialog(root.transform);
        return router;
    }

    private static GameObject NewCanvas(string name, int order)
    {
        var root = new GameObject(name, typeof(RectTransform));
        root.layer = UILayer;
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(HalleyTheme.ReferenceWidth, HalleyTheme.ReferenceHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = HalleyTheme.MatchWidthOrHeight;
        root.AddComponent<GraphicRaycaster>();
        return root;
    }

    // =====================================================================
    // Chrome
    // =====================================================================

    private static void BuildTopBar(RectTransform parent, HalleyUIRouter router)
    {
        RectTransform bar = Rect("TopBar", parent);
        Place(bar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, HalleyTheme.TopBarHeight));

        router.TitleLabel = Label(bar, "Title", "", HalleyTheme.Heading, HalleyTheme.Text, TextAlignmentOptions.Center);
        router.TitleLabel.characterSpacing = 2;
        Place(router.TitleLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 100));

        float left = HalleyTheme.Gutter - 24f;
        router.BackButton = IconButton(bar, "BackButton", K.Chevron, 60f);
        router.BackButton.transform.GetChild(1).localScale = new Vector3(-1, 1, 1);
        Place((RectTransform)router.BackButton.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(left, 0), Vector2.one * HalleyTheme.IconButton);

        router.ProfileButton = IconButton(bar, "ProfileButton", K.Profile, 64f);
        Place((RectTransform)router.ProfileButton.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(left, 0), Vector2.one * HalleyTheme.IconButton);
        router.LeaderboardButton = IconButton(bar, "LeaderboardButton", K.Leaderboard, 64f);
        Place((RectTransform)router.LeaderboardButton.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(left + HalleyTheme.IconButton, 0), Vector2.one * HalleyTheme.IconButton);

        router.GiftButton = IconButton(bar, "GiftButton", K.Gift, 64f);
        Place((RectTransform)router.GiftButton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-left, 0), Vector2.one * HalleyTheme.IconButton);
        Image badge = Img(router.GiftButton.transform, "Badge", K.Circle, HalleyTheme.Accent);
        Place(badge.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30, 30), new Vector2(18, 18));
        router.GiftBadge = badge.gameObject;

        // Coins: icon + number, no container
        RectTransform pill = Rect("Coins", bar);
        Place(pill, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-(left + HalleyTheme.IconButton), 0), new Vector2(0, HalleyTheme.IconButton));
        Image hit = Img(pill, "Hit", null, new Color(0, 0, 0, 0), -1f, true);
        Fill(hit.rectTransform); IgnoreLayout(hit);
        var hlg = Row(pill, 14, TextAnchor.MiddleRight, new RectOffset(20, 16, 0, 0));
        hlg.childControlHeight = false;
        pill.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        Image coin = Img(pill, "Icon", K.Coin, HalleyTheme.Coin);
        coin.preserveAspect = true;
        Sized(coin.gameObject, 48, 48);
        coin.rectTransform.sizeDelta = new Vector2(48, 48);
        router.CoinLabel = Label(pill, "Amount", "0", HalleyTheme.Body, HalleyTheme.Text, TextAlignmentOptions.MidlineRight);
        router.CoinLabel.rectTransform.sizeDelta = new Vector2(0, 60);
        router.CoinPill = MakeButton(pill.gameObject, hit);
    }

    private static void BuildTabBar(RectTransform parent, HalleyUIRouter router)
    {
        RectTransform bar = Rect("TabBar", parent);
        Place(bar, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, HalleyTheme.TabBarHeight));
        RectTransform row = Rect("Tabs", bar);
        Fill(row, 96, 0, 96, 0);
        var hlg = Row(row, 0, TextAnchor.MiddleCenter, new RectOffset(0, 0, 0, 0));
        hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

        router.Tabs = new[]
        {
            Tab(row, "Levels", K.Levels, router.Levels),
            Tab(row, "Shop", K.Shop, router.Shop),
            Tab(row, "Home", K.Home, router.Home),      // centre of five
            Tab(row, "Boosts", K.Bolt, router.Boosts),
            Tab(row, "Settings", K.Settings, router.Settings),
        };
        router.TabBar = bar.gameObject;
    }

    private static HalleyTab Tab(RectTransform row, string name, Sprite icon, HalleyScreen target)
    {
        RectTransform t = Rect(name + "Tab", row);
        Image hit = Img(t, "Hit", null, new Color(0, 0, 0, 0), -1f, true);
        Fill(hit.rectTransform);
        var tab = t.gameObject.AddComponent<HalleyTab>();
        tab.Target = target;

        tab.Icon = Img(t, "Icon", icon, HalleyTheme.TextSecondary);
        tab.Icon.preserveAspect = true;
        Place(tab.Icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(68, 68));

        tab.Indicator = Img(t, "Dot", K.Circle, HalleyTheme.Accent);
        Place(tab.Indicator.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(12, 12));

        tab.Button = MakeButton(t.gameObject, hit, false);
        tab.Button.targetGraphic = tab.Icon;
        return tab;
    }

    private static HalleyToast BuildToast(RectTransform parent)
    {
        RectTransform t = Rect("Toast", parent);
        Place(t, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, HalleyTheme.TabBarHeight + 32), new Vector2(0, 104));
        var group = t.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
        var toast = t.gameObject.AddComponent<HalleyToast>();
        toast.Background = Img(t, "Background", K.Rounded, HalleyTheme.DialogSurface, 52f);
        Fill(toast.Background.rectTransform);
        IgnoreLayout(toast.Background);
        var hlg = Row(t, 0, TextAnchor.MiddleCenter, new RectOffset(48, 48, 0, 0));
        hlg.childControlHeight = true; hlg.childForceExpandHeight = true;
        t.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        toast.Label = Label(t, "Message", "", HalleyTheme.Caption, HalleyTheme.Text, TextAlignmentOptions.Center);
        t.gameObject.SetActive(false);
        return toast;
    }

    private static HalleyDialog BuildDialog(Transform parent)
    {
        RectTransform d = Rect("Dialog", parent);
        Fill(d);
        var group = d.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        var dialog = d.gameObject.AddComponent<HalleyDialog>();

        Image scrim = Img(d, "Scrim", null, HalleyTheme.WithAlpha(HalleyTheme.Scrim, 0.75f), -1f, true);
        Fill(scrim.rectTransform);
        dialog.ScrimButton = scrim.gameObject.AddComponent<Button>();
        dialog.ScrimButton.transition = Selectable.Transition.None;

        RectTransform card = Rect("Card", d);
        Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 0));
        Image cardBg = Img(card, "Background", K.Rounded, HalleyTheme.DialogSurface, 48f, true);
        Fill(cardBg.rectTransform); IgnoreLayout(cardBg);
        var vlg = Column(card, 20, new RectOffset(64, 64, 72, 56));
        vlg.childAlignment = TextAnchor.UpperCenter;
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        dialog.Card = card;

        dialog.TitleLabel = Label(card, "Title", "Title", HalleyTheme.Heading, HalleyTheme.Text, TextAlignmentOptions.Center);
        dialog.BodyLabel = Label(card, "Body", "Body", HalleyTheme.Body, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        dialog.BodyLabel.textWrappingMode = TextWrappingModes.Normal;
        Spacer(card, 24);

        RectTransform buttons = Rect("Buttons", card);
        Sized(buttons.gameObject, -1, HalleyTheme.ButtonHeight);
        var hlg = Row(buttons, 20, TextAnchor.MiddleCenter, new RectOffset(0, 0, 0, 0));
        hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

        TextMeshProUGUI cancelLabel, confirmLabel;
        dialog.CancelButton = PillButton(buttons, "Cancel", "Cancel", HalleyTheme.Surface, HalleyTheme.Text, out cancelLabel);
        dialog.CancelLabel = cancelLabel;
        dialog.ConfirmButton = PillButton(buttons, "Confirm", "OK", HalleyTheme.Accent, HalleyTheme.OnAccent, out confirmLabel);
        dialog.ConfirmLabel = confirmLabel;
        dialog.ConfirmBackground = (Image)dialog.ConfirmButton.targetGraphic;

        d.gameObject.SetActive(false);
        return dialog;
    }

    // =====================================================================
    // Screens
    // =====================================================================

    private static T NewScreen<T>(RectTransform parent, string name, string title, bool active) where T : HalleyScreen
    {
        RectTransform rt = Rect(name, parent);
        Fill(rt);
        var group = rt.gameObject.AddComponent<CanvasGroup>();
        group.alpha = active ? 1f : 0f;
        T screen = rt.gameObject.AddComponent<T>();
        screen.Title = title;
        rt.gameObject.SetActive(active);
        return screen;
    }

    private static HalleyHomeScreen BuildHome(RectTransform parent)
    {
        var s = NewScreen<HalleyHomeScreen>(parent, "Home", "", true);
        s.ShowGiftButton = true;
        s.ShowProfileButton = true;
        s.ShowPlayer = true;      // the idle comet traces the Play triangle
        s.CameraBlur = true;      // as before
        s.ScrimAlpha = 0f;        // nothing between the comet and the player's eye
        Transform t = s.transform;
        Vector2 center = new Vector2(0.5f, 0.5f);

        // Best score, above the triangle
        s.BestCaption = Label(t, "BestCaption", "Best score", HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        s.BestCaption.characterSpacing = 4;
        Place(s.BestCaption.rectTransform, center, center, new Vector2(0.5f, 0), new Vector2(0, 540), new Vector2(700, 56));
        s.BestLabel = Label(t, "Best", "0", 150f, HalleyTheme.Text, TextAlignmentOptions.Center);
        Place(s.BestLabel.rectTransform, center, center, new Vector2(0.5f, 1), new Vector2(0, 540), new Vector2(900, 180));

        // Play: the original triangle, at the original size and the exact
        // screen center. No fill, ring or glow on top of it.
        RectTransform play = Rect("Play", t);
        Place(play, center, center, center, Vector2.zero, Vector2.one * (HalleyTheme.PlayTriangleSize + 80f));
        Image hit = Img(play, "Hit", K.Circle, new Color(0, 0, 0, 0), -1f, true);
        Fill(hit.rectTransform);
        Image triangle = Img(play, "Triangle", K.PlayTriangle != null ? K.PlayTriangle : K.Play, Color.white);
        Place(triangle.rectTransform, center, center, center, Vector2.zero, Vector2.one * HalleyTheme.PlayTriangleSize);
        s.PlayButton = MakeButton(play.gameObject, triangle, false); // no squish: it would drift off the comet path

        s.HintLabel = Label(t, "Hint", "Tap to play", HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        s.HintLabel.characterSpacing = 2;
        Place(s.HintLabel.rectTransform, center, center, new Vector2(0.5f, 1), new Vector2(0, -270), new Vector2(700, 56));

        // Last run summary
        RectTransform last = Rect("LastRun", t);
        Place(last, center, center, new Vector2(0.5f, 1), new Vector2(0, -360), new Vector2(900, 64));
        Row(last, 28, TextAnchor.MiddleCenter, new RectOffset(0, 0, 0, 0));
        s.LastLabel = Label(last, "LastRunLabel", "Last run  0", HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        Sized(s.LastLabel.gameObject, -1, 56);
        RectTransform coins = Rect("Coins", last);
        Row(coins, 10, TextAnchor.MiddleCenter, new RectOffset(0, 0, 0, 0));
        Image ci = Img(coins, "Icon", K.Coin, HalleyTheme.Coin);
        ci.preserveAspect = true;
        Sized(ci.gameObject, 40, 40);
        s.RunCoinsLabel = Label(coins, "Amount", "+0", HalleyTheme.Caption, HalleyTheme.Coin, TextAlignmentOptions.MidlineLeft);
        Sized(s.RunCoinsLabel.gameObject, -1, 56);
        s.RunCoinsGroup = coins.gameObject;
        return s;
    }

    private static HalleyLevelsScreen BuildLevels(RectTransform parent)
    {
        var s = NewScreen<HalleyLevelsScreen>(parent, "Levels", "Levels", false);
        RectTransform list = List(s.transform, 28, 24);
        var cards = new HalleyLevelCard[HalleyStore.Levels.Length];
        for (int i = 0; i < cards.Length; i++) cards[i] = LevelCard(list, i);
        s.Cards = cards;
        return s;
    }

    private static HalleyLevelCard LevelCard(RectTransform parent, int index)
    {
        RectTransform rt = Rect("Level" + index, parent);
        Sized(rt.gameObject, -1, 280);
        var card = rt.gameObject.AddComponent<HalleyLevelCard>();
        card.Index = index;

        Image bg = Img(rt, "Background", K.Rounded, HalleyTheme.Surface, HalleyTheme.CardRadius, true);
        Fill(bg.rectTransform);
        card.Outline = Img(rt, "Selected", K.Rounded, Color.clear, 5f);
        Place(card.Outline.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(10, 120));
        card.Button = MakeButton(rt.gameObject, bg);

        Image mask = Img(rt, "Poster", K.Rounded, Color.white, 28f);
        Place(mask.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(224, 224));
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Sprite poster = Pick(K.LevelPosters, index), title = Pick(K.LevelTitles, index);
        Image art = Img(mask.transform, "Art", poster, poster != null ? Color.white : HalleyTheme.SurfaceStrong);
        Fill(art.rectTransform, -40, -40, -40, -40);
        if (title != null)
        {
            Image overlay = Img(mask.transform, "Title", title, Color.white);
            overlay.preserveAspect = true;
            Fill(overlay.rectTransform, 12, 12, 12, 12);
        }
        Image shade = Img(mask.transform, "LockShade", null, new Color(0.02f, 0.03f, 0.08f, 0.62f));
        Fill(shade.rectTransform);
        Image lockIcon = Img(shade.transform, "Lock", K.Lock, HalleyTheme.Text);
        lockIcon.preserveAspect = true;
        Place(lockIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72, 72));
        card.LockShade = shade.gameObject;

        card.NameLabel = Label(rt, "Name", HalleyStore.Levels[index].Name, HalleyTheme.Heading, HalleyTheme.Text, TextAlignmentOptions.BottomLeft);
        Place(card.NameLabel.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(296, 6), new Vector2(-296 - 220, 64));
        card.StatusLabel = Label(rt, "Status", "", HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.TopLeft);
        Place(card.StatusLabel.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 1), new Vector2(296, -8), new Vector2(-296 - 220, 56));
        card.DetailLabel = Label(rt, "Detail", "", HalleyTheme.Small, HalleyTheme.TextMuted, TextAlignmentOptions.TopLeft);
        Place(card.DetailLabel.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 1), new Vector2(296, -62), new Vector2(-296 - 220, 48));

        RectTransform price = Rect("Price", rt);
        Place(price, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(220, 64));
        Row(price, 10, TextAnchor.MiddleRight, new RectOffset(0, 0, 0, 0));
        Image pc = Img(price, "Icon", K.Coin, HalleyTheme.Coin);
        pc.preserveAspect = true;
        Sized(pc.gameObject, 40, 40);
        card.PriceLabel = Label(price, "Amount", "0", HalleyTheme.Body, HalleyTheme.Coin, TextAlignmentOptions.MidlineRight);
        Sized(card.PriceLabel.gameObject, -1, 56);
        card.PriceChip = price.gameObject;

        Image check = Img(rt, "Current", K.Check, HalleyTheme.Accent);
        check.preserveAspect = true;
        Place(check.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-44, 0), new Vector2(60, 60));
        card.CurrentBadge = check.gameObject;
        return card;
    }

    private static HalleyShopScreen BuildShop(RectTransform parent)
    {
        var s = NewScreen<HalleyShopScreen>(parent, "Shop", "Trails", false);
        s.ScrimAlpha = 0f;      // the trail previews render behind the menu
        s.CameraBlur = false;
        Transform t = s.transform;

        s.PreviousButton = IconButton(t, "Previous", K.Chevron, 72f);
        s.PreviousButton.transform.GetChild(1).localScale = new Vector3(-1, 1, 1);
        Place((RectTransform)s.PreviousButton.transform, new Vector2(0, 0.58f), new Vector2(0, 0.58f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(160, 200));
        s.NextButton = IconButton(t, "Next", K.Chevron, 72f);
        Place((RectTransform)s.NextButton.transform, new Vector2(1, 0.58f), new Vector2(1, 0.58f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(160, 200));

        s.AbilityLabel = Label(t, "Ability", "", HalleyTheme.Caption, HalleyTheme.Text, TextAlignmentOptions.Center);
        s.AbilityLabel.textWrappingMode = TextWrappingModes.Normal;
        s.AbilityLabel.richText = true;
        Place(s.AbilityLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 486), new Vector2(900, 110));
        s.NameLabel = Label(t, "Name", "Simple", HalleyTheme.Title, HalleyTheme.Text, TextAlignmentOptions.Center);
        Place(s.NameLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 400), new Vector2(900, 76));
        s.StatusLabel = Label(t, "Status", "", HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        Place(s.StatusLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 344), new Vector2(900, 52));

        RectTransform dots = Rect("Dots", t);
        Place(dots, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 288), new Vector2(400, 20));
        var hlg = Row(dots, 20, TextAnchor.MiddleCenter, new RectOffset(0, 0, 0, 0));
        hlg.childControlWidth = false; hlg.childControlHeight = false;
        s.Dots = new Image[HalleyStore.Trails.Length];
        for (int i = 0; i < s.Dots.Length; i++)
        {
            s.Dots[i] = Img(dots, "Dot" + i, K.Circle, HalleyTheme.TextSecondary);
            s.Dots[i].rectTransform.sizeDelta = new Vector2(12, 12);
        }

        TextMeshProUGUI actionLabel;
        s.ActionButton = PillButton(t, "Action", "Equip", HalleyTheme.Accent, HalleyTheme.OnAccent, out actionLabel);
        Place((RectTransform)s.ActionButton.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 88), new Vector2(640, HalleyTheme.ButtonHeight));
        s.ActionLabel = actionLabel;
        s.ActionBackground = (Image)s.ActionButton.targetGraphic;
        return s;
    }

    private static HalleyBoostsScreen BuildBoosts(RectTransform parent)
    {
        var s = NewScreen<HalleyBoostsScreen>(parent, "Boosts", "Power-ups", false);
        RectTransform list = List(s.transform, 24, 24);
        var intro = Label(list, "Intro", "Power-ups appear in gaps after 10 points. Make them last longer.", HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.Left);
        intro.textWrappingMode = TextWrappingModes.Normal;
        Sized(intro.gameObject, -1, 100);
        s.Rows = new[]
        {
            UpgradeRow(list, PickupKind.Shield, K.Shield, HalleyTheme.Accent),
            UpgradeRow(list, PickupKind.DoubleCoins, K.Coin, HalleyTheme.Coin),
        };
        return s;
    }

    private static HalleyUpgradeRow UpgradeRow(RectTransform parent, PickupKind kind, Sprite icon, Color tint)
    {
        RectTransform row = Rect(kind + "Row", parent);
        Sized(row.gameObject, -1, 300);
        var r = row.gameObject.AddComponent<HalleyUpgradeRow>();
        r.Kind = kind;
        Image bg = Img(row, "Background", K.Rounded, HalleyTheme.Surface, HalleyTheme.CardRadius);
        Fill(bg.rectTransform);

        // Icon on a tinted disc
        Image disc = Img(row, "IconDisc", K.Circle, HalleyTheme.WithAlpha(tint, 0.16f));
        Place(disc.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -40), new Vector2(128, 128));
        Image i = Img(disc.transform, "Icon", icon, tint);
        i.preserveAspect = true;
        Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76, 76));

        r.NameLabel = Label(row, "Name", "", HalleyTheme.Heading, HalleyTheme.Text, TextAlignmentOptions.TopLeft);
        Place(r.NameLabel.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(196, -44), new Vector2(-196 - 40, 64));
        r.DetailLabel = Label(row, "Detail", "", HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.TopLeft);
        Place(r.DetailLabel.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(196, -112), new Vector2(-196 - 40, 52));

        // Level pips
        RectTransform pips = Rect("Pips", row);
        Place(pips, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 48), new Vector2(330, 22));
        var hlg = Row(pips, 14, TextAnchor.MiddleLeft, new RectOffset(0, 0, 0, 0));
        hlg.childControlWidth = false; hlg.childControlHeight = false;
        r.Pips = new Image[PowerUps.MaxLevel];
        for (int p = 0; p < r.Pips.Length; p++)
        {
            r.Pips[p] = Img(pips, "Pip" + p, K.Rounded, HalleyTheme.SurfaceStrong, 11f);
            r.Pips[p].rectTransform.sizeDelta = new Vector2(52, 18);
        }
        r.DurationLabel = Label(row, "Duration", "", HalleyTheme.Body, tint, TextAlignmentOptions.BottomLeft);
        Place(r.DurationLabel.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(40, 84), new Vector2(-40 - 300, 60));

        TextMeshProUGUI label;
        r.ActionButton = PillButton(row, "Upgrade", "Upgrade", HalleyTheme.Coin, HalleyTheme.OnCoin, out label, K.Coin);
        Place((RectTransform)r.ActionButton.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-32, 36), new Vector2(260, 108));
        r.ActionLabel = label;
        r.ActionBackground = (Image)r.ActionButton.targetGraphic;
        return r;
    }

    private static HalleySettingsScreen BuildSettings(RectTransform parent)
    {
        var s = NewScreen<HalleySettingsScreen>(parent, "Settings", "Settings", false);
        RectTransform list = List(s.transform, 16, 24);

        SectionLabel(list, "Sound");
        s.MusicToggle = ToggleRow(list, "Music", K.Music);
        s.EffectsToggle = ToggleRow(list, "Sound effects", K.Speaker);
        s.VibrationToggle = ToggleRow(list, "Vibration", K.Touch);

        // Only shown in the Editor and Development builds (see DevMode).
        RectTransform dev = Rect("Developer", list);
        Column(dev, 16, new RectOffset(0, 0, 24, 0));
        dev.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        SectionLabel(dev, "Developer");
        s.InfiniteCoinsToggle = ToggleRow(dev, "Infinite coins", K.Coin);
        TextMeshProUGUI devLabel;
        s.UnlockAllButton = PillButton(dev, "UnlockAll", "Unlock all levels and trails", HalleyTheme.Surface, HalleyTheme.Text, out devLabel);
        Sized(s.UnlockAllButton.gameObject, -1, HalleyTheme.ButtonHeight);
        s.DeveloperGroup = dev.gameObject;

        Spacer(list, 40);
        SectionLabel(list, "NEXT Studios");
        RectTransform socials = Rect("Socials", list);
        Sized(socials.gameObject, -1, 160);
        var hlg = Row(socials, 20, TextAnchor.MiddleCenter, new RectOffset(0, 0, 0, 0));
        hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;
        s.TelegramButton = SocialTile(socials, "Telegram", K.Telegram);
        s.InstagramButton = SocialTile(socials, "Instagram", K.Instagram);
        s.WebsiteButton = SocialTile(socials, "Website", K.Website);

        s.VersionLabel = Label(s.transform, "Version", "Halley", HalleyTheme.Small, HalleyTheme.TextMuted, TextAlignmentOptions.Center);
        Place(s.VersionLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(900, 44));
        return s;
    }

    private static HalleyRewardsScreen BuildRewards(RectTransform parent)
    {
        var s = NewScreen<HalleyRewardsScreen>(parent, "Rewards", "Free coins", false);
        s.ShowTabBar = false;
        s.ShowBackButton = true;
        s.ScrimAlpha = 0.6f;
        RectTransform list = List(s.transform, 16, 24);
        var intro = Label(list, "Intro", "Earn coins for levels and trails.", HalleyTheme.Body, HalleyTheme.TextSecondary, TextAlignmentOptions.Left);
        Sized(intro.gameObject, -1, 80);
        s.VideoRow = RewardRow(list, "Video", K.Video, "Watch a short video");
        s.TelegramRow = RewardRow(list, "Telegram", K.Telegram, "Join our Telegram");
        s.InstagramRow = RewardRow(list, "Instagram", K.Instagram, "Follow on Instagram");
        return s;
    }

    private static HalleyAccountScreen BuildAccount(RectTransform parent)
    {
        var s = NewScreen<HalleyAccountScreen>(parent, "Account", "Account", false);
        s.ShowTabBar = false;
        s.ShowBackButton = true;
        s.ScrimAlpha = 0.7f;
        RectTransform list = List(s.transform, 20, 24);

        RectTransform notice = Rect("OfflineNotice", list);
        Image nbg = Img(notice, "Background", K.Rounded, HalleyTheme.WithAlpha(HalleyTheme.Accent, 0.10f), HalleyTheme.CardRadius);
        Fill(nbg.rectTransform); IgnoreLayout(nbg);
        Column(notice, 10, new RectOffset(48, 48, 40, 40));
        Label(notice, "Title", "Online features are coming soon", HalleyTheme.Body, HalleyTheme.Accent, TextAlignmentOptions.Left);
        var nb = Label(notice, "Body", "Sign-in and global leaderboards return with our new servers. Your coins, trails and best score stay on this device.", HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.Left);
        nb.textWrappingMode = TextWrappingModes.Normal;
        s.OfflineNotice = notice.gameObject;

        RectTransform signedOut = Rect("SignedOut", list);
        Column(signedOut, 18, new RectOffset(0, 0, 24, 0));
        FieldLabel(signedOut, "Username");
        s.UsernameField = InputField(signedOut, "UsernameField", "comet_rider", false);
        FieldLabel(signedOut, "Password");
        s.PasswordField = InputField(signedOut, "PasswordField", "At least 6 characters", true);
        s.ErrorLabel = Label(signedOut, "Error", "", HalleyTheme.Caption, HalleyTheme.Danger, TextAlignmentOptions.Left);
        s.ErrorLabel.textWrappingMode = TextWrappingModes.Normal;
        s.ErrorLabel.gameObject.SetActive(false);
        Spacer(signedOut, 12);
        TextMeshProUGUI l;
        s.SignInButton = PillButton(signedOut, "SignIn", "Sign in", HalleyTheme.Accent, HalleyTheme.OnAccent, out l);
        Sized(s.SignInButton.gameObject, -1, HalleyTheme.ButtonHeight);
        s.SignUpButton = PillButton(signedOut, "SignUp", "Create account", HalleyTheme.Surface, HalleyTheme.Text, out l);
        Sized(s.SignUpButton.gameObject, -1, HalleyTheme.ButtonHeight);
        s.GuestButton = TextButton(signedOut, "Guest", "Continue as guest");
        s.SignedOutGroup = signedOut.gameObject;

        RectTransform signedIn = Rect("SignedIn", list);
        var iv = Column(signedIn, 24, new RectOffset(0, 0, 24, 0));
        iv.childAlignment = TextAnchor.UpperCenter;
        RectTransform avatarRow = Rect("AvatarRow", signedIn);
        Sized(avatarRow.gameObject, -1, 200);
        Image avatar = Img(avatarRow, "Avatar", K.Circle, HalleyTheme.WithAlpha(HalleyTheme.Accent, 0.16f));
        Place(avatar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(184, 184));
        s.AvatarInitial = Label(avatar.transform, "Initial", "P", HalleyTheme.Display, HalleyTheme.Accent, TextAlignmentOptions.Center);
        Fill(s.AvatarInitial.rectTransform);
        s.ProfileName = Label(signedIn, "Name", "Player", HalleyTheme.Title, HalleyTheme.Text, TextAlignmentOptions.Center);
        RectTransform stats = Rect("Stats", signedIn);
        Sized(stats.gameObject, -1, 190);
        var sh = Row(stats, 20, TextAnchor.MiddleCenter, new RectOffset(0, 0, 0, 0));
        sh.childForceExpandWidth = true; sh.childForceExpandHeight = true;
        s.ProfileRank = StatTile(stats, "Rank");
        s.ProfileBest = StatTile(stats, "Best score");
        s.SignOutButton = TextButton(signedIn, "SignOut", "Sign out");
        s.SignedInGroup = signedIn.gameObject;
        signedIn.gameObject.SetActive(false);
        return s;
    }

    private static HalleyLeaderboardScreen BuildLeaderboard(RectTransform parent)
    {
        var s = NewScreen<HalleyLeaderboardScreen>(parent, "Leaderboard", "Leaderboard", false);
        s.ShowTabBar = false;
        s.ShowBackButton = true;
        s.ScrimAlpha = 0.7f;
        Transform t = s.transform;

        s.LocalBestLabel = Label(t, "LocalBest", "Your best  0", HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        Place(s.LocalBestLabel.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(700, 56));

        RectTransform area = Rect("Scroll", t);
        Fill(area, HalleyTheme.Gutter, 24, HalleyTheme.Gutter, 104);
        Image areaHit = Img(area, "Hit", null, new Color(0, 0, 0, 0), -1f, true);
        Fill(areaHit.rectTransform);
        var scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 40f;
        RectTransform viewport = Rect("Viewport", area);
        Fill(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = Rect("Content", viewport);
        Place(content, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
        var vlg = Column(content, 10, new RectOffset(0, 0, 0, 0));
        vlg.childForceExpandWidth = true;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = content;
        s.Scroll = scroll;
        s.Content = content;

        var loading = Label(t, "Loading", "Loading…", HalleyTheme.Body, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        Place(loading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 80));
        s.LoadingState = loading.gameObject;

        RectTransform empty = Rect("Empty", t);
        Place(empty, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(860, 500));
        Image eIcon = Img(empty, "Icon", K.Leaderboard, HalleyTheme.TextSecondary);
        eIcon.preserveAspect = true;
        Place(eIcon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(120, 120));
        s.EmptyTitle = Label(empty, "Title", "Leaderboards are coming soon", HalleyTheme.Heading, HalleyTheme.Text, TextAlignmentOptions.Center);
        Place(s.EmptyTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(0, 70));
        s.EmptyBody = Label(empty, "Body", "", HalleyTheme.Body, HalleyTheme.TextSecondary, TextAlignmentOptions.Top);
        s.EmptyBody.textWrappingMode = TextWrappingModes.Normal;
        Place(s.EmptyBody.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -256), new Vector2(0, 220));
        s.EmptyState = empty.gameObject;
        empty.gameObject.SetActive(false);
        return s;
    }

    // =====================================================================
    // In-run HUD
    // =====================================================================

    public static HalleyHud BuildHud(HalleyUIKit kit, HalleyUIRouter router)
    {
        K = kit;
        GameObject root = NewCanvas(HudName, 5);
        var hud = root.AddComponent<HalleyHud>();
        hud.Router = router;
        hud.Group = root.AddComponent<CanvasGroup>();
        hud.Group.alpha = 0f;

        RectTransform safe = Rect("SafeArea", root.transform);
        Fill(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();
        Vector2 top = new Vector2(0.5f, 1);

        // Score: big, light, top center
        RectTransform score = Rect("ScoreDisplay", safe);
        Place(score, top, top, new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(700, 200));
        hud.ScoreRoot = score;
        hud.ScoreLabel = Label(score, "Value", "0", 156f, HalleyTheme.Text, TextAlignmentOptions.Center);
        Fill(hud.ScoreLabel.rectTransform);
        Shadowed(hud.ScoreLabel);
        hud.BestLabel = Label(safe, "Best", "", HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        hud.BestLabel.characterSpacing = 3;
        Place(hud.BestLabel.rectTransform, top, top, new Vector2(0.5f, 1), new Vector2(0, -276), new Vector2(700, 52));
        Shadowed(hud.BestLabel);

        // Coins this run: top right
        RectTransform coins = Rect("Coins", safe);
        Place(coins, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-HalleyTheme.Gutter, -84), new Vector2(260, 72));
        hud.CoinsGroup = coins.gameObject.AddComponent<CanvasGroup>();
        Row(coins, 12, TextAnchor.MiddleRight, new RectOffset(0, 0, 0, 0));
        Image ci = Img(coins, "Icon", K.Coin, HalleyTheme.Coin);
        ci.preserveAspect = true;
        Sized(ci.gameObject, 48, 48);
        hud.CoinsLabel = Label(coins, "Amount", "+0", HalleyTheme.Body, HalleyTheme.Coin, TextAlignmentOptions.MidlineRight);
        Sized(hud.CoinsLabel.gameObject, -1, 60);
        Shadowed(hud.CoinsLabel);

        // Hold to start: below the comet
        RectTransform hold = Rect("HoldHint", root.transform);
        Place(hold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -330), new Vector2(700, 300));
        hud.HoldHint = hold.gameObject.AddComponent<CanvasGroup>();
        Image pulse = Img(hold, "Pulse", K.Ring, HalleyTheme.Text);
        Place(pulse.rectTransform, top, top, new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(150, 150));
        hud.HoldPulse = pulse.rectTransform;
        Image dot = Img(hold, "Dot", K.Touch, HalleyTheme.Text);
        Place(dot.rectTransform, top, top, new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(72, 72));
        var holdText = Label(hold, "Label", "Hold and drag to fly", HalleyTheme.Body, HalleyTheme.Text, TextAlignmentOptions.Center);
        Place(holdText.rectTransform, top, top, new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(700, 60));
        Shadowed(holdText);

        // Callouts: near miss, milestones, pickups, "Hold!"
        hud.CalloutLabel = Label(safe, "Callout", "", HalleyTheme.Title, HalleyTheme.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
        Place(hud.CalloutLabel.rectTransform, top, top, new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(900, 110));
        Shadowed(hud.CalloutLabel);

        // Active power-ups: top left
        RectTransform chips = Rect("PowerUps", safe);
        Place(chips, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(HalleyTheme.Gutter - 8, -36), new Vector2(360, 112));
        var chipRow = Row(chips, 18, TextAnchor.MiddleLeft, new RectOffset(0, 0, 0, 0));
        chipRow.childControlWidth = false; chipRow.childControlHeight = false;
        hud.ShieldChip = PowerUpChip(chips, "ShieldChip", K.Shield, HalleyTheme.Accent);
        hud.CoinChip = PowerUpChip(chips, "CoinChip", K.Coin, HalleyTheme.Coin);

        // Milestone flash
        hud.Flash = Img(root.transform, "Flash", null, new Color(1f, 1f, 1f, 0f));
        Fill(hud.Flash.rectTransform);

        BuildContinue(root.transform, hud);
        BuildResults(root.transform, hud);
        return hud;
    }

    /// <summary>Round chip: dark disc, countdown ring, icon, small label under it.</summary>
    private static HalleyPowerUpChip PowerUpChip(Transform parent, string name, Sprite icon, Color tint)
    {
        RectTransform rt = Rect(name, parent);
        rt.sizeDelta = new Vector2(104, 104);
        var chip = rt.gameObject.AddComponent<HalleyPowerUpChip>();
        chip.Group = rt.gameObject.AddComponent<CanvasGroup>();
        chip.Group.alpha = 0f;

        Image glow = Img(rt, "Glow", K.Circle, HalleyTheme.WithAlpha(tint, 0.22f));
        Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(128, 128));
        chip.Glow = glow;
        Image disc = Img(rt, "Disc", K.Circle, new Color(0.03f, 0.05f, 0.12f, 0.72f));
        Fill(disc.rectTransform);
        Image track = Img(rt, "Track", K.RingThick, HalleyTheme.WithAlpha(tint, 0.18f));
        Fill(track.rectTransform);
        chip.Fill = Img(rt, "Fill", K.RingThick, tint);
        Fill(chip.Fill.rectTransform);
        chip.Fill.type = Image.Type.Filled;
        chip.Fill.fillMethod = Image.FillMethod.Radial360;
        chip.Fill.fillOrigin = (int)Image.Origin360.Top;
        chip.Fill.fillClockwise = false;
        Image i = Img(rt, "Icon", icon, tint);
        i.preserveAspect = true;
        Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52));
        chip.Icon = i;
        chip.Label = Label(rt, "Value", "", HalleyTheme.Small, HalleyTheme.Text, TextAlignmentOptions.Center);
        Place(chip.Label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(160, 40));
        Shadowed(chip.Label);
        return chip;
    }

    private static void BuildResults(Transform parent, HalleyHud hud)
    {
        RectTransform r = Rect("Results", parent);
        Fill(r);
        hud.ResultsGroup = r.gameObject.AddComponent<CanvasGroup>();
        hud.ResultsGroup.alpha = 0f;
        hud.ResultsGroup.blocksRaycasts = false;
        hud.ResultsGroup.interactable = false;
        Image scrim = Img(r, "Scrim", null, HalleyTheme.WithAlpha(HalleyTheme.Scrim, 0.82f), -1f, true);
        Fill(scrim.rectTransform);

        RectTransform card = Rect("Card", r);
        Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 0));
        var vlg = Column(card, 12, new RectOffset(56, 56, 24, 24));
        vlg.childAlignment = TextAnchor.UpperCenter;
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        hud.ResultsCard = card;

        hud.ResultsTitle = Label(card, "Title", "Run over", HalleyTheme.Title, HalleyTheme.Text, TextAlignmentOptions.Center);
        Sized(hud.ResultsTitle.gameObject, -1, 80);
        hud.ResultsScore = Label(card, "Score", "0", 200f, HalleyTheme.Text, TextAlignmentOptions.Center);
        Sized(hud.ResultsScore.gameObject, -1, 230);
        Shadowed(hud.ResultsScore);
        hud.ResultsBest = Label(card, "Best", "", HalleyTheme.Body, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        Sized(hud.ResultsBest.gameObject, -1, 60);
        hud.ResultsCoins = Label(card, "Coins", "", HalleyTheme.Body, HalleyTheme.Coin, TextAlignmentOptions.Center);
        Sized(hud.ResultsCoins.gameObject, -1, 60);
        Spacer(card, 40);

        TextMeshProUGUI label;
        hud.RetryButton = PillButton(card, "Retry", "Play again", HalleyTheme.Accent, HalleyTheme.OnAccent, out label, K.Play);
        Sized(hud.RetryButton.gameObject, -1, HalleyTheme.ButtonHeight);
        hud.HomeButton = TextButton(card, "Home", "Menu");
        hud.HomeButton.GetComponentInChildren<TextMeshProUGUI>().color = HalleyTheme.TextSecondary;
    }

    private static void BuildContinue(Transform parent, HalleyHud hud)
    {
        RectTransform c = Rect("Continue", parent);
        Fill(c);
        hud.ContinueGroup = c.gameObject.AddComponent<CanvasGroup>();
        Image scrim = Img(c, "Scrim", null, HalleyTheme.WithAlpha(HalleyTheme.Scrim, 0.78f), -1f, true);
        Fill(scrim.rectTransform);

        RectTransform card = Rect("Card", c);
        Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 0));
        var vlg = Column(card, 16, new RectOffset(56, 56, 24, 24));
        vlg.childAlignment = TextAnchor.UpperCenter;
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        hud.ContinueCard = card;

        var title = Label(card, "Title", "Keep going?", HalleyTheme.Title, HalleyTheme.Text, TextAlignmentOptions.Center);
        Sized(title.gameObject, -1, 80);
        Spacer(card, 16);

        // Countdown ring around the score
        RectTransform ring = Rect("Countdown", card);
        Sized(ring.gameObject, -1, 340);
        Image track = Img(ring, "Track", K.RingThick, HalleyTheme.WithAlpha(HalleyTheme.Text, 0.10f));
        Place(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 320));
        hud.CountdownFill = Img(ring, "Fill", K.RingThick, HalleyTheme.Accent);
        Place(hud.CountdownFill.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 320));
        hud.CountdownFill.type = Image.Type.Filled;
        hud.CountdownFill.fillMethod = Image.FillMethod.Radial360;
        hud.CountdownFill.fillOrigin = (int)Image.Origin360.Top;
        hud.CountdownFill.fillClockwise = false;
        hud.ContinueScore = Label(ring, "ContinueValue", "0", 120f, HalleyTheme.Text, TextAlignmentOptions.Center);
        Place(hud.ContinueScore.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(300, 150));
        Spacer(card, 24);

        TextMeshProUGUI label;
        hud.WatchButton = PillButton(card, "Watch", "Watch a video", HalleyTheme.Accent, HalleyTheme.OnAccent, out label, K.Video);
        Sized(hud.WatchButton.gameObject, -1, HalleyTheme.ButtonHeight);
        hud.DeclineButton = TextButton(card, "Decline", "No thanks");
        hud.DeclineButton.GetComponentInChildren<TextMeshProUGUI>().color = HalleyTheme.TextSecondary;
    }

    // =====================================================================
    // Runtime pieces
    // =====================================================================

    public static void LeaderboardRow(RectTransform parent, HalleyUIKit kit, HalleyLeaderboardEntry entry, bool isMe)
    {
        HalleyUIKit previous = K;
        K = kit;
        RectTransform row = Rect("Row" + entry.Rank, parent);
        Sized(row.gameObject, -1, 116);
        Image bg = Img(row, "Background", K.Rounded, isMe ? HalleyTheme.WithAlpha(HalleyTheme.Accent, 0.14f) : HalleyTheme.Surface, 28f);
        Fill(bg.rectTransform);
        Color rankColor = entry.Rank == 1 ? HalleyTheme.Coin : HalleyTheme.TextSecondary;
        var rank = Label(row, "Rank", entry.Rank.ToString(), HalleyTheme.Body, rankColor, TextAlignmentOptions.MidlineLeft);
        Place(rank.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(120, 0));
        var name = Label(row, "Name", entry.Username, HalleyTheme.Body, isMe ? HalleyTheme.Accent : HalleyTheme.Text, TextAlignmentOptions.MidlineLeft);
        name.overflowMode = TextOverflowModes.Ellipsis;
        Place(name.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(170, 0), new Vector2(-170 - 220, 0));
        var score = Label(row, "Points", HalleyTheme.Number(entry.Score), HalleyTheme.Body, HalleyTheme.Text, TextAlignmentOptions.MidlineRight);
        Place(score.rectTransform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(200, 0));
        K = previous;
    }

    // =====================================================================
    // Composite widgets
    // =====================================================================

    private static RectTransform List(Transform parent, float spacing, float top)
    {
        RectTransform list = Rect("List", parent);
        Place(list, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -top), new Vector2(-HalleyTheme.Gutter * 2f, 0));
        Column(list, spacing, new RectOffset(0, 0, 0, 0));
        list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return list;
    }

    private static void SectionLabel(RectTransform parent, string text)
    {
        var l = Label(parent, text + "Header", text, HalleyTheme.Small, HalleyTheme.TextMuted, TextAlignmentOptions.BottomLeft);
        l.characterSpacing = 4;
        Sized(l.gameObject, -1, 60);
    }

    private static void FieldLabel(RectTransform parent, string text)
    {
        var l = Label(parent, text + "Label", text, HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.BottomLeft);
        Sized(l.gameObject, -1, 52);
    }

    private static void Spacer(RectTransform parent, float height)
    {
        Sized(Rect("Spacer", parent).gameObject, -1, height);
    }

    private static HalleyToggle ToggleRow(RectTransform parent, string text, Sprite icon)
    {
        RectTransform row = Rect(text.Replace(" ", "") + "Row", parent);
        Sized(row.gameObject, -1, HalleyTheme.ButtonHeight);
        Image bg = Img(row, "Background", K.Rounded, HalleyTheme.Surface, HalleyTheme.CardRadius, true);
        Fill(bg.rectTransform);

        Image i = Img(row, "Icon", icon, HalleyTheme.TextSecondary);
        i.preserveAspect = true;
        Place(i.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(60, 60));
        var label = Label(row, "Label", text, HalleyTheme.Body, HalleyTheme.Text, TextAlignmentOptions.MidlineLeft);
        Fill(label.rectTransform, 128, 0, 220, 0);

        var toggle = row.gameObject.AddComponent<HalleyToggle>();
        toggle.Button = MakeButton(row.gameObject, bg);
        toggle.Track = Img(row, "Track", K.Rounded, HalleyTheme.Accent, 36f);
        Place(toggle.Track.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(128, 72));
        Image knob = Img(toggle.Track.transform, "Knob", K.Circle, Color.white);
        Place(knob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(28, 0), new Vector2(56, 56));
        toggle.Knob = knob.rectTransform;
        toggle.KnobTravel = 28f;
        return toggle;
    }

    private static Button SocialTile(RectTransform parent, string text, Sprite icon)
    {
        RectTransform tile = Rect(text, parent);
        Image bg = Img(tile, "Background", K.Rounded, HalleyTheme.Surface, HalleyTheme.CardRadius, true);
        Fill(bg.rectTransform);
        Image i = Img(tile, "Icon", icon, HalleyTheme.Text);
        i.preserveAspect = true;
        Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 18), new Vector2(64, 64));
        var l = Label(tile, "Label", text, HalleyTheme.Small, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        Place(l.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(0, 40));
        return MakeButton(tile.gameObject, bg);
    }

    private static HalleyRewardRow RewardRow(RectTransform parent, string name, Sprite icon, string title)
    {
        RectTransform row = Rect(name + "Row", parent);
        Sized(row.gameObject, -1, 180);
        var r = row.gameObject.AddComponent<HalleyRewardRow>();
        Image bg = Img(row, "Background", K.Rounded, HalleyTheme.Surface, HalleyTheme.CardRadius);
        Fill(bg.rectTransform);

        Image i = Img(row, "Icon", icon, HalleyTheme.Text);
        i.preserveAspect = true;
        Place(i.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(72, 72));

        var t = Label(row, "Title", title, HalleyTheme.Body, HalleyTheme.Text, TextAlignmentOptions.BottomLeft);
        Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(150, 2), new Vector2(-150 - 280, 56));
        Image coin = Img(row, "Coin", K.Coin, HalleyTheme.Coin);
        coin.preserveAspect = true;
        Place(coin.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 1), new Vector2(150, -10), new Vector2(36, 36));
        r.AmountLabel = Label(row, "Amount", "+0", HalleyTheme.Caption, HalleyTheme.Coin, TextAlignmentOptions.MidlineLeft);
        Place(r.AmountLabel.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 1), new Vector2(198, -4), new Vector2(240, 48));

        TextMeshProUGUI label;
        r.ActionButton = PillButton(row, "Action", "Go", HalleyTheme.Accent, HalleyTheme.OnAccent, out label);
        Place((RectTransform)r.ActionButton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-32, 0), new Vector2(232, 108));
        r.ActionLabel = label;
        r.ActionBackground = (Image)r.ActionButton.targetGraphic;
        return r;
    }

    private static TextMeshProUGUI StatTile(RectTransform parent, string caption)
    {
        RectTransform tile = Rect(caption.Replace(" ", ""), parent);
        Image bg = Img(tile, "Background", K.Rounded, HalleyTheme.Surface, HalleyTheme.CardRadius);
        Fill(bg.rectTransform);
        var c = Label(tile, "Caption", caption, HalleyTheme.Caption, HalleyTheme.TextSecondary, TextAlignmentOptions.Center);
        Place(c.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(0, 50));
        var v = Label(tile, "Value", "-", HalleyTheme.Title, HalleyTheme.Text, TextAlignmentOptions.Center);
        Place(v.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 1), new Vector2(0, 8), new Vector2(0, 80));
        return v;
    }

    private static TMP_InputField InputField(RectTransform parent, string name, string placeholder, bool password)
    {
        RectTransform root = Rect(name, parent);
        Sized(root.gameObject, -1, 128);
        Image bg = Img(root, "Background", K.Rounded, HalleyTheme.Surface, 32f, true);
        Fill(bg.rectTransform);

        RectTransform area = Rect("Text Area", root);
        Fill(area, 40, 0, 40, 0);
        area.gameObject.AddComponent<RectMask2D>();
        var ph = Label(area, "Placeholder", placeholder, HalleyTheme.Body, HalleyTheme.TextMuted, TextAlignmentOptions.MidlineLeft);
        Fill(ph.rectTransform);
        var text = Label(area, "Text", "", HalleyTheme.Body, HalleyTheme.Text, TextAlignmentOptions.MidlineLeft);
        Fill(text.rectTransform);

        var field = root.gameObject.AddComponent<TMP_InputField>();
        field.targetGraphic = bg;
        field.textViewport = area;
        field.textComponent = text;
        field.placeholder = ph;
        field.fontAsset = K.Font;
        field.pointSize = HalleyTheme.Body;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.contentType = password ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Alphanumeric;
        field.characterLimit = 24;
        field.customCaretColor = true;
        field.caretColor = HalleyTheme.Accent;
        field.caretWidth = 3;
        field.selectionColor = HalleyTheme.WithAlpha(HalleyTheme.Accent, 0.3f);
        return field;
    }

    // =====================================================================
    // Buttons
    // =====================================================================

    private static Button PillButton(Transform parent, string name, string text, Color fill, Color textColor,
                                     out TextMeshProUGUI label, Sprite icon = null)
    {
        RectTransform rt = Rect(name, parent);
        Image bg = Img(rt, "Background", K.Rounded, fill, HalleyTheme.ButtonHeight * 0.5f, true);
        Fill(bg.rectTransform);

        if (icon != null)
        {
            RectTransform row = Rect("Content", rt);
            Fill(row);
            Row(row, 18, TextAnchor.MiddleCenter, new RectOffset(0, 0, 0, 0));
            Image i = Img(row, "Icon", icon, textColor);
            i.preserveAspect = true;
            Sized(i.gameObject, 56, 56);
            label = Label(row, "Label", text, HalleyTheme.Body, textColor, TextAlignmentOptions.Center);
            Sized(label.gameObject, -1, 60);
        }
        else
        {
            label = Label(rt, "Label", text, HalleyTheme.Body, textColor, TextAlignmentOptions.Center);
            Fill(label.rectTransform, 24, 0, 24, 0);
        }
        return MakeButton(rt.gameObject, bg);
    }

    private static Button TextButton(RectTransform parent, string name, string text)
    {
        RectTransform rt = Rect(name, parent);
        Sized(rt.gameObject, -1, HalleyTheme.ButtonHeight);
        Image hit = Img(rt, "Hit", null, new Color(0, 0, 0, 0), -1f, true);
        Fill(hit.rectTransform);
        var l = Label(rt, "Label", text, HalleyTheme.Body, HalleyTheme.Accent, TextAlignmentOptions.Center);
        Fill(l.rectTransform);
        Button b = MakeButton(rt.gameObject, hit);
        b.targetGraphic = l;
        return b;
    }

    /// <summary>Plain icon with an invisible 44dp+ tap area. Child 0 = hit area, child 1 = icon.</summary>
    private static Button IconButton(Transform parent, string name, Sprite icon, float iconSize)
    {
        RectTransform rt = Rect(name, parent);
        rt.sizeDelta = new Vector2(HalleyTheme.IconButton, HalleyTheme.IconButton);
        Image hit = Img(rt, "Hit", null, new Color(0, 0, 0, 0), -1f, true);
        Fill(hit.rectTransform);
        Image i = Img(rt, "Icon", icon, HalleyTheme.Text);
        i.preserveAspect = true;
        Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize));
        Button b = MakeButton(rt.gameObject, hit);
        b.targetGraphic = i;
        return b;
    }

    private static Button MakeButton(GameObject go, Graphic target, bool feedback = true)
    {
        Button b = go.GetComponent<Button>();
        if (b == null) b = go.AddComponent<Button>();
        b.targetGraphic = target;
        b.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = Color.white;  // no sticky hover tint on touch
        cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        cb.disabledColor = new Color(1f, 1f, 1f, 0.4f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        Navigation nav = b.navigation;
        nav.mode = Navigation.Mode.None;
        b.navigation = nav;
        if (feedback && go.GetComponent<ButtonFeedback>() == null) go.AddComponent<ButtonFeedback>();
        return b;
    }

    // =====================================================================
    // Primitives
    // =====================================================================

    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = UILayer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    private static Image Img(Transform parent, string name, Sprite sprite, Color color, float radius = -1f, bool raycast = false)
    {
        RectTransform rt = Rect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        if (radius > 0f && sprite != null)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = HalleyUIKit.SpriteRadius / radius;
        }
        return img;
    }

    private static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color,
                                         TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
    {
        RectTransform rt = Rect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (K != null && K.Font != null) tmp.font = K.Font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.fontStyle = style;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        return tmp;
    }

    /// <summary>Soft drop shadow so HUD text reads on bright levels.</summary>
    private static void Shadowed(TextMeshProUGUI tmp)
    {
        var shadow = tmp.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
        shadow.effectDistance = new Vector2(0f, -3f);
    }

    private static HorizontalLayoutGroup Row(Transform t, float spacing, TextAnchor align, RectOffset padding)
    {
        var hlg = t.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = spacing;
        hlg.childAlignment = align;
        hlg.padding = padding;
        hlg.childControlWidth = true; hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;
        return hlg;
    }

    private static VerticalLayoutGroup Column(Transform t, float spacing, RectOffset padding)
    {
        var vlg = t.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = spacing;
        vlg.padding = padding;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        return vlg;
    }

    private static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    private static void Fill(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static void Sized(GameObject go, float width, float height)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
        if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
    }

    private static void IgnoreLayout(Graphic g)
    {
        var le = g.gameObject.GetComponent<LayoutElement>();
        if (le == null) le = g.gameObject.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
    }

    private static Sprite Pick(Sprite[] sprites, int index)
    {
        return sprites != null && index < sprites.Length ? sprites[index] : null;
    }
}
