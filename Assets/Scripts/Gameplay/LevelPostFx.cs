using Halley.Core;

/// <summary>
/// Per-level post-processing, as the game sees it. The URP work lives in
/// Assets/Scripts/Rendering (assembly Halley.Rendering, compiled only when the
/// URP package is installed); this facade does nothing without it, so the
/// project compiles and plays on either pipeline.
/// </summary>
public static class LevelPostFx
{
    private static float _pulse;

    /// <summary>True when URP is active and its post-processing backend is loaded.</summary>
    public static bool UrpActive
    {
        get { return PostFx.Backend != null && PostFx.Backend.Active; }
    }

    /// <summary>0..1 music loudness from LevelExtras (Neon Hive); pumps the bloom.</summary>
    public static float Pulse
    {
        get { return _pulse; }
        set
        {
            _pulse = value;
            if (PostFx.Backend != null) PostFx.Backend.SetPulse(value);
        }
    }

    public static void Create(LevelDefinition def)
    {
        if (!UrpActive || def == null) return;
        _pulse = 0f;
        PostFx.Backend.Create(new PostFxSettings
        {
            Accent = def.AccentColor,
            Bright = def.BrightBackground,
            Bloom = def.Bloom,
            BloomThreshold = def.BloomThreshold,
            Saturation = def.Saturation,
            Contrast = def.Contrast,
            Vignette = def.Vignette,
            ChromaticAberration = def.ChromaticAberration,
            FilmGrain = def.FilmGrain,
        });
    }

    /// <summary>Blur the scene behind menus (fades in and out).</summary>
    public static void SetMenuBlur(bool on)
    {
        if (PostFx.Backend != null) PostFx.Backend.SetMenuBlur(on);
    }
}
