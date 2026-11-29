using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns a comet prefab into a finished trail (<see cref="TrailLook"/>):
///   - ribbons with flowing noise, additive: a wide glow, the coloured body and
///     a thin white-hot core, plus signature ribbons (flames, lightning, speed)
///   - an additive head: white-hot nucleus, coloured glow, turning halo, lens flare
///   - a particle tail: a glowing wake for every trail plus its signature
///     (layered fire, crackling lightning, glitter, star dust, void swirl, ...)
///   - the prefab's own emitter switched off (it buried every look in a blocky cloud)
/// Added at runtime by TrailCatalog. Uses FxMaterials (URP additive when set up).
/// </summary>
public class TrailStyle : MonoBehaviour
{
    private TrailLook _look;
    private readonly List<TrailRenderer> _ribbons = new List<TrailRenderer>();
    private readonly List<ParticleSystem> _effects = new List<ParticleSystem>();
    private ParticleSystem[] _own;
    private Transform _fxRoot;
    private SpriteRenderer _headGlow, _lensStar, _voidCore;
    private Transform[] _strands;
    private float[] _strandPhase;
    private float _glintTimer;
    private bool _visible = true;

    public static TrailStyle Apply(GameObject comet, TrailLook look)
    {
        if (comet == null || look == null) return null;
        TrailStyle style = comet.GetComponent<TrailStyle>();
        if (style == null) style = comet.AddComponent<TrailStyle>();
        style.Build(look);
        return style;
    }

    // =====================================================================
    // Build
    // =====================================================================

    private void Build(TrailLook look)
    {
        // Additive light vanishes on a pale background, so bright levels blend normally
        // (and ForBackground deepens the colours to match).
        _bright = HalleyTheme.IsBrightLevel;
        look = ForBackground(look);
        _look = look;
        if (_fxRoot != null) Destroy(_fxRoot.gameObject);
        _ribbons.Clear();
        _effects.Clear();

        _fxRoot = new GameObject("TrailFx").transform;
        _fxRoot.SetParent(transform, false);
        // Children are authored for the comet's usual 0.5 scale; ribbons and particles are world-space anyway.

        HideOwnParticles();

        Color body = look.TrailHead;
        Color tail = look.TrailTail;
        Color glow = WithAlpha(Color.Lerp(body, tail, 0.3f), 0.35f);
        Color hot = WithAlpha(Color.Lerp(body, Color.white, 0.65f), 0.95f);

        // Ribbons: glow (wide, long), body, core (thin, white-hot, short). Each carries a
        // noise texture scrolling from head to tail, so the trail reads as flowing energy.
        float w = look.TrailWidth;
        float t = look.TrailTime;
        if (look.Fx == TrailFx.Speed) { t *= 1.8f; w *= 0.75f; }
        Flow flow = FlowFor(look.Fx);
        Ribbon(_fxRoot, "Glow", w * 2.8f, t * 1.25f, glow, WithAlpha(tail, 0f), TrailArt.SoftRibbon, -3,
               FxArt.NoisePerlin, new Vector4(1.2f, 0.6f, -0.45f, 0.12f), 0.45f, 1.1f);
        Ribbon(_fxRoot, "Body", w, t, body, tail, TrailArt.BodyRibbon, -2,
               flow.Noise, flow.ST, flow.Amount, 1.35f);
        Ribbon(_fxRoot, "Core", w * 0.32f, t * 0.6f, hot, WithAlpha(body, 0f), TrailArt.CoreRibbon, -1,
               null, Vector4.zero, 0f, 1.5f);

        // Extra strands: Aurora waves, Prism hue-offset bands
        if (look.Fx == TrailFx.Aurora || look.Fx == TrailFx.Prism)
        {
            int n = look.Fx == TrailFx.Prism ? 3 : 2;
            _strands = new Transform[n];
            _strandPhase = new float[n];
            for (int i = 0; i < n; i++)
            {
                var strand = new GameObject("Strand" + i).transform;
                strand.SetParent(_fxRoot, false);
                Color c = look.Fx == TrailFx.Prism ? Color.HSVToRGB(i / (float)n, 0.8f, 1f) : Color.Lerp(look.ParticleA, look.ParticleB, i / (float)Mathf.Max(1, n - 1));
                Ribbon(strand, "Ribbon", w * 0.45f, t * 1.4f, WithAlpha(c, 0.75f), WithAlpha(c, 0f), TrailArt.BodyRibbon, -2,
                       look.Fx == TrailFx.Aurora ? FxArt.NoiseFlow : FxArt.NoiseStreak,
                       new Vector4(1.4f, 1f, -0.7f - 0.25f * i, 0.15f * (i + 1)), 0.75f, 1.3f);
                _strands[i] = strand;
                _strandPhase[i] = i * Mathf.PI * 2f / n;
            }
        }

        // Signature ribbons drawn with real art (CC0, see LICENSES.md): flame tongues, electric arcs, speed streaks
        if (look.Fx == TrailFx.Embers)
        {
            Ribbon(_fxRoot, "FlameRibbon", w * 2.4f, t * 1.1f, new Color(1f, 0.8f, 0.4f, 0.95f), new Color(1f, 0.22f, 0.04f, 0f), FxArt.FlameRibbon, -1,
                   FxArt.NoiseTurbulence, new Vector4(1.3f, 1f, -2.2f, 0.35f), 0.55f, 1.4f);
            Ribbon(_fxRoot, "FlameCore", w * 1.1f, t * 0.7f, new Color(1f, 0.95f, 0.75f, 0.9f), new Color(1f, 0.5f, 0.1f, 0f), FxArt.FlameRibbon, 0,
                   FxArt.NoiseTurbulence, new Vector4(1.6f, 1f, -3f, -0.25f), 0.4f, 1.3f);
        }
        if (look.Fx == TrailFx.Electric)
        {
            Color arc = WithAlpha(Color.Lerp(body, Color.white, 0.55f), 1f);
            _boltMaterials = new[] { BoltTexture(FxArt.BoltRibbonA), BoltTexture(FxArt.BoltRibbonB), BoltTexture(FxArt.BoltRibbonC) };
            _boltRibbon = Ribbon(_fxRoot, "BoltRibbon", w * 2.2f, t * 0.9f, arc, WithAlpha(body, 0f), FxArt.BoltRibbonA, 0, null, Vector4.zero, 0f, 1.6f);
            _boltRibbon.textureMode = LineTextureMode.Tile;
            _boltRibbon.textureScale = new Vector2(0.8f, 1f);   // one 4:1 arc strip every ~1.25 units
            _boltRibbon.sharedMaterial = _boltMaterials[0];
        }
        if (look.Fx == TrailFx.Speed)
            Ribbon(_fxRoot, "SpeedRibbon", w * 1.8f, t * 1.1f, WithAlpha(Color.Lerp(body, Color.white, 0.5f), 0.9f), WithAlpha(body, 0f), TrailArt.SoftRibbon, 0,
                   FxArt.NoiseStreak, new Vector4(2.5f, 1.4f, -4f, 0f), 0.95f, 1.5f);

        // Head: white-hot nucleus inside a coloured glow, a slowly turning halo and a lens flare (all additive).
        _headGlow = HeadSprite("HeadGlow", FxArt.GlowSprite, WithAlpha(look.Core, 0.85f), look.CoreSize * 2.2f, 4);
        _halo = HeadSprite("Halo", FxArt.HaloSprite, WithAlpha(Color.Lerp(look.Core, Color.white, 0.3f), 0.4f), look.CoreSize * 1.9f, 5);
        _nucleus = HeadSprite("Nucleus", FxArt.GlowSprite, WithAlpha(Color.Lerp(look.Core, Color.white, 0.8f), 1f), look.CoreSize * 0.75f, 7);
        _lensStar = HeadSprite("LensFlare", FxArt.FlareSprite, WithAlpha(Color.Lerp(look.Core, Color.white, 0.7f), 0.95f), look.CoreSize * 4.2f, 6);

        if (look.Fx == TrailFx.Void)
        {
            _voidCore = PickupArt.Layer(_fxRoot, "VoidCore", PickupArt.Disc, new Color(0.02f, 0f, 0.06f, 0.95f), 0.9f, 8);
            _twirlA = HeadSprite("TwirlA", FxArt.TwirlSpriteA, WithAlpha(look.ParticleA, 0.9f), 1.7f, 9).transform;
            _twirlB = HeadSprite("TwirlB", FxArt.TwirlSpriteB, WithAlpha(Color.white, 0.7f), 1.35f, 9).transform;
            _nucleus.enabled = false;   // the void swallows its own light
        }
        if (look.Fx == TrailFx.Electric)
        {
            _sparkA = HeadSprite("SparkA", FxArt.SparkSpriteA, WithAlpha(Color.Lerp(body, Color.white, 0.5f), 1f), 1.6f, 8);
            _sparkB = HeadSprite("SparkB", FxArt.SparkSpriteB, WithAlpha(Color.white, 0.9f), 1.4f, 8);
        }

        // Particle tail: a glowing wake for every trail, then the trail's own signature.
        float wakeLife = look.Fx == TrailFx.Speed ? 0.7f : look.Fx == TrailFx.Aurora || look.Fx == TrailFx.Void ? 0.8f : 0.55f;
        _wake = Wake(body, tail, look.CoreSize, wakeLife);
        switch (look.Fx)
        {
            case TrailFx.None:
                Glitter("Sparkles", FxArt.Star, WithAlpha(Color.Lerp(body, Color.white, 0.6f), 1f), WithAlpha(body, 1f), 0.08f, 0.16f, 6f, 4f, 0f);
                break;
            case TrailFx.Confetti:
                Glitter("Glitter", FxArt.CrossStar, look.SparkleA, look.SparkleB, 0.14f, 0.3f, 10f, 8f, 0.05f);
                ConfettiDots();
                break;
            case TrailFx.Twinkle:
                Glitter("Stars", FxArt.CrossStar, look.SparkleA, look.SparkleB, 0.25f, 0.5f, 6f, 5f, 0f);
                Glitter("BigStars", FxArt.RayStar, Color.white, look.SparkleB, 0.35f, 0.6f, 1.5f, 1.2f, 0f);
                Dust(WithAlpha(look.SparkleB, 0.9f), 14f);
                break;
            case TrailFx.Speed:
                SpeedLines(body);
                Dust(WithAlpha(Color.Lerp(body, Color.white, 0.6f), 0.9f), 12f);
                break;
            case TrailFx.Embers:
                FireCore(FxArt.FireBall, 0.45f, 0.75f, 34f, 14f);
                FireCore(FxArt.Flame, 0.35f, 0.6f, 20f, 9f);
                FireCore(FxArt.SmokyFlameA, 0.45f, 0.85f, 9f, 4f);
                FireCore(FxArt.SmokyFlameB, 0.45f, 0.85f, 9f, 4f);
                Embers();
                SmokeTrail(FxArt.Smoke, new Color(0.22f, 0.15f, 0.12f, 0.45f));
                break;
            case TrailFx.Aurora:
                Motes(look.ParticleA, look.ParticleB);
                Glitter("Sparkles", FxArt.Magic, look.ParticleA, look.ParticleB, 0.15f, 0.3f, 4f, 4f, 0f);
                break;
            case TrailFx.Electric:
                Crackle(FxArt.CrackleA, body);
                Crackle(FxArt.CrackleB, body);
                Zaps(body);
                break;
            case TrailFx.Glint:
                Glitter("GoldDust", FxArt.CrossStar, look.SparkleA, look.SparkleB, 0.1f, 0.22f, 14f, 12f, 0.35f);
                Glitter("Glints", FxArt.RayStar, Color.white, look.SparkleB, 0.3f, 0.55f, 1.5f, 1.5f, 0f);
                Dust(WithAlpha(look.SparkleB, 1f), 16f);
                break;
            case TrailFx.Void:
                VoidSwirl(look.ParticleA);
                SmokeTrail(FxArt.DarkSmoke, new Color(0.12f, 0.03f, 0.25f, 0.6f));
                Glitter("Sparks", FxArt.Star, look.SparkleA, look.SparkleB, 0.08f, 0.16f, 6f, 5f, 0f);
                break;
            case TrailFx.Prism:
                Glitter("Glitter", FxArt.CrossStar, Color.white, Color.white, 0.15f, 0.32f, 10f, 8f, 0.05f, true);
                ConfettiDots();
                break;
        }
        foreach (ParticleSystem ps in _effects) ps.Play();
    }

    private Transform _twirlA, _twirlB;
    private SpriteRenderer _halo, _sparkA, _sparkB, _nucleus;
    private ParticleSystem _wake;
    private TrailRenderer _boltRibbon;
    private Material[] _boltMaterials;
    private float _sparkTimer;
    private bool _bright;

    /// <summary>The noise that flows along a trail's body ribbon (tiling xy, scroll per second zw; negative x flows head to tail).</summary>
    private struct Flow
    {
        public Texture2D Noise;
        public Vector4 ST;
        public float Amount;
        public Flow(Texture2D noise, Vector4 st, float amount) { Noise = noise; ST = st; Amount = amount; }
    }

    private static Flow FlowFor(TrailFx fx)
    {
        switch (fx)
        {
            case TrailFx.Embers:   return new Flow(FxArt.NoiseTurbulence, new Vector4(1.4f, 1f, -2.4f, 0.3f), 0.6f);
            case TrailFx.Electric: return new Flow(FxArt.NoiseStreak, new Vector4(2.2f, 1.2f, -3.2f, 0.5f), 0.7f);
            case TrailFx.Speed:    return new Flow(FxArt.NoiseStreak, new Vector4(2.5f, 1f, -4f, 0f), 0.75f);
            case TrailFx.Aurora:   return new Flow(FxArt.NoiseFlow, new Vector4(1.2f, 1f, -0.8f, 0.25f), 0.6f);
            case TrailFx.Void:     return new Flow(FxArt.NoiseTurbulence, new Vector4(1.2f, 1f, -1.2f, 0.4f), 0.65f);
            case TrailFx.Prism:    return new Flow(FxArt.NoiseStreak, new Vector4(1.6f, 1f, -1.6f, 0f), 0.5f);
            case TrailFx.Glint:    return new Flow(FxArt.NoiseFlow, new Vector4(1.5f, 1f, -1.4f, 0f), 0.45f);
            case TrailFx.Twinkle:  return new Flow(FxArt.NoisePerlin, new Vector4(1.5f, 1f, -1f, 0.2f), 0.4f);
            case TrailFx.Confetti: return new Flow(FxArt.NoiseStreak, new Vector4(1.5f, 1f, -1.5f, 0f), 0.45f);
            default:               return new Flow(FxArt.NoiseStreak, new Vector4(1.3f, 1f, -1.3f, 0f), 0.4f);
        }
    }

    private Material BoltTexture(Texture2D arc)
    {
        return FxMaterials.Ribbon(arc, FxArt.NoisePerlin, new Vector4(0.5f, 1f, -0.6f, 0f), 0.35f, _bright ? 1f : 1.6f, !_bright);
    }

    /// <summary>A head sprite, additive on dark levels so it glows instead of painting a flat disc.</summary>
    private SpriteRenderer HeadSprite(string name, Sprite sprite, Color color, float scale, int order)
    {
        SpriteRenderer r = PickupArt.Layer(_fxRoot, name, sprite, color, scale, order);
        if (!_bright && sprite != null)
        {
            Material m = FxMaterials.Additive(sprite.texture);
            if (m != null) r.sharedMaterial = m;
        }
        return r;
    }

    /// <summary>
    /// The comet prefabs' own emitters (old low-res sprites, 75 particles per unit at size 4)
    /// buried every trail in a blocky cloud. They're kept for Player.Play() but never shown.
    /// </summary>
    private void HideOwnParticles()
    {
        _own = GetComponents<ParticleSystem>();
        foreach (ParticleSystem ps in _own)
        {
            ParticleSystem.EmissionModule em = ps.emission;
            em.enabled = false;
            ps.Clear();
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r != null) r.enabled = false;
        }
    }

    // =====================================================================
    // Particle pieces (all world-space, so they stay behind as the comet moves)
    // =====================================================================

    private TrailRenderer Ribbon(Transform parent, string name, float width, float time, Color head, Color tail, Texture texture, int order,
                                 Texture2D noise, Vector4 noiseST, float noiseAmount, float boost)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var r = go.AddComponent<TrailRenderer>();
        r.time = time;
        r.minVertexDistance = 0.015f;
        r.widthMultiplier = width;
        // Full width at the head, a quick ease, then a long smooth taper to a point.
        r.widthCurve = new AnimationCurve(new Keyframe(0f, 0.9f, 0f, 0f), new Keyframe(0.06f, 1f, 0f, 0f),
                                          new Keyframe(0.45f, 0.55f, -1.1f, -1.1f), new Keyframe(1f, 0f, -0.6f, 0f));
        r.colorGradient = Gradient(head, tail);
        r.textureMode = LineTextureMode.Stretch;
        r.numCapVertices = 6;
        r.numCornerVertices = 3;
        r.alignment = LineAlignment.View;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        // Bright levels: normal blending at full strength (no brightness boost, which would just saturate).
        r.sharedMaterial = FxMaterials.Ribbon(texture, noise, noiseST, noiseAmount, _bright ? 1f : boost, !_bright);
        r.sortingOrder = order;
        _ribbons.Add(r);
        return r;
    }

    private ParticleSystem NewSystem(string name, Texture texture, int order, bool additive = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(_fxRoot, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.startSpeed = 0f;
        main.maxParticles = 220;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = additive && !_bright ? FxMaterials.Additive(texture) : FxMaterials.Alpha(texture);
        renderer.sortingOrder = order;
        _effects.Add(ps);
        return ps;
    }

    private ParticleSystem Emitter(string name, Texture texture, int order, bool additive, float lifeMin, float lifeMax, float sizeMin, float sizeMax,
                                   Color a, Color b, float perSecond, float perUnit, float radius)
    {
        ParticleSystem ps = NewSystem(name, texture, order, additive);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = perSecond;
        em.rateOverDistance = perUnit;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        return ps;
    }

    /// <summary>Soft glowing blobs laid down behind the head: the body of the particle tail.</summary>
    private ParticleSystem Wake(Color body, Color tail, float coreSize, float life)
    {
        // Kept faint and sparse: additive blobs stack up fast, and a dense wake reads as a solid white
        // column (white-headed trails like Void). Coloured from the tail end so it never bleaches out.
        Color tint = Color.Lerp(body, tail, 0.55f);
        ParticleSystem ps = Emitter("Wake", FxArt.SoftDot, -1, true, life * 0.5f, life * 0.8f, 0.14f * coreSize, 0.26f * coreSize,
                                    WithAlpha(tint, 0.3f), WithAlpha(tail, 0.2f), 14f, 6f, 0.06f);
        SizeCurve(ps, new Keyframe(0f, 1f), new Keyframe(0.4f, 0.7f), new Keyframe(1f, 0f));
        ColorCurve(ps, null, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.5f, 0.45f), new GradientAlphaKey(0f, 1f) });
        Noise(ps, 0.15f, 1.5f);
        return ps;
    }

    /// <summary>Twinkling stars or sparkles shed along the tail; gravity &gt; 0 makes them fall like glitter.</summary>
    private ParticleSystem Glitter(string name, Texture2D texture, Color a, Color b, float sizeMin, float sizeMax, float perSecond, float perUnit, float gravity, bool rainbow = false)
    {
        ParticleSystem ps = Emitter(name, texture, 6, true, 0.45f, 0.9f, sizeMin, sizeMax, a, b, perSecond, perUnit, 0.16f);
        ParticleSystem.MainModule main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.6f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        main.gravityModifier = gravity;
        if (rainbow) main.startColor = new ParticleSystem.MinMaxGradient(RainbowGradient()) { mode = ParticleSystemGradientMode.RandomColor };
        Twinkle(ps);
        ColorCurve(ps, null, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        Noise(ps, 0.3f, 1.2f);
        return ps;
    }

    /// <summary>Tiny bright specks that hang in the air a little longer than the tail.</summary>
    private ParticleSystem Dust(Color c, float perUnit)
    {
        ParticleSystem ps = Emitter("Dust", FxArt.SoftDot, 5, true, 0.6f, 1.2f, 0.03f, 0.06f, c, WithAlpha(Color.white, c.a), 6f, perUnit, 0.22f);
        ParticleSystem.MainModule main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
        ColorCurve(ps, null, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
        Noise(ps, 0.4f, 2f);
        return ps;
    }

    private ParticleSystem ConfettiDots()
    {
        ParticleSystem ps = Emitter("ConfettiDots", FxArt.SoftDot, 5, true, 0.5f, 0.9f, 0.05f, 0.1f, Color.white, Color.white, 6f, 10f, 0.12f);
        ParticleSystem.MainModule main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
        main.startColor = new ParticleSystem.MinMaxGradient(RainbowGradient()) { mode = ParticleSystemGradientMode.RandomColor };
        main.gravityModifier = 0.2f;
        ColorCurve(ps, null, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
        SizeCurve(ps, new Keyframe(0f, 1f), new Keyframe(1f, 0.3f));
        return ps;
    }

    /// <summary>One layer of the fire: rotating flame sprites that cool from white-yellow to deep red as they fall behind.</summary>
    private ParticleSystem FireCore(Texture2D texture, float sizeMin, float sizeMax, float perSecond, float perUnit)
    {
        ParticleSystem ps = Emitter("Fire", texture, 3, true, 0.25f, 0.5f, sizeMin, sizeMax, Color.white, Color.white, perSecond, perUnit, 0.07f);
        ParticleSystem.MainModule main = ps.main;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
        main.gravityModifier = -0.2f;
        SizeCurve(ps, new Keyframe(0f, 0.55f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.25f));
        ColorCurve(ps,
            new[] { new GradientColorKey(new Color(1f, 0.95f, 0.8f), 0f), new GradientColorKey(new Color(1f, 0.62f, 0.18f), 0.25f),
                    new GradientColorKey(new Color(0.9f, 0.22f, 0.04f), 0.6f), new GradientColorKey(new Color(0.35f, 0.05f, 0.02f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.08f), new GradientAlphaKey(0.55f, 0.6f), new GradientAlphaKey(0f, 1f) });
        Spin(ps, 2.5f);
        return ps;
    }

    private ParticleSystem Embers()
    {
        ParticleSystem ps = Emitter("Embers", FxArt.SoftDot, 5, true, 0.5f, 1.1f, 0.03f, 0.07f, new Color(1f, 0.9f, 0.5f), new Color(1f, 0.45f, 0.08f), 12f, 14f, 0.18f);
        ParticleSystem.MainModule main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
        main.gravityModifier = -0.3f;   // embers rise
        Noise(ps, 0.8f, 2f);
        Stretch(ps, 0.06f, 1.2f);
        ColorCurve(ps,
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 0.6f), new GradientColorKey(new Color(0.6f, 0.05f, 0f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        return ps;
    }

    private ParticleSystem SmokeTrail(Texture2D texture, Color color)
    {
        ParticleSystem ps = Emitter("Smoke", texture, -4, false, 0.6f, 1.1f, 0.3f, 0.6f, color, color, 3f, 5f, 0.1f);
        ParticleSystem.MainModule main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        SizeCurve(ps, new Keyframe(0f, 0.5f), new Keyframe(1f, 1.6f));
        Spin(ps, 1f);
        ColorCurve(ps, null, Fade(1f).alphaKeys);
        return ps;
    }

    /// <summary>Soft motes that wander off the tail on a slow noise field (Aurora).</summary>
    private ParticleSystem Motes(Color a, Color b)
    {
        ParticleSystem ps = Emitter("Motes", FxArt.SoftDot, 4, true, 0.8f, 1.5f, 0.06f, 0.16f, WithAlpha(a, 0.9f), WithAlpha(b, 0.9f), 10f, 12f, 0.2f);
        Noise(ps, 0.7f, 0.8f);
        ColorCurve(ps, null, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        SizeCurve(ps, new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.2f));
        return ps;
    }

    /// <summary>Electric crackle: lightning sprites that strike for a few frames at random angles.</summary>
    private ParticleSystem Crackle(Texture2D texture, Color body)
    {
        ParticleSystem ps = Emitter("Crackle", texture, 6, true, 0.06f, 0.14f, 0.35f, 0.7f, Color.white, WithAlpha(Color.Lerp(body, Color.white, 0.4f), 1f), 22f, 12f, 0.12f);
        ParticleSystem.MainModule main = ps.main;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        return ps;
    }

    /// <summary>Short bright streaks thrown off the plasma at random.</summary>
    private ParticleSystem Zaps(Color body)
    {
        ParticleSystem ps = Emitter("Zaps", FxArt.SoftDot, 6, true, 0.1f, 0.2f, 0.03f, 0.05f, Color.white, WithAlpha(Color.Lerp(body, Color.white, 0.5f), 1f), 18f, 8f, 0.08f);
        ParticleSystem.MainModule main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        Stretch(ps, 0.05f, 1f);
        return ps;
    }

    /// <summary>Speed streaks: they keep part of the comet's velocity, so they stretch along its path.</summary>
    private ParticleSystem SpeedLines(Color c)
    {
        ParticleSystem ps = Emitter("SpeedLines", FxArt.SoftDot, 4, true, 0.2f, 0.4f, 0.04f, 0.07f, WithAlpha(Color.Lerp(c, Color.white, 0.5f), 0.85f), WithAlpha(c, 0.7f), 0f, 9f, 0.3f);
        ParticleSystem.InheritVelocityModule inherit = ps.inheritVelocity;
        inherit.enabled = true;
        inherit.mode = ParticleSystemInheritVelocityMode.Initial;
        inherit.curveMultiplier = 0.35f;
        Stretch(ps, 0.06f, 3f);
        ColorCurve(ps, null, Fade(1f).alphaKeys);
        return ps;
    }

    private ParticleSystem VoidSwirl(Color c)
    {
        ParticleSystem ps = Emitter("VoidSwirl", FxArt.Star, 7, true, 0.7f, 0.7f, 0.03f, 0.07f, WithAlpha(c, 1f), Color.white, 40f, 0f, 0.9f);
        ParticleSystem.MainModule main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;   // swirls around the moving core
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.radiusThickness = 0f;   // spawn on the rim
        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.orbitalZ = new ParticleSystem.MinMaxCurve(5f);
        vel.radial = new ParticleSystem.MinMaxCurve(-1.2f);
        vel.x = vel.y = vel.z = new ParticleSystem.MinMaxCurve(0f);
        ColorCurve(ps, null, Fade(1f).alphaKeys);
        return ps;
    }

    // ---- Module helpers --------------------------------------------------------------------

    private static void SizeCurve(ParticleSystem ps, params Keyframe[] keys)
    {
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(keys));
    }

    /// <summary>Colour over lifetime (multiplies the start colour); null colours = white.</summary>
    private static void ColorCurve(ParticleSystem ps, GradientColorKey[] colors, GradientAlphaKey[] alphas)
    {
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(colors ?? new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alphas);
        col.color = new ParticleSystem.MinMaxGradient(g);
    }

    private static void Noise(ParticleSystem ps, float strength, float frequency)
    {
        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = strength;
        noise.frequency = frequency;
        noise.scrollSpeed = 0.8f;
    }

    private static void Spin(ParticleSystem ps, float speed)
    {
        ParticleSystem.RotationOverLifetimeModule spin = ps.rotationOverLifetime;
        spin.enabled = true;
        spin.z = new ParticleSystem.MinMaxCurve(-speed, speed);
    }

    private static void Stretch(ParticleSystem ps, float velocityScale, float lengthScale)
    {
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = velocityScale;
        r.lengthScale = lengthScale;
    }

    private static Gradient RainbowGradient()
    {
        var hues = new Gradient();
        hues.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.3f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0.33f),
                             new GradientColorKey(new Color(0.3f, 0.9f, 1f), 0.66f), new GradientColorKey(new Color(0.6f, 1f, 0.4f), 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return hues;
    }

    // =====================================================================
    // Animate
    // =====================================================================

    private void Update()
    {
        if (_look == null) return;
        float t = Time.time;

        // Head flare: breathing glow, turning lens star; Fire flickers.
        if (_headGlow != null)
        {
            float flicker = _look.Fx == TrailFx.Embers ? 0.85f + 0.3f * Mathf.PerlinNoise(t * 9f, 0.3f) : 1f + 0.06f * Mathf.Sin(t * 5f);
            _headGlow.transform.localScale = Vector3.one * _look.CoreSize * 2.2f * flicker;
        }
        if (_lensStar != null)
        {
            _lensStar.transform.localRotation = Quaternion.Euler(0f, 0f, 8f * Mathf.Sin(t * 0.7f));
            float twinkle = 0.85f + 0.15f * Mathf.Sin(t * 7f);
            _lensStar.transform.localScale = Vector3.one * _look.CoreSize * 4.2f * twinkle;
        }
        if (_halo != null)
        {
            _halo.transform.localRotation = Quaternion.Euler(0f, 0f, -t * 40f);
            float breathe = 1f + 0.08f * Mathf.Sin(t * 3f);
            _halo.transform.localScale = Vector3.one * _look.CoreSize * 1.9f * breathe;
        }
        if (_twirlA != null)
        {
            _twirlA.localRotation = Quaternion.Euler(0f, 0f, t * 240f);
            _twirlB.localRotation = Quaternion.Euler(0f, 0f, -t * 330f);
        }

        // Aurora / Prism strands wave side to side.
        if (_strands != null)
            for (int i = 0; i < _strands.Length; i++)
            {
                float amp = _look.Fx == TrailFx.Prism ? 0.22f : 0.35f;
                _strands[i].localPosition = new Vector3(Mathf.Sin(t * 6f + _strandPhase[i]) * amp, Mathf.Cos(t * 4.5f + _strandPhase[i]) * amp * 0.5f, 0f);
            }

        // Plasma: the sparks re-strike at random angles and the bolt ribbon swaps texture every 60 ms.
        if (_sparkA != null)
        {
            _sparkTimer -= Time.deltaTime;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.06f;
                _sparkA.enabled = _visible && Random.value < 0.8f;
                _sparkB.enabled = _visible && Random.value < 0.6f;
                _sparkA.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                _sparkB.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                if (_boltRibbon != null && _boltMaterials != null) _boltRibbon.sharedMaterial = _boltMaterials[Random.Range(0, _boltMaterials.Length)];
            }
        }

        // Gold rush: a glint flashes on the lens star now and then.
        if (_look.Fx == TrailFx.Glint && _lensStar != null)
        {
            _glintTimer -= Time.deltaTime;
            if (_glintTimer <= 0f) _glintTimer = Random.Range(0.5f, 1.1f);
            float flash = Mathf.Clamp01(1f - _glintTimer / 0.15f);
            _lensStar.transform.localScale *= 1f + 1.2f * flash;
        }

        if (_look.Rainbow) RainbowTick(t);
    }

    private void RainbowTick(float t)
    {
        float h = Mathf.Repeat(t * 0.25f, 1f);
        Color head = Color.HSVToRGB(h, 0.75f, 1f);
        Color tail = Color.HSVToRGB(Mathf.Repeat(h + 0.35f, 1f), 0.9f, 1f);
        if (_ribbons.Count >= 2)
        {
            _ribbons[0].colorGradient = Gradient(WithAlpha(head, 0.35f), WithAlpha(tail, 0f));
            _ribbons[1].colorGradient = Gradient(WithAlpha(head, 0.9f), WithAlpha(tail, 0f));
        }
        if (_headGlow != null) _headGlow.color = WithAlpha(head, 0.8f);
        if (_nucleus != null) _nucleus.color = WithAlpha(Color.Lerp(head, Color.white, 0.75f), 1f);
        if (_wake != null)
        {
            ParticleSystem.MainModule main = _wake.main;
            main.startColor = new ParticleSystem.MinMaxGradient(WithAlpha(head, 0.7f), WithAlpha(Color.HSVToRGB(Mathf.Repeat(h + 0.5f, 1f), 0.8f, 1f), 0.5f));
        }
    }

    // =====================================================================
    // Visibility (the menu hides the comet by scaling it to zero)
    // =====================================================================

    public void SetVisible(bool visible)
    {
        if (visible == _visible) return;
        _visible = visible;
        foreach (TrailRenderer r in _ribbons)
        {
            if (r == null) continue;
            r.emitting = visible;
            if (!visible) r.Clear();
            r.enabled = visible;
        }
        foreach (ParticleSystem ps in _effects)
        {
            if (ps == null) continue;
            ParticleSystem.EmissionModule e = ps.emission;
            e.enabled = visible;
            if (!visible) ps.Clear();
        }
    }

    /// <summary>Clears the ribbons, e.g. after the comet jumps.</summary>
    public void ClearRibbon()
    {
        foreach (TrailRenderer r in _ribbons) if (r != null) r.Clear();
    }

    // =====================================================================
    // Helpers
    // =====================================================================

    /// <summary>On bright levels (Iceland) pale trails vanish into the snow, so colours are deepened toward ink blue.</summary>
    private static TrailLook ForBackground(TrailLook look)
    {
        if (!HalleyTheme.IsBrightLevel) return look;
        Color ink = new Color(0.10f, 0.20f, 0.55f, 1f);
        return new TrailLook
        {
            Name = look.Name, Price = look.Price, BaseIndex = look.BaseIndex, Rainbow = look.Rainbow, Fx = look.Fx, Ability = look.Ability,
            Recolor = true,
            ParticleA = Deepen(look.Recolor ? look.ParticleA : look.TrailHead, ink, 0.55f, 1f),
            ParticleB = Deepen(look.Recolor ? look.ParticleB : look.TrailTail, ink, 0.7f, 1f),
            TrailHead = Deepen(look.TrailHead, ink, 0.55f, look.TrailHead.a),
            TrailTail = Deepen(look.TrailTail, ink, 0.7f, 0f),
            TrailWidth = look.TrailWidth, TrailTime = look.TrailTime,
            Core = Deepen(look.Core, ink, 0.5f, 0.85f), CoreSize = look.CoreSize,
            Sparkles = look.Sparkles,
            SparkleA = Deepen(look.SparkleA, ink, 0.5f, 1f), SparkleB = Deepen(look.SparkleB, ink, 0.6f, 1f),
        };
    }

    private static void Twinkle(ParticleSystem ps)
    {
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.2f), new Keyframe(0.15f, 1f), new Keyframe(0.35f, 0.55f), new Keyframe(0.55f, 0.95f), new Keyframe(1f, 0f)));
        ParticleSystem.RotationOverLifetimeModule spin = ps.rotationOverLifetime;
        spin.enabled = true;
        spin.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
    }

    private static Gradient Fade(float start)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(start, 0.12f), new GradientAlphaKey(start * 0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    private static Gradient Gradient(Color head, Color tail)
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(head, 0f), new GradientColorKey(Color.Lerp(head, tail, 0.5f), 0.45f), new GradientColorKey(tail, 1f) },
            new[] { new GradientAlphaKey(head.a, 0f), new GradientAlphaKey(head.a * 0.6f, 0.45f), new GradientAlphaKey(tail.a, 1f) });
        return g;
    }

    private static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    private static Color Deepen(Color c, Color ink, float amount, float alpha)
    {
        Color d = Color.Lerp(c, ink, amount);
        d.a = alpha;
        return d;
    }
}

/// <summary>Soft-edged ribbon textures (u along the trail, v across it), drawn once.</summary>
public static class TrailArt
{
    private static Texture2D _soft, _body, _core;

    /// <summary>Wide Gaussian falloff, for the outer glow.</summary>
    public static Texture2D SoftRibbon { get { return _soft != null ? _soft : (_soft = Make("TrailSoft", 0.30f, 0f, 0f)); } }
    /// <summary>Solid middle with soft edges and a faint bright centre.</summary>
    public static Texture2D BodyRibbon { get { return _body != null ? _body : (_body = Make("TrailBody", 0.20f, 0.06f, 0.35f)); } }
    /// <summary>Thin bright line.</summary>
    public static Texture2D CoreRibbon { get { return _core != null ? _core : (_core = Make("TrailCore", 0.10f, 0.035f, 1f)); } }

    private static Texture2D Make(string name, float sigma, float coreSigma, float core)
    {
        const int w = 8, h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h - 0.5f;
            float a = Mathf.Exp(-v * v / (2f * sigma * sigma));
            if (coreSigma > 0f) a = Mathf.Max(a, core * Mathf.Exp(-v * v / (2f * coreSigma * coreSigma)));
            a = Mathf.Clamp01(a) * Mathf.Clamp01((0.5f - Mathf.Abs(v)) * 12f);   // fully clear at the very edge
            for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }
}
