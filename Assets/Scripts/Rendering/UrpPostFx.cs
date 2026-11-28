using Halley.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Halley.Rendering
{
    /// <summary>
    /// URP post-processing for a level, built in code: bloom tinted with the
    /// level's accent, neutral tonemapping, colour grading, a smooth vignette,
    /// optional chromatic aberration and grain. A second volume blurs the scene
    /// behind the menus (replaces the Built-in BlurOptimized image effect).
    /// Registers itself as Halley.Core.PostFx.Backend at startup.
    /// </summary>
    public class UrpPostFx : IPostFxBackend
    {
        internal static bool MenuBlurWanted = true;
        private PostFxRunner _runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            PostFx.Backend = new UrpPostFx();
        }

        public bool Active
        {
            get { return GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset; }
        }

        public void SetMenuBlur(bool on)
        {
            MenuBlurWanted = on;
        }

        public void SetPulse(float pulse)
        {
            if (_runner != null) _runner.Pulse = pulse;
        }

        public void Create(PostFxSettings s)
        {
            var go = new GameObject("LevelPostFx");
            _runner = go.AddComponent<PostFxRunner>();

            VolumeProfile look = ScriptableObject.CreateInstance<VolumeProfile>();

            Bloom bloom = look.Add<Bloom>(true);
            bloom.intensity.Override(s.Bloom);
            bloom.threshold.Override(s.BloomThreshold);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(Color.Lerp(Color.white, s.Accent, 0.45f));
            bloom.highQualityFiltering.Override(false);

            look.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);

            ColorAdjustments grade = look.Add<ColorAdjustments>(true);
            grade.saturation.Override(s.Saturation);
            grade.contrast.Override(s.Contrast);
            grade.postExposure.Override(s.Bright ? -0.15f : 0.1f);

            if (s.Vignette > 0f)
            {
                Vignette vignette = look.Add<Vignette>(true);
                vignette.intensity.Override(Mathf.Clamp01(s.Vignette * (s.Bright ? 0.4f : 0.5f)));
                vignette.smoothness.Override(0.5f);
                vignette.color.Override(Color.Lerp(Color.black, s.Accent * 0.3f, s.Bright ? 0.6f : 0.25f));
            }
            if (s.ChromaticAberration > 0f)
                look.Add<ChromaticAberration>(true).intensity.Override(s.ChromaticAberration);
            if (s.FilmGrain > 0f)
            {
                FilmGrain grain = look.Add<FilmGrain>(true);
                grain.type.Override(FilmGrainLookup.Thin1);
                grain.intensity.Override(s.FilmGrain);
            }

            Volume level = go.AddComponent<Volume>();
            level.isGlobal = true;
            level.priority = 1f;
            level.sharedProfile = look;

            VolumeProfile blurProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            DepthOfField dof = blurProfile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(0f);
            dof.gaussianEnd.Override(1f);        // everything in this 2D scene is further than 1 unit
            dof.gaussianMaxRadius.Override(1.5f);
            dof.highQualitySampling.Override(false);

            var menuGo = new GameObject("MenuBlur");
            menuGo.transform.SetParent(go.transform, false);
            Volume menu = menuGo.AddComponent<Volume>();
            menu.isGlobal = true;
            menu.priority = 2f;
            menu.sharedProfile = blurProfile;
            menu.weight = MenuBlurWanted ? 1f : 0f;

            _runner.Init(bloom, s.Bloom, menu);
        }

    }
}
