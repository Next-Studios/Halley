using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns a comet prefab into a finished trail (<see cref="TrailLook"/>):
///   - three ribbons with soft-edged textures, additive: a wide glow, the
///     coloured body and a thin white-hot core
///   - a head flare (glow + slowly turning lens star)
///   - twinkling, drifting sparkles
///   - a signature effect per trail (embers, electric arcs, void swirl, ...)
///   - the prefab's own particles, softened so they support the look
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
    private LineRenderer[] _arcs;
    private float _arcTimer, _glintTimer;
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
        look = ForBackground(look);
        _look = look;
        if (_fxRoot != null) Destroy(_fxRoot.gameObject);
        _ribbons.Clear();
        _effects.Clear();

        _fxRoot = new GameObject("TrailFx").transform;
        _fxRoot.SetParent(transform, false);
        // Children are authored for the comet's usual 0.5 scale; ribbons and particles are world-space anyway.

        SoftenOwnParticles(look);

        Color body = look.TrailHead;
        Color tail = look.TrailTail;
        Color glow = WithAlpha(Color.Lerp(body, tail, 0.3f), 0.35f);
        Color hot = WithAlpha(Color.Lerp(body, Color.white, 0.65f), 0.95f);

        // Ribbons: glow (wide, long), body, core (thin, white-hot, short)
        float w = look.TrailWidth;
        float t = look.TrailTime;
        if (look.Fx == TrailFx.Speed) { t *= 1.8f; w *= 0.75f; }
        Ribbon(_fxRoot, "Glow", w * 2.8f, t * 1.25f, glow, WithAlpha(tail, 0f), TrailArt.SoftRibbon, -3);
        Ribbon(_fxRoot, "Body", w, t, body, tail, TrailArt.BodyRibbon, -2);
        Ribbon(_fxRoot, "Core", w * 0.32f, t * 0.6f, hot, WithAlpha(body, 0f), TrailArt.CoreRibbon, -1);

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
                Ribbon(strand, "Ribbon", w * 0.45f, t * 1.4f, WithAlpha(c, 0.75f), WithAlpha(c, 0f), TrailArt.BodyRibbon, -2);
                _strands[i] = strand;
                _strandPhase[i] = i * Mathf.PI * 2f / n;
            }
        }

        // Head flare
        _headGlow = PickupArt.Layer(_fxRoot, "HeadGlow", PickupArt.Glow, WithAlpha(look.Core, 0.85f), look.CoreSize * 2.4f, 4);
        _lensStar = PickupArt.Layer(_fxRoot, "LensStar", PickupArt.Sparkle, WithAlpha(Color.Lerp(look.Core, Color.white, 0.6f), 0.7f), look.CoreSize * 2.2f, 5);

        if (look.Fx == TrailFx.Void)
        {
            _voidCore = PickupArt.Layer(_fxRoot, "VoidCore", PickupArt.Disc, new Color(0.02f, 0f, 0.06f, 0.95f), 0.9f, 6);
            PickupArt.Layer(_fxRoot, "VoidRim", PickupArt.Bubble, WithAlpha(look.ParticleA, 0.9f), 1.25f, 7);
        }

        // Sparkles
        if (look.Sparkles)
            _effects.Add(Sparkles(look.SparkleA, look.SparkleB, look.Fx == TrailFx.Twinkle ? 1.8f : 1f, look.Fx == TrailFx.Twinkle ? 0.7f : 1f));

        // Signature effect
        switch (look.Fx)
        {
            case TrailFx.Embers: _effects.Add(Embers()); break;
            case TrailFx.Confetti: case TrailFx.Prism: _effects.Add(Confetti()); break;
            case TrailFx.Speed: _effects.Add(SpeedLines(body)); break;
            case TrailFx.Void: _effects.Add(VoidSwirl(look.ParticleA)); break;
            case TrailFx.Electric: BuildArcs(Color.Lerp(body, Color.white, 0.5f)); break;
        }
    }

    private void SoftenOwnParticles(TrailLook look)
    {
        _own = GetComponents<ParticleSystem>();
        foreach (ParticleSystem ps in _own)
        {
            ParticleSystem.MainModule main = ps.main;
            if (look.Recolor) main.startColor = new ParticleSystem.MinMaxGradient(look.ParticleA, look.ParticleB);
            main.startSizeMultiplier *= 0.7f;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTimeMultiplier *= 0.6f;
            em.rateOverDistanceMultiplier *= 0.6f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Fade(0.85f));
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)));
        }
    }

    // =====================================================================
    // Pieces
    // =====================================================================

    private void Ribbon(Transform parent, string name, float width, float time, Color head, Color tail, Texture texture, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var r = go.AddComponent<TrailRenderer>();
        r.time = time;
        r.minVertexDistance = 0.015f;
        r.widthMultiplier = width;
        r.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.25f, 0.85f), new Keyframe(1f, 0f));
        r.colorGradient = Gradient(head, tail);
        r.textureMode = LineTextureMode.Stretch;
        r.numCapVertices = 6;
        r.numCornerVertices = 3;
        r.alignment = LineAlignment.View;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sharedMaterial = FxMaterials.Additive(texture);
        r.sortingOrder = order;
        _ribbons.Add(r);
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
        main.maxParticles = 160;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = additive ? FxMaterials.Additive(texture) : FxMaterials.Alpha(texture);
        renderer.sortingOrder = order;
        return ps;
    }

    private ParticleSystem Sparkles(Color a, Color b, float sizeScale, float rateScale)
    {
        ParticleSystem ps = NewSystem("Sparkles", PickupArt.Sparkle.texture, 6);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f * sizeScale, 0.18f * sizeScale);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 5f * rateScale;
        em.rateOverDistance = 10f * rateScale;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.14f;
        Twinkle(ps);
        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 1.2f;
        noise.scrollSpeed = 0.6f;
        ps.Play();
        return ps;
    }

    private ParticleSystem Embers()
    {
        ParticleSystem ps = NewSystem("Embers", PickupArt.Disc.texture, 5);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.11f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.35f, 0.05f));
        main.gravityModifier = -0.25f;   // embers rise
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 10f;
        em.rateOverDistance = 14f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.18f;
        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.8f;
        noise.frequency = 2f;
        noise.scrollSpeed = 1.5f;
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 0.6f), new GradientColorKey(new Color(0.6f, 0.05f, 0f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);
        ps.Play();
        return ps;
    }

    private ParticleSystem Confetti()
    {
        ParticleSystem ps = NewSystem("Confetti", null, 5, false);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.3f);
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
        main.startSizeY = new ParticleSystem.MinMaxCurve(0.025f, 0.045f);
        main.startSizeZ = 1f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        var hues = new Gradient();
        hues.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.3f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0.33f),
                             new GradientColorKey(new Color(0.3f, 0.9f, 1f), 0.66f), new GradientColorKey(new Color(0.6f, 1f, 0.4f), 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(hues) { mode = ParticleSystemGradientMode.RandomColor };
        main.gravityModifier = 0.15f;
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 4f;
        em.rateOverDistance = 9f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.12f;
        ParticleSystem.RotationOverLifetimeModule spin = ps.rotationOverLifetime;
        spin.enabled = true;
        spin.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Fade(1f));
        ps.Play();
        return ps;
    }

    private ParticleSystem SpeedLines(Color c)
    {
        ParticleSystem ps = NewSystem("SpeedLines", PickupArt.Disc.texture, 4);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.35f);
        main.startSpeed = 0.01f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.05f);
        main.startColor = WithAlpha(Color.Lerp(c, Color.white, 0.5f), 0.8f);
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        em.rateOverDistance = 7f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.35f;
        ParticleSystem.InheritVelocityModule inherit = ps.inheritVelocity;
        inherit.enabled = true;
        inherit.mode = ParticleSystemInheritVelocityMode.Initial;
        inherit.curveMultiplier = -0.25f;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.08f;
        renderer.lengthScale = 4f;
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Fade(1f));
        ps.Play();
        return ps;
    }

    private ParticleSystem VoidSwirl(Color c)
    {
        ParticleSystem ps = NewSystem("VoidSwirl", PickupArt.Disc.texture, 5);
        ParticleSystem.MainModule main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;   // swirls around the moving core
        main.startLifetime = 0.7f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.startColor = new ParticleSystem.MinMaxGradient(WithAlpha(c, 1f), Color.white);
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 40f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.9f;
        shape.radiusThickness = 0f;   // spawn on the rim
        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.orbitalZ = new ParticleSystem.MinMaxCurve(5f);
        vel.radial = new ParticleSystem.MinMaxCurve(-1.2f);
        vel.x = vel.y = vel.z = new ParticleSystem.MinMaxCurve(0f);
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Fade(1f));
        ps.Play();
        return ps;
    }

    private void BuildArcs(Color c)
    {
        _arcs = new LineRenderer[2];
        for (int i = 0; i < _arcs.Length; i++)
        {
            var go = new GameObject("Arc" + i);
            go.transform.SetParent(_fxRoot, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 9;
            line.widthMultiplier = 0.035f;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.2f));
            line.startColor = WithAlpha(c, 1f);
            line.endColor = WithAlpha(Color.white, 0.9f);
            line.numCapVertices = 2;
            line.alignment = LineAlignment.View;
            line.sharedMaterial = FxMaterials.Additive(TrailArt.CoreRibbon);
            line.sortingOrder = 6;
            _arcs[i] = line;
        }
        JitterArcs();
    }

    private void JitterArcs()
    {
        if (_arcs == null) return;
        foreach (LineRenderer line in _arcs)
        {
            bool on = Random.value < 0.75f;
            line.enabled = on && _visible;
            if (!on) continue;
            float start = Random.value * Mathf.PI * 2f;
            float sweep = Random.Range(1.4f, 2.6f);
            for (int p = 0; p < line.positionCount; p++)
            {
                float k = p / (float)(line.positionCount - 1);
                float a = start + sweep * k;
                float r = 0.55f + Random.Range(-0.18f, 0.18f);
                line.SetPosition(p, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.1f));
            }
        }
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
            _headGlow.transform.localScale = Vector3.one * _look.CoreSize * 2.4f * flicker;
        }
        if (_lensStar != null)
        {
            _lensStar.transform.localRotation = Quaternion.Euler(0f, 0f, t * 25f);
            float twinkle = 0.85f + 0.15f * Mathf.Sin(t * 7f);
            _lensStar.transform.localScale = Vector3.one * _look.CoreSize * 2.2f * twinkle;
        }

        // Aurora / Prism strands wave side to side.
        if (_strands != null)
            for (int i = 0; i < _strands.Length; i++)
            {
                float amp = _look.Fx == TrailFx.Prism ? 0.22f : 0.35f;
                _strands[i].localPosition = new Vector3(Mathf.Sin(t * 6f + _strandPhase[i]) * amp, Mathf.Cos(t * 4.5f + _strandPhase[i]) * amp * 0.5f, 0f);
            }

        // Plasma arcs re-strike every 50 ms.
        if (_arcs != null)
        {
            _arcTimer -= Time.deltaTime;
            if (_arcTimer <= 0f) { _arcTimer = 0.05f; JitterArcs(); }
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
        foreach (ParticleSystem ps in _own)
        {
            if (ps == null) continue;
            ParticleSystem.MainModule main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(head, Color.HSVToRGB(Mathf.Repeat(h + 0.5f, 1f), 0.8f, 1f));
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
        if (_arcs != null) foreach (LineRenderer l in _arcs) if (l != null && !visible) l.enabled = false;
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
