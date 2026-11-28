using UnityEngine;

/// <summary>
/// Design tokens for the Halley menu UI. Every color, size and timing the
/// UI uses comes from here, so the look can be tuned in one place.
/// Sizes are in canvas units at the 1080x1920 reference resolution
/// (1080 units across a ~360dp phone, so 3 units ~ 1dp).
/// </summary>
public static class HalleyTheme
{
    // ---- Colors -----------------------------------------------------------
    public static readonly Color Text = Hex("#F2F5FF");
    public static readonly Color TextSecondary = Hex("#98A2C3");
    public static readonly Color TextMuted = Hex("#6B7494");

    public static readonly Color Accent = Hex("#6EE7F2");      // comet cyan
    public static readonly Color OnAccent = Hex("#062A2E");
    public static readonly Color Coin = Hex("#FFC94A");        // gold
    public static readonly Color OnCoin = Hex("#3B2A00");
    public static readonly Color Danger = Hex("#FF6B81");
    public static readonly Color Success = Hex("#5BE49B");

    public static readonly Color Surface = new Color(1f, 1f, 1f, 0.06f);
    public static readonly Color SurfaceStrong = new Color(1f, 1f, 1f, 0.10f);
    public static readonly Color Border = new Color(1f, 1f, 1f, 0.10f);
    public static readonly Color DialogSurface = Hex("#141A2E");
    public static readonly Color Scrim = Hex("#060912");

    // ---- Type scale (TextMeshPro point sizes) ------------------------------
    public const float Display = 96f;
    public const float Title = 52f;
    public const float Heading = 46f;
    public const float Body = 38f;
    public const float Caption = 32f;
    public const float Small = 28f;

    // ---- Layout -------------------------------------------------------------
    public const float ReferenceWidth = 1080f;
    public const float ReferenceHeight = 1920f;
    // Same blend as the original menu canvas (720x1280, match 0.25). The idle
    // player animation traces the Play triangle in world space, so the triangle
    // must scale exactly like it did before on every aspect ratio.
    public const float MatchWidthOrHeight = 0.25f;
    // Original Play button: 250x250 at the 720-wide reference = 375 here.
    public const float PlayTriangleSize = 375f;
    public const float TopBarHeight = 168f;
    public const float TabBarHeight = 196f;
    public const float Gutter = 48f;          // screen side padding
    public const float Gap = 24f;
    public const float CardRadius = 40f;
    public const float ButtonHeight = 144f;   // >= 48dp touch target
    public const float IconButton = 132f;

    // ---- Motion (seconds, unscaled time) ------------------------------------
    public const float ScreenFade = 0.18f;
    public const float ScreenSlide = 36f;
    public const float DialogFade = 0.16f;
    public const float ToastTime = 2.2f;

    /// <summary>
    /// The Iceland level (index 2) has a bright background, so menus need a
    /// heavier scrim behind them to stay readable.
    /// </summary>
    public static bool IsBrightLevel
    {
        get
        {
            int level = PlayerPrefs.GetInt("Level", 0);
            LevelDefinition def = LevelCatalog.Get(level);
            return def != null ? def.BrightBackground : level == 2;
        }
    }

    public static float ScrimAlpha(float requested)
    {
        // A light wash over snow turns everything flat grey and unreadable; go properly dark instead.
        return IsBrightLevel ? Mathf.Clamp(requested + 0.3f, 0.74f, 0.88f) : requested;
    }

    /// <summary>
    /// Thousands-grouped number that's the same on every device. Locale
    /// formatting (e.g. fa-IR) can use separators the UI font has no glyph for.
    /// </summary>
    public static string Number(int value)
    {
        return value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static Color WithAlpha(Color c, float a)
    {
        c.a = a;
        return c;
    }

    private static Color Hex(string hex)
    {
        Color c;
        ColorUtility.TryParseHtmlString(hex, out c);
        return c;
    }
}

/// <summary>HUD colours that stay readable on bright levels (Iceland): dark ink instead of white.</summary>
public static class HalleyHudInk
{
    public static readonly Color DarkText = new Color(0.05f, 0.09f, 0.2f, 1f);
    public static readonly Color DarkSecondary = new Color(0.16f, 0.24f, 0.4f, 1f);

    public static Color Text { get { return HalleyTheme.IsBrightLevel ? DarkText : HalleyTheme.Text; } }
    public static Color Secondary { get { return HalleyTheme.IsBrightLevel ? DarkSecondary : HalleyTheme.TextSecondary; } }

    /// <summary>Deepens bright accent colours (cyan, gold) so they read on snow.</summary>
    public static Color Readable(Color c)
    {
        return HalleyTheme.IsBrightLevel ? Color.Lerp(c, new Color(0.02f, 0.06f, 0.18f, c.a), 0.45f) : c;
    }
}
