using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The particle design of each level (LevelDefinition.Extras), parented to the
/// camera: most layers sit behind the bars, a few in front for depth. Art comes
/// from FxArt (CC0 Kenney particles, OpenGameArt snowflakes; see LICENSES.md).
///   Prism  (World of Color) colour sparks cycling through the rainbow, light blobs, bokeh rings, glints
///   Embers (Hell)           animated little flames floating up everywhere, a burning fire line along the bottom,
///                           streaking sparks, lava haze, ash, heat glow
///   Snow   (Iceland)        tumbling snowflake crystals, distant snow, frost mist, soft flakes in front
///   Stars  (Deep Space)     meteors with burning tails and embers, nebula clouds, twinkling and bright stars,
///                           dust streaks, shooting stars
///   Pulse  (Neon Hive)      neon hex cells and edge glow pulsing with the music, neon rain, swarming pollen
/// Most layers scroll faster when the comet flies faster (parallax, see Tick); flipbook fire,
/// meteors and shooting stars keep their own speed.
/// </summary>
public class LevelExtras
{
    private const float BackDepth = 360f;   // camera-local z: behind the bars, in front of the background
    private const float FrontDepth = 12f;   // in front of the bars

    private AmbienceStyle _style;
    private bool _bright;
    private readonly List<ParticleSystem> _scrolling = new List<ParticleSystem>();
    private readonly List<Material> _pulsing = new List<Material>();
    private SpriteRenderer _edgeGlow;
    private Color _edgeColor;
    private readonly float[] _samples = new float[256];
    private float _pulse;

    public static LevelExtras Create(Transform cameraRoot, LevelDefinition def, float w, float h)
    {
        if (def == null || def.Extras == AmbienceStyle.None) return null;
        var extras = new LevelExtras { _style = def.Extras, _bright = def.BrightBackground };
        extras.Build(cameraRoot, def, w, h);
        return extras;
    }

    private void Build(Transform root, LevelDefinition def, float w, float h)
    {
        switch (_style)
        {
            case AmbienceStyle.Prism: BuildPrism(root, w, h); break;
            case AmbienceStyle.Embers: BuildEmbers(root, w, h); break;
            case AmbienceStyle.Snow: BuildSnow(root, w, h); break;
            case AmbienceStyle.Stars: BuildStars(root, def.AccentColor, w, h); break;
            case AmbienceStyle.Pulse: BuildPulse(root, def.AccentColor, w, h); break;
        }
        foreach (ParticleSystem ps in _scrolling) ps.Play();
    }

    // ---- World of Color ----------------------------------------------------------------------

    private void BuildPrism(Transform root, float w, float h)
    {
        ParticleSystem blobs = Layer(root, "PrismBlobs", FxArt.BigLight, BackDepth, true, -8);
        ParticleSystem.MainModule m = blobs.main;
        m.startLifetime = 9f;
        m.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4f);
        m.startColor = Hues(0.16f);
        SpawnAcross(blobs, w, h, 0.7f);
        Drift(blobs, -0.6f, 0.15f);
        FadeInOut(blobs);

        ParticleSystem rings = Layer(root, "BokehRings", FxArt.Bokeh, BackDepth - 5f, true, -7);
        ParticleSystem.MainModule r = rings.main;
        r.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
        r.startSize = new ParticleSystem.MinMaxCurve(0.35f, 1.3f);
        r.startColor = Hues(0.3f);
        SpawnAcross(rings, w, h, 1.6f);
        Drift(rings, -0.5f, 0.1f);
        FadeInOut(rings);

        // Signature: colour sparks that float up and cycle through the rainbow as they live.
        ParticleSystem sparks = Layer(root, "ColorSparks", FxArt.SoftDot, BackDepth - 8f, true, -6);
        ParticleSystem.MainModule sm = sparks.main;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0.8f));
        SpawnAcross(sparks, w, h, 9f);
        Drift(sparks, 0.7f, 0.2f);
        Noise(sparks, 0.6f, 0.7f);
        ParticleSystem.ColorOverLifetimeModule cycle = sparks.colorOverLifetime;
        cycle.enabled = true;
        var hue = new Gradient();
        hue.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.3f, 0.65f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.25f), 0.33f),
                            new GradientColorKey(new Color(0.3f, 0.9f, 1f), 0.66f), new GradientColorKey(new Color(0.65f, 0.4f, 1f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        cycle.color = new ParticleSystem.MinMaxGradient(hue);
        Twinkle(sparks);
        Boost(sparks, 1.5f);

        ParticleSystem glints = Layer(root, "Glints", FxArt.CrossStar, BackDepth - 10f, true, -5);
        ParticleSystem.MainModule g = glints.main;
        g.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        g.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.36f);
        g.startColor = Hues(0.9f);
        g.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        SpawnAcross(glints, w, h, 4f);
        Drift(glints, -0.4f, 0f);
        Twinkle(glints);
    }

    // ---- Hell ---------------------------------------------------------------------------------

    private void BuildEmbers(Transform root, float w, float h)
    {
        // Lava haze: big dim red clouds churning along the bottom.
        ParticleSystem haze = Layer(root, "LavaHaze", FxArt.CloudA, BackDepth + 5f, true, -9);
        ParticleSystem.MainModule hm = haze.main;
        hm.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
        hm.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
        hm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        hm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.12f, 0.02f, 0.16f), new Color(1f, 0.35f, 0.05f, 0.1f));
        SpawnBottom(haze, w, h, 0.9f, 0.3f);
        Drift(haze, 0.35f, 0.15f);
        Spin(haze, 0.08f);
        FadeInOut(haze);

        // Fire line: a row of real burning fire (40-frame flipbook) licking up from the bottom edge.
        ParticleSystem fire = Layer(root, "FireLine", FxArt.FireFlipbook, BackDepth - 2f, true, -7);
        ParticleSystem.MainModule fl = fire.main;
        fl.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.6f);
        fl.startSize3D = true;
        fl.startSizeX = new ParticleSystem.MinMaxCurve(1.2f, 1.45f);
        fl.startSizeY = new ParticleSystem.MinMaxCurve(1.85f, 2.1f);   // cells are 96 x 144
        fl.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.55f, 1f), new Color(1f, 0.62f, 0.35f, 0.9f));
        SpawnBottom(fire, w, h, 6f, 0.55f);   // flame bases sit just below the screen edge
        Drift(fire, 0.25f, 0.05f);
        Flipbook(fire, 8, 5, 30f);
        FadeInOut(fire);
        Boost(fire, 1.2f);
        _scrolling.Remove(fire);   // parallax would also speed up the flipbook
        fire.Play();

        // Signature: little flames (72-frame flipbook of a single dancing flame) floating up all
        // over the screen, upright, in their natural colours.
        ParticleSystem flames = Layer(root, "LittleFlames", FxArt.FlameFlipbook, BackDepth - 5f, true, -6);
        ParticleSystem.MainModule fm = flames.main;
        fm.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
        fm.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1f);   // the flame fills ~40% of its cell
        fm.startColor = Color.white;
        SpawnAcross(flames, w, h, 3.2f);
        Drift(flames, 0.5f, 0.1f);
        Noise(flames, 0.25f, 0.6f);
        Flipbook(flames, 12, 6, 30f);
        GrowShrink(flames, 0.6f, 1f, 0.4f);
        FadeInOut(flames);
        Boost(flames, 1.3f);
        _scrolling.Remove(flames);
        flames.Play();

        // A soft orange glow under the flames so they light the air around them.
        ParticleSystem glow = Layer(root, "FlameGlow", FxArt.SoftDot, BackDepth, true, -8);
        ParticleSystem.MainModule gm = glow.main;
        gm.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
        gm.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        gm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.1f, 0.16f), new Color(1f, 0.25f, 0.05f, 0.1f));
        SpawnAcross(glow, w, h, 1.6f);
        Drift(glow, 0.9f, 0.12f);
        FadeInOut(glow);

        // Sparks: white-hot streaks that rise, wander and cool to red.
        ParticleSystem sparks = Layer(root, "EmberSparks", FxArt.SoftDot, BackDepth - 10f, true, -6);
        ParticleSystem.MainModule sm = sparks.main;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        sm.startColor = Color.white;
        SpawnBottom(sparks, w, h, 14f, -0.4f);
        Drift(sparks, 2.6f, 0.5f);
        Noise(sparks, 0.9f, 1f);
        Stretch(sparks, 0.09f, 1.6f);
        var cool = new Gradient();
        cool.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.1f), 0.35f), new GradientColorKey(new Color(0.8f, 0.1f, 0.02f), 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule col = sparks.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(cool);

        // Ash drifting down through the heat.
        ParticleSystem ash = Layer(root, "Ash", FxArt.SoftDot, BackDepth - 15f, false, -5);
        ParticleSystem.MainModule am = ash.main;
        am.startLifetime = 9f;
        am.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        am.startColor = new ParticleSystem.MinMaxGradient(new Color(0.12f, 0.09f, 0.08f, 0.7f), new Color(0.3f, 0.22f, 0.2f, 0.6f));
        SpawnTop(ash, w, h, 6f);
        Drift(ash, -0.7f, 0.3f);
        Noise(ash, 0.5f, 0.6f);
        FadeInOut(ash);

        _edgeColor = new Color(1f, 0.35f, 0.08f, 0.3f);
        _edgeGlow = EdgeGlow(root, "HeatGlow", w, h, -h * 0.5f, _edgeColor);
    }

    // ---- Iceland ------------------------------------------------------------------------------

    private void BuildSnow(Transform root, float w, float h)
    {
        // Iceland's background is pale: white reads, but needs a touch of blue in the small stuff.
        Color dot = _bright ? new Color(0.6f, 0.74f, 0.95f, 0.75f) : new Color(1f, 1f, 1f, 0.8f);
        Color crystal = _bright ? new Color(0.97f, 0.99f, 1f, 0.95f) : new Color(1f, 1f, 1f, 0.9f);

        ParticleSystem far = Layer(root, "SnowFar", FxArt.SoftDot, BackDepth, false, -7);
        ParticleSystem.MainModule m = far.main;
        m.startLifetime = 8f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        m.startColor = dot;
        SpawnTop(far, w, h, 16f);
        Drift(far, -0.9f, 0.25f);
        Noise(far, 0.4f, 0.6f);
        FadeInOut(far);

        // Real crystals, tumbling as they fall.
        Texture2D[] flakes = { FxArt.SnowflakeA, FxArt.SnowflakeB };
        for (int i = 0; i < flakes.Length; i++)
        {
            ParticleSystem f = Layer(root, "Snowflakes", flakes[i], BackDepth - 20f - i * 5f, false, -6);
            ParticleSystem.MainModule fm = f.main;
            fm.startLifetime = 6f;
            fm.startSize = i == 0 ? new ParticleSystem.MinMaxCurve(0.16f, 0.32f) : new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            fm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fm.startColor = crystal;
            SpawnTop(f, w, h, i == 0 ? 4.5f : 3f);
            Drift(f, -1.4f, 0.35f);
            Noise(f, 0.5f, 0.5f);
            Spin(f, 1.2f);
            FadeInOut(f);
        }

        // Frost mist rolling along the bottom.
        ParticleSystem mist = Layer(root, "FrostMist", FxArt.CloudB, BackDepth + 5f, false, -8);
        ParticleSystem.MainModule mm = mist.main;
        mm.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
        mm.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
        mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        mm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.22f), new Color(0.85f, 0.93f, 1f, 0.16f));
        SpawnBottom(mist, w, h, 0.7f, 0.4f);
        Drift(mist, 0.15f, 0.35f);
        Spin(mist, 0.06f);
        FadeInOut(mist);

        // Big soft flakes drifting past right in front of the lens.
        ParticleSystem near = Layer(root, "SnowNear", FxArt.Puff, FrontDepth, false, 20);
        ParticleSystem.MainModule n = near.main;
        n.startLifetime = 4f;
        n.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        n.startColor = new Color(dot.r, dot.g, dot.b, 0.2f);
        SpawnTop(near, w, h, 1.2f);
        Drift(near, -2.4f, 0.5f);
        Noise(near, 0.6f, 0.6f);
    }

    // ---- Deep Space ---------------------------------------------------------------------------

    private void BuildStars(Transform root, Color accent, float w, float h)
    {
        // Nebula: huge, faint, slowly turning clouds in the level's colours.
        Texture2D[] clouds = { FxArt.CloudA, FxArt.CloudB };
        for (int i = 0; i < clouds.Length; i++)
        {
            ParticleSystem neb = Layer(root, "Nebula", clouds[i], BackDepth + 10f, true, -9);
            ParticleSystem.MainModule nm = neb.main;
            nm.startLifetime = 16f;
            nm.startSize = new ParticleSystem.MinMaxCurve(4f, 7f);
            nm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            nm.startColor = i == 0
                ? new ParticleSystem.MinMaxGradient(new Color(accent.r, accent.g, accent.b, 0.1f), new Color(0.3f, 0.45f, 1f, 0.08f))
                : new ParticleSystem.MinMaxGradient(new Color(1f, 0.35f, 0.75f, 0.07f), new Color(0.45f, 0.3f, 1f, 0.1f));
            SpawnAcross(neb, w, h, 0.22f);
            Drift(neb, -0.15f, 0.05f);
            Spin(neb, 0.05f);
            FadeInOut(neb);
        }

        ParticleSystem stars = Layer(root, "Twinkle", FxArt.CrossStar, BackDepth, true, -7);
        ParticleSystem.MainModule m = stars.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.9f), Color.Lerp(accent, Color.white, 0.4f));
        m.startRotation = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
        SpawnAcross(stars, w, h, 7f);
        Drift(stars, -0.3f, 0f);
        Twinkle(stars);

        ParticleSystem bright = Layer(root, "BrightStars", FxArt.RayStar, BackDepth - 5f, true, -6);
        ParticleSystem.MainModule b = bright.main;
        b.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
        b.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
        b.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.9f, 1f, 0.9f), new Color(1f, 0.85f, 1f, 0.8f));
        b.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI);
        SpawnAcross(bright, w, h, 0.7f);
        Drift(bright, -0.4f, 0f);
        Twinkle(bright);
        Spin(bright, 0.15f);

        // Dust streaking past: reads as speed, scrolls faster as the comet speeds up.
        ParticleSystem dust = Layer(root, "SpaceDust", FxArt.StreakLine, BackDepth - 20f, true, -5);
        ParticleSystem.MainModule d = dust.main;
        d.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
        d.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
        d.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.75f, 1f, 0.35f), new Color(accent.r, accent.g, accent.b, 0.25f));
        SpawnTop(dust, w, h, 6f);
        Drift(dust, -7f, 0f);
        FadeInOut(dust);

        ParticleSystem shooting = Layer(root, "ShootingStars", FxArt.SoftDot, BackDepth - 10f, true, -5);
        ParticleSystem.MainModule s = shooting.main;
        s.startLifetime = 0.7f;
        s.startSize = 0.07f;
        s.startColor = new Color(1f, 1f, 1f, 0.95f);
        ParticleSystem.EmissionModule se = shooting.emission;
        se.rateOverTime = 0.35f;
        ParticleSystem.ShapeModule ss = shooting.shape;
        ss.shapeType = ParticleSystemShapeType.Box;
        ss.scale = new Vector3(w, 0.1f, 0.1f);
        ss.position = new Vector3(0f, h * 0.35f, 0f);
        ParticleSystem.VelocityOverLifetimeModule v = shooting.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.Local;
        v.x = new ParticleSystem.MinMaxCurve(-9f, -6f);
        v.y = new ParticleSystem.MinMaxCurve(-5f, -3f);
        v.z = new ParticleSystem.MinMaxCurve(0f);
        Stretch(shooting, 0.12f, 2f);
        FadeInOut(shooting);
        _scrolling.Remove(shooting);   // shooting stars keep their own speed
        shooting.Play();

        // Meteors: tumbling rocks diving down-left with a burning tail and a spray of embers.
        foreach (Texture2D rock in new[] { FxArt.MeteorA, FxArt.MeteorB, FxArt.MeteorC })
        {
            ParticleSystem meteor = Meteors(root, rock, w, h);
            _scrolling.Remove(meteor);   // own speed, like the shooting stars
            meteor.Play();
        }
    }

    private ParticleSystem Meteors(Transform root, Texture2D rock, float w, float h)
    {
        ParticleSystem ps = Layer(root, "Meteors", rock, BackDepth - 15f, false, -4);
        ParticleSystem.MainModule m = ps.main;
        m.startLifetime = 3.5f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
        m.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);   // keep the hot rim (lower left) facing forward
        m.startColor = Color.white;
        m.maxParticles = 6;
        ParticleSystem.EmissionModule e = ps.emission;
        e.rateOverTime = 0.2f;
        ParticleSystem.ShapeModule s = ps.shape;
        s.shapeType = ParticleSystemShapeType.Box;
        s.scale = new Vector3(w * 1.6f, 0.1f, 0.1f);
        s.position = new Vector3(w * 0.35f, h * 0.5f + 1f, 0f);   // shifted right: they travel left
        ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.Local;
        v.x = new ParticleSystem.MinMaxCurve(-3f, -1.5f);
        v.y = new ParticleSystem.MinMaxCurve(-4f, -2.5f);
        v.z = new ParticleSystem.MinMaxCurve(0f);
        Spin(ps, 0.3f);

        // Burning tail: one trail per rock, hot white-orange at the rock, cooling to violet nothing.
        ParticleSystem.TrailModule tr = ps.trails;
        tr.enabled = true;
        tr.mode = ParticleSystemTrailMode.PerParticle;
        tr.ratio = 1f;
        tr.lifetime = new ParticleSystem.MinMaxCurve(0.25f);   // a quarter of the rock's life
        tr.minVertexDistance = 0.05f;
        tr.worldSpace = false;
        tr.dieWithParticles = true;
        tr.sizeAffectsWidth = true;
        tr.textureMode = ParticleSystemTrailTextureMode.Stretch;
        tr.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.3f, 0.4f), new Keyframe(1f, 0f)));
        tr.inheritParticleColor = false;
        var burn = new Gradient();
        burn.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.55f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 0.35f), new GradientColorKey(new Color(0.55f, 0.2f, 0.8f), 1f) },
                     new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.5f, 0.35f), new GradientAlphaKey(0f, 1f) });
        tr.colorOverTrail = new ParticleSystem.MinMaxGradient(burn);
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.trailMaterial = FxMaterials.Ribbon(TrailArt.SoftRibbon, FxArt.NoiseTurbulence, new Vector4(1.5f, 1f, -2f, 0f), 0.4f, 1.4f, true);

        // Embers and a hot glow shed by every rock (Birth sub-emitters ride along with each meteor).
        ParticleSystem embers = Child(ps, "MeteorEmbers", FxArt.SoftDot, -3, 30f, 0.3f, 0.7f, 0.03f, 0.08f,
                                      new Color(1f, 0.85f, 0.4f, 1f), new Color(1f, 0.4f, 0.08f, 0.9f));
        ParticleSystem.MainModule em = embers.main;
        em.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        ParticleSystem glow = Child(ps, "MeteorGlow", FxArt.SoftDot, -5, 25f, 0.1f, 0.15f, 0.5f, 0.8f,
                                    new Color(1f, 0.5f, 0.15f, 0.3f), new Color(1f, 0.35f, 0.1f, 0.22f));
        ParticleSystem.SubEmittersModule sub = ps.subEmitters;
        sub.enabled = true;
        sub.AddSubEmitter(embers, ParticleSystemSubEmitterType.Birth, ParticleSystemSubEmitterProperties.InheritNothing);
        sub.AddSubEmitter(glow, ParticleSystemSubEmitterType.Birth, ParticleSystemSubEmitterProperties.InheritNothing);
        return ps;
    }

    /// <summary>An additive child system for use as a sub-emitter (it only emits from the parent's particles).</summary>
    private static ParticleSystem Child(ParticleSystem parent, string name, Texture texture, int order, float rate,
                                        float lifeMin, float lifeMax, float sizeMin, float sizeMax, Color a, Color b)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule m = ps.main;
        m.loop = true;
        m.startSpeed = 0f;
        m.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        m.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        m.startColor = new ParticleSystem.MinMaxGradient(a, b);
        m.simulationSpace = ParticleSystemSimulationSpace.Local;   // same space as the parent: they stay with the camera
        m.maxParticles = 150;
        ParticleSystem.EmissionModule e = ps.emission;
        e.rateOverTime = rate;
        ParticleSystem.ShapeModule s = ps.shape;
        s.shapeType = ParticleSystemShapeType.Sphere;
        s.radius = 0.08f;
        FadeOut(ps);
        var r = go.GetComponent<ParticleSystemRenderer>();
        Material mat = FxMaterials.Additive(texture);
        if (mat != null) r.sharedMaterial = mat;
        r.sortingOrder = order;
        return ps;
    }

    // ---- Neon Hive ----------------------------------------------------------------------------

    private void BuildPulse(Transform root, Color accent, float w, float h)
    {
        var neon = new Gradient();
        neon.SetKeys(new[] { new GradientColorKey(accent, 0f), new GradientColorKey(new Color(0f, 0.94f, 1f), 0.5f), new GradientColorKey(new Color(0.7f, 0.4f, 1f), 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

        // Hex cells drifting up; their brightness follows the music.
        ParticleSystem hexes = Layer(root, "HexCells", FxArt.HexCell, BackDepth, true, -7);
        ParticleSystem.MainModule hm = hexes.main;
        hm.startLifetime = new ParticleSystem.MinMaxCurve(6f, 8f);
        hm.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
        hm.startColor = new ParticleSystem.MinMaxGradient(neon) { mode = ParticleSystemGradientMode.RandomColor };
        hm.startRotation = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        SpawnAcross(hexes, w, h, 1.3f);
        Drift(hexes, 0.4f, 0.08f);
        FadeInOut(hexes, 0.45f);
        Renderer hexRenderer = hexes.GetComponent<Renderer>();
        if (hexRenderer.sharedMaterial != null && hexRenderer.sharedMaterial.HasProperty("_Boost"))
            _pulsing.Add(hexRenderer.material);   // own instance: only this layer pulses

        // Neon rain.
        ParticleSystem rain = Layer(root, "NeonRain", FxArt.StreakLine, BackDepth - 10f, true, -6);
        ParticleSystem.MainModule rm = rain.main;
        rm.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.5f);
        rm.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        rm.startColor = new ParticleSystem.MinMaxGradient(neon) { mode = ParticleSystemGradientMode.RandomColor };
        SpawnTop(rain, w, h, 5f);
        Drift(rain, -7.5f, 0f);
        FadeInOut(rain, 0.5f);

        // Pollen: tiny gold motes swarming like bees.
        ParticleSystem pollen = Layer(root, "Pollen", FxArt.SoftDot, BackDepth - 20f, true, -5);
        ParticleSystem.MainModule pm = pollen.main;
        pm.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
        pm.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
        pm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.25f, 0.95f), new Color(1f, 0.6f, 0.1f, 0.85f));
        SpawnAcross(pollen, w, h, 8f);
        Drift(pollen, -0.3f, 0.2f);
        Noise(pollen, 1.3f, 1.6f);
        FadeInOut(pollen);

        _edgeColor = new Color(accent.r, accent.g, accent.b, 0.3f);
        _edgeGlow = EdgeGlow(root, "PulseGlow", w, h, -h * 0.5f, _edgeColor);
        var top = EdgeGlow(root, "PulseGlowTop", w, h, h * 0.5f, new Color(0f, 0.94f, 1f, 0.2f));
        top.transform.SetParent(_edgeGlow.transform, true);
    }

    // ---- Per frame ----------------------------------------------------------------------------

    /// <summary>Called every frame with the camera's scroll speed.</summary>
    public void Tick(float cameraSpeed)
    {
        foreach (ParticleSystem ps in _scrolling)
        {
            if (ps == null) continue;
            ParticleSystem.MainModule m = ps.main;
            m.simulationSpeed = 0.35f + 0.3f * cameraSpeed;   // parallax: faster when flying
        }

        if (_style == AmbienceStyle.Pulse)
        {
            // Loudness of what's playing right now, smoothed: fast attack, slow release.
            AudioListener.GetOutputData(_samples, 0);
            float sum = 0f;
            foreach (float s in _samples) sum += s * s;
            float rms = Mathf.Sqrt(sum / _samples.Length);
            float target = Mathf.Clamp01(rms * 4f);
            _pulse = target > _pulse ? Mathf.Lerp(_pulse, target, 0.5f) : Mathf.MoveTowards(_pulse, target, Time.deltaTime * 1.5f);
            LevelPostFx.Pulse = _pulse;
            foreach (Material mat in _pulsing) if (mat != null) mat.SetFloat("_Boost", 0.6f + 1.8f * _pulse);
        }

        if (_edgeGlow != null)
        {
            float k = _style == AmbienceStyle.Pulse ? 0.5f + 1.2f * _pulse : 0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 1.7f, 0.5f);
            Color c = _edgeColor;
            c.a *= k;
            _edgeGlow.color = c;
        }
    }

    // ---- Helpers ----------------------------------------------------------------------------

    private ParticleSystem Layer(Transform root, string name, Texture texture, float depth, bool additive, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(0f, 0f, depth);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule m = ps.main;
        m.loop = true;
        m.prewarm = true;
        m.duration = 5f;
        m.startSpeed = 0f;
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        m.maxParticles = 150;
        var r = go.GetComponent<ParticleSystemRenderer>();
        // Additive light disappears on a pale background: bright levels blend normally.
        Material mat = additive && !_bright ? FxMaterials.Additive(texture) : FxMaterials.Alpha(texture);
        if (mat != null) r.sharedMaterial = mat;
        r.sortingOrder = order;
        _scrolling.Add(ps);
        return ps;
    }

    private static Gradient HueGradient(float alpha)
    {
        var hues = new Gradient();
        hues.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.35f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.8f, 0.3f), 0.33f),
                             new GradientColorKey(new Color(0.3f, 0.85f, 1f), 0.66f), new GradientColorKey(new Color(0.55f, 1f, 0.5f), 1f) },
                     new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha, 1f) });
        return hues;
    }

    private static ParticleSystem.MinMaxGradient Hues(float alpha)
    {
        return new ParticleSystem.MinMaxGradient(HueGradient(alpha)) { mode = ParticleSystemGradientMode.RandomColor };
    }

    private static void SpawnAcross(ParticleSystem ps, float w, float h, float rate)
    {
        ParticleSystem.ShapeModule s = ps.shape;
        s.shapeType = ParticleSystemShapeType.Box;
        s.scale = new Vector3(w * 1.2f, h * 1.2f, 0.1f);
        ParticleSystem.EmissionModule e = ps.emission;
        e.rateOverTime = rate;
    }

    private static void SpawnTop(ParticleSystem ps, float w, float h, float rate)
    {
        ParticleSystem.ShapeModule s = ps.shape;
        s.shapeType = ParticleSystemShapeType.Box;
        s.scale = new Vector3(w * 1.2f, 0.1f, 0.1f);
        s.position = new Vector3(0f, h * 0.5f + 0.5f, 0f);
        ParticleSystem.EmissionModule e = ps.emission;
        e.rateOverTime = rate;
    }

    /// <summary>Spawn along the bottom edge; inset moves the line up into the screen (negative = below it).</summary>
    private static void SpawnBottom(ParticleSystem ps, float w, float h, float rate, float inset)
    {
        ParticleSystem.ShapeModule s = ps.shape;
        s.shapeType = ParticleSystemShapeType.Box;
        s.scale = new Vector3(w * 1.1f, 0.4f, 0.1f);
        s.position = new Vector3(0f, -h * 0.5f + inset, 0f);
        ParticleSystem.EmissionModule e = ps.emission;
        e.rateOverTime = rate;
    }

    private static void Drift(ParticleSystem ps, float vertical, float sideways)
    {
        ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.Local;
        v.x = new ParticleSystem.MinMaxCurve(-sideways, sideways);
        v.y = new ParticleSystem.MinMaxCurve(vertical * 0.7f, vertical * 1.3f);
        v.z = new ParticleSystem.MinMaxCurve(0f);
    }

    private static void Noise(ParticleSystem ps, float strength, float frequency)
    {
        ParticleSystem.NoiseModule n = ps.noise;
        n.enabled = true;
        n.strength = strength;
        n.frequency = frequency;
        n.scrollSpeed = 0.4f;
    }

    /// <summary>Brighter than its texture allows (own material instance, Halley/Fx shader only).</summary>
    private static void Boost(ParticleSystem ps, float boost)
    {
        var r = ps.GetComponent<ParticleSystemRenderer>();
        if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Boost")) r.material.SetFloat("_Boost", boost);
    }

    private static void Spin(ParticleSystem ps, float speed)
    {
        ParticleSystem.RotationOverLifetimeModule r = ps.rotationOverLifetime;
        r.enabled = true;
        r.z = new ParticleSystem.MinMaxCurve(-speed, speed);
    }

    private static void Stretch(ParticleSystem ps, float velocityScale, float lengthScale)
    {
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = velocityScale;
        r.lengthScale = lengthScale;
    }

    private static void Twinkle(ParticleSystem ps)
    {
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(0.5f, 0.5f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
    }

    private static void GrowShrink(ParticleSystem ps, float start, float peak, float end)
    {
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, start), new Keyframe(0.35f, peak), new Keyframe(1f, end)));
    }

    /// <summary>Plays a grid flipbook at a fixed frame rate, looping for the particle's whole life.</summary>
    private static void Flipbook(ParticleSystem ps, int tilesX, int tilesY, float fps)
    {
        ParticleSystem.TextureSheetAnimationModule t = ps.textureSheetAnimation;
        t.enabled = true;
        t.mode = ParticleSystemAnimationMode.Grid;
        t.numTilesX = tilesX;
        t.numTilesY = tilesY;
        t.animation = ParticleSystemAnimationType.WholeSheet;
        t.timeMode = ParticleSystemAnimationTimeMode.FPS;
        t.fps = fps;
    }

    private static void FadeOut(ParticleSystem ps)
    {
        ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
        c.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
        c.color = new ParticleSystem.MinMaxGradient(g);
    }

    private static void FadeInOut(ParticleSystem ps, float hold = 1f)
    {
        ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
        c.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(hold, 0.2f), new GradientAlphaKey(hold, 0.75f), new GradientAlphaKey(0f, 1f) });
        c.color = new ParticleSystem.MinMaxGradient(g);
    }

    private static SpriteRenderer EdgeGlow(Transform root, string name, float w, float h, float y, Color color)
    {
        SpriteRenderer r = PickupArt.Layer(root, name, PickupArt.Glow, color, 1f, -5);
        r.transform.localPosition = new Vector3(0f, y, BackDepth - 20f);
        r.transform.localScale = new Vector3(w * 1.6f, h * 0.45f, 1f);
        return r;
    }
}
