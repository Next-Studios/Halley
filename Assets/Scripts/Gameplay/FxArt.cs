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
    public static Texture2D FlameRibbon { get { return Texture("flame_05_rotated", TrailArt.BodyRibbon); } }
    public static Texture2D SpeedRibbon { get { return Texture("trace_05_rotated", TrailArt.CoreRibbon); } }
    public static Texture2D BoltRibbonA { get { return Texture("spark_05_rotated", TrailArt.CoreRibbon); } }
    public static Texture2D BoltRibbonB { get { return Texture("spark_06_rotated", TrailArt.CoreRibbon); } }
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
