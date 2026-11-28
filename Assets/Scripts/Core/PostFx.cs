using UnityEngine;

namespace Halley.Core
{
    /// <summary>The look of one level's post-processing, independent of the render pipeline.</summary>
    public class PostFxSettings
    {
        public Color Accent = Color.white;
        public bool Bright;
        public float Bloom = 0.9f;
        public float BloomThreshold = 0.85f;
        public float Saturation = 10f;
        public float Contrast = 8f;
        public float Vignette = 0.5f;
        public float ChromaticAberration;
        public float FilmGrain;
    }

    /// <summary>
    /// Implemented by the URP assembly (Halley.Rendering), which only compiles
    /// when the URP package is present. The game talks to post-processing only
    /// through this, so it compiles and runs with or without URP.
    /// </summary>
    public interface IPostFxBackend
    {
        /// <summary>True when the active render pipeline can show these effects.</summary>
        bool Active { get; }
        void Create(PostFxSettings settings);
        void SetMenuBlur(bool on);
        void SetPulse(float pulse);
    }

    public static class PostFx
    {
        /// <summary>Set by Halley.Rendering at startup; null on the Built-in pipeline.</summary>
        public static IPostFxBackend Backend;
    }
}
