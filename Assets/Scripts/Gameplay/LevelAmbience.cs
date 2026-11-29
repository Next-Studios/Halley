using UnityEngine;

/// <summary>
/// Extra depth on top of each level's original art, tuned per level in its
/// LevelDefinition (Ambience): a tinted vignette, out-of-focus lights that
/// drift past slower than the bars (parallax), and glows on the bars and
/// gap edges (see <see cref="Decorate"/>). Created by GameController.
/// </summary>
public class LevelAmbience : MonoBehaviour
{
    private const float VignetteDepth = 300f;   // camera-local z: in front of the background, behind the bars
    private const float BokehDepth = 350f;

    private ScreenAndCamera _camera;
    private ParticleSystem _bokeh;
    private LevelExtras _extras;

    private static Sprite _vignette;

    public static LevelAmbience Create(Camera camera, LevelDefinition def)
    {
        if (camera == null || def == null) return null;
        var go = new GameObject("LevelAmbience");
        go.transform.SetParent(camera.transform, false);
        var ambience = go.AddComponent<LevelAmbience>();
        ambience.Build(camera, def);
        return ambience;
    }

    private void Build(Camera camera, LevelDefinition def)
    {
        _camera = camera.GetComponent<ScreenAndCamera>();
        float h = camera.orthographicSize * 2f;
        float w = h * camera.aspect;
        Color accent = def.AccentColor;

        // On URP the post-processing vignette (LevelPostFx) is smoother; this sprite one is the Built-in fallback.
        if (def.Vignette > 0f && !LevelPostFx.UrpActive)
        {
            Color edge = Color.Lerp(new Color(0.01f, 0.02f, 0.06f), accent * 0.35f, 0.35f);
            edge.a = def.Vignette * (def.BrightBackground ? 0.8f : 1f);
            SpriteRenderer v = PickupArt.Layer(transform, "Vignette", Vignette, edge, 1f, -4);
            v.transform.localPosition = new Vector3(0f, 0f, VignetteDepth);
            v.transform.localScale = new Vector3(w * 1.06f, h * 1.06f, 1f);
        }

        // Only for levels without designed particles; the designed ones bring their own (World of Color has bokeh rings).
        if (def.Bokeh > 0f && def.Extras == AmbienceStyle.None) _bokeh = CreateBokeh(w, h, accent, def.Bokeh, def.BrightBackground);
        _extras = LevelExtras.Create(transform, def, w, h);
    }

    private ParticleSystem CreateBokeh(float w, float h, Color accent, float amount, bool bright)
    {
        var go = new GameObject("Bokeh");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, h * 0.5f + 1f, BokehDepth);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 5f;
        main.startLifetime = (h + 2f) / 1f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 1.1f);
        Color light = bright ? Color.Lerp(accent, new Color(0.1f, 0.25f, 0.6f), 0.5f) : Color.Lerp(accent, Color.white, 0.35f);
        Color a = light; a.a = bright ? 0.10f : 0.08f;
        Color b = light; b.a = bright ? 0.22f : 0.24f;
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 120;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 2.5f * amount;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(w * 1.1f, 0.1f, 0.1f);

        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        velocity.y = new ParticleSystem.MinMaxCurve(-1f, -1f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.9f), new GradientAlphaKey(0f, 1f) });
        fade.color = new ParticleSystem.MinMaxGradient(g);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Sprites/Default");
        Material bokehMat = bright ? FxMaterials.Alpha(FxArt.SoftDot) : FxMaterials.Additive(FxArt.Bokeh);   // lens-bokeh rings on dark levels
        if (bokehMat != null) renderer.sharedMaterial = bokehMat;
        else if (shader != null) renderer.sharedMaterial = new Material(shader) { mainTexture = PickupArt.Disc.texture };
        renderer.sortingOrder = -6;
        ps.Play();
        return ps;
    }

    private void Update()
    {
        float speed = _camera != null ? _camera.CurrentSpeed : 0f;
        if (_extras != null) _extras.Tick(speed);
        if (_bokeh == null) return;
        // The lights fall at about a third of the bars' speed: they read as far away.
        ParticleSystem.MainModule main = _bokeh.main;
        main.simulationSpeed = 0.25f + 0.35f * speed;
    }

    private static Sprite Vignette
    {
        get
        {
            if (_vignette != null) return _vignette;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    // Rounded-square falloff: stronger in the corners, clear in the middle.
                    float r = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 3f) + Mathf.Pow(Mathf.Abs(v), 3f), 1f / 3f);
                    float t = Mathf.Clamp01((r - 0.55f) / 0.6f);   // 0 inside r=0.55, 1 at r=1.15
                    float a = t * t * (3f - 2f * t);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _vignette = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _vignette;
        }
    }

    // ---- Bars -----------------------------------------------------------------------------

    /// <summary>
    /// Glow behind the bars and bright gap edges so the gaps read at speed.
    /// The generated bars (Deep Space, Neon Hive) have their glow painted in
    /// and no Animator, so they only get the edge highlights.
    /// </summary>
    public static void Decorate(Blocks row, Transform leftBar, Transform rightBar)
    {
        LevelDefinition def = LevelCatalog.Get(HalleyStore.CurrentLevel);
        float strength = def != null ? def.BarGlow : 0.5f;
        if (strength <= 0f) return;

        bool originalArt = row.GetComponentInChildren<Animator>() != null;
        Color tint = row.BackColor;
        if (def != null && def.BrightBackground) tint = Color.Lerp(tint, new Color(0.1f, 0.3f, 0.7f), 0.5f);

        Transform[] bars = { leftBar, rightBar };
        for (int i = 0; i < bars.Length; i++)
        {
            Transform bar = bars[i];
            if (bar == null) continue;
            if (originalArt)
            {
                SpriteRenderer body = PickupArt.Layer(bar, "BarGlow", PickupArt.Glow, WithAlpha(tint, 0.5f * strength), 1f, -2);
                body.transform.localScale = new Vector3(14f, 5f, 1f);
                body.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            }
            // The bar's inner end faces the gap: left bar -> +x, right bar -> -x.
            float inner = bar.localPosition.x < 0f ? 5.45f : -5.45f;
            SpriteRenderer edge = PickupArt.Layer(bar, "GapEdge", PickupArt.Glow, WithAlpha(Color.Lerp(tint, Color.white, 0.55f), 0.85f * strength), 1f, 2);
            edge.transform.localScale = new Vector3(1.4f, 4.2f, 1f);
            edge.transform.localPosition = new Vector3(inner, 0f, -0.1f);
        }
    }

    private static Color WithAlpha(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
}
