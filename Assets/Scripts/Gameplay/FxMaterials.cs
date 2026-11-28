using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Materials for trails, sparks and glows. Uses the URP particle materials
/// that Halley > Rendering > Switch to URP writes to Resources/Halley/Rendering
/// (additive glow looks far better than alpha blending); falls back to
/// Sprites/Default when they don't exist yet.
/// Use these for TrailRenderer, LineRenderer and ParticleSystemRenderer.
/// SpriteRenderers keep their default material (they bind _MainTex).
/// </summary>
public static class FxMaterials
{
    private static Material _additive, _alpha, _fallback;
    private static readonly Dictionary<Texture, Material> AdditiveByTexture = new Dictionary<Texture, Material>();
    private static readonly Dictionary<Texture, Material> AlphaByTexture = new Dictionary<Texture, Material>();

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

    private static Material AdditiveBase
    {
        get
        {
            if (_additive == null) _additive = Resources.Load<Material>("Halley/Rendering/Additive");
            return _additive != null ? _additive : Fallback;
        }
    }

    private static Material AlphaBase
    {
        get
        {
            if (_alpha == null) _alpha = Resources.Load<Material>("Halley/Rendering/SoftAlpha");
            return _alpha != null ? _alpha : Fallback;
        }
    }

    /// <summary>Shared additive material with this texture (null = plain white).</summary>
    public static Material Additive(Texture texture) { return Get(AdditiveByTexture, AdditiveBase, texture); }

    /// <summary>Shared alpha-blended material with this texture.</summary>
    public static Material Alpha(Texture texture) { return Get(AlphaByTexture, AlphaBase, texture); }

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
        _additive = _alpha = _fallback = null;
        AdditiveByTexture.Clear();
        AlphaByTexture.Clear();
    }
}
