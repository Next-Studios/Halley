using UnityEngine;

/// <summary>
/// Puts a <see cref="TrailLook"/> on a comet: a tapered gradient ribbon,
/// a soft core glow, optional sparkles, recoloured particles and, for
/// Rainbow, a slow hue cycle. Added at runtime by TrailCatalog.
/// </summary>
public class TrailStyle : MonoBehaviour
{
    private static Material _material;

    private TrailLook _look;
    private TrailRenderer _ribbon;
    private SpriteRenderer _core;
    private ParticleSystem _sparkles;
    private ParticleSystem[] _own;
    private Transform _glowRoot;

    public static TrailStyle Apply(GameObject comet, TrailLook look)
    {
        if (comet == null || look == null) return null;
        TrailStyle style = comet.GetComponent<TrailStyle>();
        if (style == null) style = comet.AddComponent<TrailStyle>();
        style.Build(look);
        return style;
    }

    /// <summary>
    /// On bright levels (Iceland) white and pastel trails vanish into the snow, so the
    /// ribbon, glow and particles are deepened toward ink blue.
    /// </summary>
    private static TrailLook ForBackground(TrailLook look)
    {
        if (!HalleyTheme.IsBrightLevel) return look;
        Color ink = new Color(0.10f, 0.20f, 0.55f, 1f);
        return new TrailLook
        {
            Name = look.Name, Price = look.Price, BaseIndex = look.BaseIndex, Rainbow = look.Rainbow,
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

    private static Color Deepen(Color c, Color ink, float amount, float alpha)
    {
        Color d = Color.Lerp(c, ink, amount);
        d.a = alpha;
        return d;
    }

    private static Material SharedMaterial
    {
        get
        {
            if (_material == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) _material = new Material(shader) { name = "HalleyTrail" };
            }
            return _material;
        }
    }

    private void Build(TrailLook look)
    {
        look = ForBackground(look);
        _look = look;
        _own = GetComponents<ParticleSystem>();

        if (look.Recolor)
            foreach (ParticleSystem ps in _own)
            {
                ParticleSystem.MainModule main = ps.main;
                main.startColor = new ParticleSystem.MinMaxGradient(look.ParticleA, look.ParticleB);
            }

        // Ribbon
        _ribbon = GetComponent<TrailRenderer>();
        if (_ribbon == null) _ribbon = gameObject.AddComponent<TrailRenderer>();
        _ribbon.time = look.TrailTime;
        _ribbon.minVertexDistance = 0.02f;
        _ribbon.widthMultiplier = look.TrailWidth;
        _ribbon.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.45f), new Keyframe(1f, 0f));
        _ribbon.colorGradient = Gradient(look.TrailHead, look.TrailTail);
        _ribbon.numCapVertices = 4;
        _ribbon.numCornerVertices = 2;
        _ribbon.alignment = LineAlignment.View;
        _ribbon.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _ribbon.receiveShadows = false;
        if (SharedMaterial != null) _ribbon.sharedMaterial = SharedMaterial;
        _ribbon.sortingOrder = -1;

        // Core glow; children are sized for the comet's usual 0.5 scale.
        if (_glowRoot == null)
        {
            _glowRoot = new GameObject("CoreGlow").transform;
            _glowRoot.SetParent(transform, false);
            _glowRoot.localPosition = new Vector3(0f, 0f, 0.05f);
            _core = PickupArt.Layer(_glowRoot, "Glow", PickupArt.Glow, look.Core, look.CoreSize * 2f, 5);
        }
        else
        {
            _core.color = look.Core;
            _core.transform.localScale = Vector3.one * look.CoreSize * 2f;
        }

        if (look.Sparkles && _sparkles == null) _sparkles = CreateSparkles(look);
    }

    private ParticleSystem CreateSparkles(TrailLook look)
    {
        var go = new GameObject("Sparkles");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(look.SparkleA, look.SparkleB);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        main.scalingMode = ParticleSystemScalingMode.Shape;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 6f;
        emission.rateOverDistance = 9f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.12f;

        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        if (SharedMaterial != null)
        {
            var m = new Material(SharedMaterial) { mainTexture = PickupArt.Sparkle.texture };
            renderer.sharedMaterial = m;
        }
        renderer.sortingOrder = 6;
        ps.Play();
        return ps;
    }

    private void Update()
    {
        if (_look == null || !_look.Rainbow) return;
        float h = Mathf.Repeat(Time.time * 0.25f, 1f);
        Color head = Color.HSVToRGB(h, 0.75f, 1f);
        Color tail = Color.HSVToRGB(Mathf.Repeat(h + 0.35f, 1f), 0.9f, 1f);
        head.a = 0.9f; tail.a = 0f;
        if (_ribbon != null) _ribbon.colorGradient = Gradient(head, tail);
        if (_core != null) { Color c = head; c.a = 0.7f; _core.color = c; }
        foreach (ParticleSystem ps in _own)
        {
            if (ps == null) continue;
            ParticleSystem.MainModule main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(head, Color.HSVToRGB(Mathf.Repeat(h + 0.5f, 1f), 0.8f, 1f));
        }
        if (_sparkles != null)
        {
            ParticleSystem.MainModule sm = _sparkles.main;
            sm.startColor = new ParticleSystem.MinMaxGradient(Color.white, Color.HSVToRGB(Mathf.Repeat(h + 0.2f, 1f), 0.6f, 1f));
        }
    }

    private bool _visible = true;

    /// <summary>
    /// The menu hides the comet by scaling it to zero; the ribbon and
    /// sparkles live in world space, so they're switched off separately.
    /// </summary>
    public void SetVisible(bool visible)
    {
        if (visible == _visible) return;
        _visible = visible;
        if (_ribbon != null)
        {
            _ribbon.emitting = visible;
            if (!visible) _ribbon.Clear();
            _ribbon.enabled = visible;
        }
        if (_sparkles != null)
        {
            ParticleSystem.EmissionModule e = _sparkles.emission;
            e.enabled = visible;
            if (!visible) _sparkles.Clear();
        }
    }

    /// <summary>Clears the ribbon, e.g. after the comet jumps.</summary>
    public void ClearRibbon()
    {
        if (_ribbon != null) _ribbon.Clear();
    }

    private static Gradient Gradient(Color head, Color tail)
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(head, 0f), new GradientColorKey(Color.Lerp(head, tail, 0.5f), 0.5f), new GradientColorKey(tail, 1f) },
            new[] { new GradientAlphaKey(head.a, 0f), new GradientAlphaKey(head.a * 0.5f, 0.5f), new GradientAlphaKey(tail.a, 1f) });
        return g;
    }
}
