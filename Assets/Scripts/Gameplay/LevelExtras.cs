using UnityEngine;

/// <summary>
/// The signature effect of each level (LevelDefinition.Extras), parented to
/// the camera behind the bars:
///   Prism  (World of Color) big colour-shifting light blobs drifting by
///   Embers (Hell)           sparks rising from below, hot glow along the bottom
///   Snow   (Iceland)        layered snowfall with soft out-of-focus flakes in front
///   Stars  (Deep Space)     twinkling stars and the odd shooting star
///   Pulse  (Neon Hive)      bloom and edge glow pulse with the music
/// </summary>
public class LevelExtras
{
    private const float BackDepth = 360f;   // camera-local z: behind the bars, in front of the background
    private const float FrontDepth = 12f;   // in front of the bars (snow foreground)

    private AmbienceStyle _style;
    private ParticleSystem[] _scrolling = new ParticleSystem[0];
    private SpriteRenderer _edgeGlow;
    private Color _edgeColor;
    private readonly float[] _samples = new float[256];
    private float _pulse;

    public static LevelExtras Create(Transform cameraRoot, LevelDefinition def, float w, float h)
    {
        if (def == null || def.Extras == AmbienceStyle.None) return null;
        var extras = new LevelExtras { _style = def.Extras };
        extras.Build(cameraRoot, def, w, h);
        return extras;
    }

    private void Build(Transform root, LevelDefinition def, float w, float h)
    {
        Color accent = def.AccentColor;
        switch (_style)
        {
            case AmbienceStyle.Prism:
            {
                ParticleSystem blobs = Layer(root, "PrismBlobs", PickupArt.Glow.texture, BackDepth, true, -7);
                ParticleSystem.MainModule m = blobs.main;
                m.startLifetime = 9f;
                m.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4f);
                var hues = new Gradient();
                hues.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.35f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.8f, 0.3f), 0.33f),
                                     new GradientColorKey(new Color(0.3f, 0.85f, 1f), 0.66f), new GradientColorKey(new Color(0.55f, 1f, 0.5f), 1f) },
                             new[] { new GradientAlphaKey(0.16f, 0f), new GradientAlphaKey(0.16f, 1f) });
                m.startColor = new ParticleSystem.MinMaxGradient(hues) { mode = ParticleSystemGradientMode.RandomColor };
                SpawnAcross(blobs, w, h, 0.7f);
                Drift(blobs, -0.6f, 0.15f);
                FadeInOut(blobs);
                blobs.Play();
                _scrolling = new[] { blobs };
                break;
            }
            case AmbienceStyle.Embers:
            {
                ParticleSystem embers = Layer(root, "Embers", PickupArt.Disc.texture, BackDepth, true, -6);
                ParticleSystem.MainModule m = embers.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f, 0.9f), new Color(1f, 0.3f, 0.05f, 0.7f));
                ParticleSystem.ShapeModule s = embers.shape;
                s.shapeType = ParticleSystemShapeType.Box;
                s.scale = new Vector3(w * 1.1f, 0.1f, 0.1f);
                s.position = new Vector3(0f, -h * 0.5f - 0.5f, 0f);
                ParticleSystem.EmissionModule e = embers.emission;
                e.rateOverTime = 9f;
                Drift(embers, 2.2f, 0.4f);   // rise
                Noise(embers, 0.6f);
                FadeInOut(embers);
                embers.Play();
                _scrolling = new[] { embers };
                _edgeColor = new Color(1f, 0.35f, 0.08f, 0.28f);
                _edgeGlow = EdgeGlow(root, "HeatGlow", w, h, -h * 0.5f, _edgeColor);
                break;
            }
            case AmbienceStyle.Snow:
            {
                Color flake = def.BrightBackground ? new Color(0.55f, 0.7f, 0.95f, 0.7f) : new Color(1f, 1f, 1f, 0.8f);
                ParticleSystem far = Layer(root, "SnowFar", PickupArt.Disc.texture, BackDepth, false, -6);
                ParticleSystem.MainModule m = far.main;
                m.startLifetime = 7f;
                m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
                m.startColor = flake;
                SpawnTop(far, w, h, 14f);
                Drift(far, -1f, 0.25f);
                Noise(far, 0.4f);
                far.Play();

                ParticleSystem near = Layer(root, "SnowNear", PickupArt.Disc.texture, FrontDepth, false, 20);
                ParticleSystem.MainModule n = near.main;
                n.startLifetime = 4f;
                n.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
                n.startColor = new Color(flake.r, flake.g, flake.b, 0.22f);
                SpawnTop(near, w, h, 1.2f);
                Drift(near, -2.4f, 0.5f);
                Noise(near, 0.6f);
                near.Play();
                _scrolling = new[] { far, near };
                break;
            }
            case AmbienceStyle.Stars:
            {
                ParticleSystem stars = Layer(root, "Twinkle", PickupArt.Sparkle.texture, BackDepth, true, -6);
                ParticleSystem.MainModule m = stars.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.9f), Color.Lerp(accent, Color.white, 0.4f));
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                SpawnAcross(stars, w, h, 7f);
                ParticleSystem.SizeOverLifetimeModule size = stars.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(0.5f, 0.5f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
                Drift(stars, -0.3f, 0f);
                stars.Play();

                ParticleSystem shooting = Layer(root, "ShootingStars", PickupArt.Disc.texture, BackDepth - 10f, true, -5);
                ParticleSystem.MainModule sm = shooting.main;
                sm.startLifetime = 0.7f;
                sm.startSpeed = 0f;
                sm.startSize = 0.07f;
                sm.startColor = new Color(1f, 1f, 1f, 0.95f);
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
                var r = shooting.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.12f;
                r.lengthScale = 2f;
                FadeInOut(shooting);
                shooting.Play();
                _scrolling = new[] { stars };
                break;
            }
            case AmbienceStyle.Pulse:
            {
                _edgeColor = new Color(accent.r, accent.g, accent.b, 0.3f);
                _edgeGlow = EdgeGlow(root, "PulseGlow", w, h, -h * 0.5f, _edgeColor);
                var top = EdgeGlow(root, "PulseGlowTop", w, h, h * 0.5f, new Color(0f, 0.94f, 1f, 0.2f));
                top.transform.SetParent(_edgeGlow.transform, true);
                break;
            }
        }
    }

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

    private static ParticleSystem Layer(Transform root, string name, Texture texture, float depth, bool additive, int order)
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
        Material mat = additive ? FxMaterials.Additive(texture) : FxMaterials.Alpha(texture);
        if (mat != null) r.sharedMaterial = mat;
        r.sortingOrder = order;
        return ps;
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

    private static void Drift(ParticleSystem ps, float vertical, float sideways)
    {
        ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.Local;
        v.x = new ParticleSystem.MinMaxCurve(-sideways, sideways);
        v.y = new ParticleSystem.MinMaxCurve(vertical * 0.7f, vertical * 1.3f);
        v.z = new ParticleSystem.MinMaxCurve(0f);
    }

    private static void Noise(ParticleSystem ps, float strength)
    {
        ParticleSystem.NoiseModule n = ps.noise;
        n.enabled = true;
        n.strength = strength;
        n.frequency = 0.6f;
        n.scrollSpeed = 0.4f;
    }

    private static void FadeInOut(ParticleSystem ps)
    {
        ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
        c.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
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
