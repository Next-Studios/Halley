using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The particle and trail sprites from Kenney's CC0 Particle Pack and Smoke
/// Particles (Assets/Resources/Halley/Fx, credits in Assets/Art/External/LICENSES.md).
/// Every getter falls back to a sprite drawn in code, so a missing file
/// never breaks an effect.
/// </summary>
public static class FxArt
{
    private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

    public static Texture2D Texture(string name, Texture2D fallback)
    {
        Texture2D tex;
        if (!Textures.TryGetValue(name, out tex))
        {
            tex = Resources.Load<Texture2D>("Halley/Fx/" + name);
            Textures[name] = tex;
        }
        return tex != null ? tex : fallback;
    }

    public static Sprite Sprite(string name, Sprite fallback)
    {
        Sprite sprite;
        if (Sprites.TryGetValue(name, out sprite) && sprite != null) return sprite;
        Texture2D tex = Texture(name, null);
        if (tex == null) return fallback;
        sprite = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
        sprite.name = name;
        Sprites[name] = sprite;
        return sprite;
    }

    // ---- Named art (one place to swap a look) ----------------------------------------------

    public static Texture2D SoftDot { get { return Texture("circle_05", PickupArt.Disc.texture); } }
    public static Texture2D Star { get { return Texture("star_04", PickupArt.Sparkle.texture); } }
    public static Texture2D BigStar { get { return Texture("star_07", PickupArt.Sparkle.texture); } }
    public static Texture2D BrightStar { get { return Texture("star_09", PickupArt.Sparkle.texture); } }
    public static Texture2D Magic { get { return Texture("magic_05", PickupArt.Sparkle.texture); } }
    public static Texture2D Flame { get { return Texture("flame_04", PickupArt.Disc.texture); } }
    public static Texture2D FlameTongue { get { return Texture("flame_01", PickupArt.Disc.texture); } }
    public static Texture2D Smoke { get { return Texture("smoke_04", PickupArt.Disc.texture); } }
    public static Texture2D DarkSmoke { get { return Texture("blackSmoke05", PickupArt.Disc.texture); } }
    public static Texture2D Puff { get { return Texture("whitePuff05", PickupArt.Disc.texture); } }
    public static Texture2D Twirl { get { return Texture("twirl_03", PickupArt.Disc.texture); } }
    public static Texture2D Streak { get { return Texture("trace_07", PickupArt.Disc.texture); } }
    // Trail ribbons (white, shape in alpha; u along the trail, head at u = 0)
    /// <summary>Flame tongues, bright at the head and wisping back (OpenGameArt "Fire Texture, Laser Texture").</summary>
    public static Texture2D FlameRibbon { get { return Texture("trail_flames", TrailArt.BodyRibbon); } }
    /// <summary>Seamless electric arcs, tiled along the ribbon (OpenGameArt "lightning", wreaderror).</summary>
    public static Texture2D BoltRibbonA { get { return Texture("trail_bolt_a", TrailArt.CoreRibbon); } }
    public static Texture2D BoltRibbonB { get { return Texture("trail_bolt_b", TrailArt.CoreRibbon); } }
    public static Texture2D BoltRibbonC { get { return Texture("trail_bolt_c", TrailArt.CoreRibbon); } }

    // Trail tails (Kenney Particle Pack)
    public static Texture2D FireBall { get { return Texture("fire_02", PickupArt.Disc.texture); } }
    public static Texture2D SmokyFlameA { get { return Texture("flame_02", PickupArt.Disc.texture); } }
    public static Texture2D SmokyFlameB { get { return Texture("flame_03", PickupArt.Disc.texture); } }
    public static Texture2D CrackleA { get { return Texture("spark_02", PickupArt.Sparkle.texture); } }
    public static Texture2D CrackleB { get { return Texture("spark_03", PickupArt.Sparkle.texture); } }

    // Level particles (Kenney Particle Pack, OpenGameArt snowflakes, hex drawn for Halley)
    public static Texture2D Bokeh { get { return Texture("circle_01", PickupArt.Disc.texture); } }
    public static Texture2D BokehRing { get { return Texture("circle_02", PickupArt.Disc.texture); } }
    public static Texture2D FlameWispA { get { return Texture("flame_05", PickupArt.Disc.texture); } }
    public static Texture2D FlameWispB { get { return Texture("flame_06", PickupArt.Disc.texture); } }
    public static Texture2D CloudA { get { return Texture("smoke_05", PickupArt.Disc.texture); } }
    public static Texture2D CloudB { get { return Texture("smoke_08", PickupArt.Disc.texture); } }
    public static Texture2D CrossStar { get { return Texture("star_06", PickupArt.Sparkle.texture); } }
    public static Texture2D RayStar { get { return Texture("star_08", PickupArt.Sparkle.texture); } }
    public static Texture2D StreakLine { get { return Texture("trace_01", PickupArt.Disc.texture); } }
    public static Texture2D SnowflakeA { get { return Texture("snowflake_a", PickupArt.Sparkle.texture); } }
    public static Texture2D SnowflakeB { get { return Texture("snowflake_b", PickupArt.Sparkle.texture); } }
    public static Texture2D HexCell { get { return Texture("hex_cell", PickupArt.DashRing.texture); } }
    /// <summary>A single dancing flame, 12 x 6 = 72 frames (Taurán, OpenGameArt, CC0).</summary>
    public static Texture2D FlameFlipbook { get { return Texture("flame_flipbook", PickupArt.Disc.texture); } }
    /// <summary>A burning fire, 8 x 5 = 40 frames of 96 x 144 cells, bottom-aligned (Mikodrak, OpenGameArt, CC0).</summary>
    public static Texture2D FireFlipbook { get { return Texture("fire_flipbook", PickupArt.Disc.texture); } }
    /// <summary>Asteroids drawn for Halley from the Screaming Brain crater noise, hot rim on the lower left.</summary>
    public static Texture2D MeteorA { get { return Texture("meteor_a", PickupArt.Disc.texture); } }
    public static Texture2D MeteorB { get { return Texture("meteor_b", PickupArt.Disc.texture); } }
    public static Texture2D MeteorC { get { return Texture("meteor_c", PickupArt.Disc.texture); } }

    // Seamless grey noise that scrolls along ribbons (Screaming Brain Studios Noise Texture Pack); null = no noise
    public static Texture2D NoiseStreak { get { return Texture("noise_streak", null); } }
    public static Texture2D NoisePerlin { get { return Texture("noise_perlin", null); } }
    public static Texture2D NoiseTurbulence { get { return Texture("noise_turbulence", null); } }
    public static Texture2D NoiseFlow { get { return Texture("noise_flow", null); } }
    public static Texture2D BigLight { get { return Texture("light_02", PickupArt.Glow.texture); } }

    public static Sprite GlowSprite { get { return Sprite("circle_05", PickupArt.Glow); } }
    public static Sprite FlareSprite { get { return Sprite("flare_01", PickupArt.Sparkle); } }
    public static Sprite HaloSprite { get { return Sprite("light_03", PickupArt.Bubble); } }
    public static Sprite RingSprite { get { return Sprite("light_01", PickupArt.DashRing); } }
    public static Sprite CompassSprite { get { return Sprite("magic_03", PickupArt.DashRing); } }
    public static Sprite StarSprite { get { return Sprite("star_04", PickupArt.Sparkle); } }
    public static Sprite SparkSpriteA { get { return Sprite("spark_01", PickupArt.Sparkle); } }
    public static Sprite SparkSpriteB { get { return Sprite("spark_04", PickupArt.Sparkle); } }
    public static Sprite TwirlSpriteA { get { return Sprite("twirl_01", PickupArt.DashRing); } }
    public static Sprite TwirlSpriteB { get { return Sprite("twirl_02", PickupArt.DashRing); } }
    public static Sprite FlameSprite { get { return Sprite("flame_01", PickupArt.Glow); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Textures.Clear();
        Sprites.Clear();
    }
}
