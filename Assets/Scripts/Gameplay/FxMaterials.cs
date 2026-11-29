using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Materials for trails, sparks and glows.
///   Additive / Alpha  the URP particle materials that Halley > Rendering > Switch to URP
///                     writes to Resources/Halley/Rendering when they exist; otherwise the
///                     project's own Halley/Fx shader (Resources/Halley/Shaders), which is
///                     additive in the Built-in pipeline too; Sprites/Default as a last resort.
///   Ribbon            Halley/Fx with a scrolling noise mask, for flowing trail ribbons.
/// Use these for TrailRenderer, LineRenderer and ParticleSystemRenderer.
/// SpriteRenderers keep their default material (they bind _MainTex).
/// </summary>
public static class FxMaterials
{
    private const string FxShaderPath = "Halley/Shaders/HalleyFx";

    private static Material _additive, _alpha, _fallback, _fxAdditive, _fxAlpha;
    private static Shader _fxShader;
    private static bool _fxShaderLoaded;
    private static readonly Dictionary<Texture, Material> AdditiveByTexture = new Dictionary<Texture, Material>();
    private static readonly Dictionary<Texture, Material> AlphaByTexture = new Dictionary<Texture, Material>();
    private static readonly Dictionary<RibbonKey, Material> Ribbons = new Dictionary<RibbonKey, Material>();

    private struct RibbonKey : System.IEquatable<RibbonKey>
    {
        public Texture Texture, Noise;
        public Vector4 NoiseST;
        public float Amount, Boost;
        public bool Additive;

        public bool Equals(RibbonKey o)
        {
            return ReferenceEquals(Texture, o.Texture) && ReferenceEquals(Noise, o.Noise) && NoiseST == o.NoiseST
                   && Amount == o.Amount && Boost == o.Boost && Additive == o.Additive;
        }

        public override bool Equals(object obj) { return obj is RibbonKey k && Equals(k); }

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Texture != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Texture) : 0;
                h = h * 31 + (Noise != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Noise) : 0);
                h = h * 31 + NoiseST.GetHashCode();
                h = h * 31 + Amount.GetHashCode();
                h = h * 31 + Boost.GetHashCode();
                return h * 2 + (Additive ? 1 : 0);
            }
        }
    }

    private static Shader FxShader
    {
        get
        {
            if (!_fxShaderLoaded)
            {
                _fxShaderLoaded = true;
                _fxShader = Resources.Load<Shader>(FxShaderPath);
                if (_fxShader == null) _fxShader = Shader.Find("Halley/Fx");
                if (_fxShader != null && !_fxShader.isSupported) _fxShader = null;
            }
            return _fxShader;
        }
    }

    private static Material Fallback
    {
        get
        {
            if (_fallback == null)
            {
                Shader s = Shader.Find("Sprites/Default");
                if (s != null) _fallback = new Material(s) { name = "FxFallback" };
            }
            return _fallback;
        }
    }

    private static Material NewFx(string name, bool additive)
    {
        if (FxShader == null) return null;
        var m = new Material(FxShader) { name = name };
        SetBlend(m, additive);
        return m;
    }

    private static void SetBlend(Material m, bool additive)
    {
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
    }

    private static Material AdditiveBase
    {
        get
        {
            if (_additive == null) _additive = Resources.Load<Material>("Halley/Rendering/Additive");
            if (_additive != null) return _additive;
            if (_fxAdditive == null) _fxAdditive = NewFx("FxAdditive", true);
            return _fxAdditive != null ? _fxAdditive : Fallback;
        }
    }

    private static Material AlphaBase
    {
        get
        {
            if (_alpha == null) _alpha = Resources.Load<Material>("Halley/Rendering/SoftAlpha");
            if (_alpha != null) return _alpha;
            if (_fxAlpha == null) _fxAlpha = NewFx("FxAlpha", false);
            return _fxAlpha != null ? _fxAlpha : Fallback;
        }
    }

    /// <summary>Shared additive material with this texture (null = plain white).</summary>
    public static Material Additive(Texture texture) { return Get(AdditiveByTexture, AdditiveBase, texture); }

    /// <summary>Shared alpha-blended material with this texture.</summary>
    public static Material Alpha(Texture texture) { return Get(AlphaByTexture, AlphaBase, texture); }

    /// <summary>
    /// Shared ribbon material: texture x vertex colour x brightness, masked by a noise
    /// texture that scrolls along the ribbon (noiseST = tiling xy, scroll per second zw).
    /// Falls back to Additive/Alpha (no noise) without the Halley/Fx shader.
    /// </summary>
    public static Material Ribbon(Texture texture, Texture noise, Vector4 noiseST, float noiseAmount, float boost, bool additive)
    {
        if (FxShader == null) return additive ? Additive(texture) : Alpha(texture);
        Texture key = texture != null ? texture : Texture2D.whiteTexture;
        var id = new RibbonKey { Texture = key, Noise = noise, NoiseST = noiseST, Amount = noiseAmount, Boost = boost, Additive = additive };
        Material m;
        if (Ribbons.TryGetValue(id, out m) && m != null) return m;
        m = NewFx("FxRibbon_" + key.name, additive);
        m.mainTexture = key;
        m.SetTexture("_NoiseTex", noise != null ? noise : Texture2D.whiteTexture);
        m.SetVector("_NoiseST", noiseST);
        m.SetFloat("_NoiseAmount", noise != null ? noiseAmount : 0f);
        m.SetFloat("_Boost", boost);
        Ribbons[id] = m;
        return m;
    }

    private static Material Get(Dictionary<Texture, Material> cache, Material baseMaterial, Texture texture)
    {
        if (baseMaterial == null) return null;
        Texture key = texture != null ? texture : Texture2D.whiteTexture;
        Material m;
        if (cache.TryGetValue(key, out m) && m != null) return m;
        m = new Material(baseMaterial) { name = baseMaterial.name + "_" + key.name };
        m.mainTexture = key;
        cache[key] = m;
        return m;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _additive = _alpha = _fallback = _fxAdditive = _fxAlpha = null;
        _fxShader = null;
        _fxShaderLoaded = false;
        AdditiveByTexture.Clear();
        AlphaByTexture.Clear();
        Ribbons.Clear();
    }
}
