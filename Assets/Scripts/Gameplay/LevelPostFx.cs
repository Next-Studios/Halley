using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// URP post-processing per level, built in code from the LevelDefinition:
/// bloom tinted with the level's accent, neutral tonemapping, colour
/// grading, a smooth vignette, and optional chromatic aberration and grain.
/// A second volume blurs the scene behind the menus (it replaces the old
/// Built-in BlurOptimized image effect, which URP doesn't run).
/// Does nothing while the project is still on the Built-in pipeline.
/// </summary>
public class LevelPostFx : MonoBehaviour
{
    private static LevelPostFx _instance;
    private static bool _menuBlurWanted = true;

    private Volume _menu;
    private Bloom _bloom;
    private float _bloomBase;

    /// <summary>0..1 music loudness from LevelExtras (Neon Hive); pumps the bloom.</summary>
    public static float Pulse;

    /// <summary>True when a URP asset is active, so URP volumes and effects apply.</summary>
    public static bool UrpActive
    {
        get { return GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset; }
    }

    public static void Create(LevelDefinition def)
    {
        if (!UrpActive || def == null) return;
        var go = new GameObject("LevelPostFx");
        _instance = go.AddComponent<LevelPostFx>();
        _instance.Build(def);
    }

    /// <summary>Blur the scene behind menus (fades in and out).</summary>
    public static void SetMenuBlur(bool on)
    {
        _menuBlurWanted = on;
    }

    private void Build(LevelDefinition def)
    {
        // ---- The level's look ----
        VolumeProfile look = ScriptableObject.CreateInstance<VolumeProfile>();
        bool bright = def.BrightBackground;

        Bloom bloom = look.Add<Bloom>(true);
        bloom.intensity.Override(def.Bloom);
        _bloom = bloom;
        _bloomBase = def.Bloom;
        Pulse = 0f;
        bloom.threshold.Override(def.BloomThreshold);
        bloom.scatter.Override(0.68f);
        bloom.tint.Override(Color.Lerp(Color.white, def.AccentColor, 0.45f));
        bloom.highQualityFiltering.Override(false);

        Tonemapping tone = look.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.Neutral);

        ColorAdjustments grade = look.Add<ColorAdjustments>(true);
        grade.saturation.Override(def.Saturation);
        grade.contrast.Override(def.Contrast);
        grade.postExposure.Override(bright ? -0.15f : 0.1f);

        if (def.Vignette > 0f)
        {
            Vignette vignette = look.Add<Vignette>(true);
            vignette.intensity.Override(Mathf.Clamp01(def.Vignette * (bright ? 0.4f : 0.5f)));
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(Color.Lerp(Color.black, def.AccentColor * 0.3f, bright ? 0.6f : 0.25f));
        }
        if (def.ChromaticAberration > 0f)
            look.Add<ChromaticAberration>(true).intensity.Override(def.ChromaticAberration);
        if (def.FilmGrain > 0f)
        {
            FilmGrain grain = look.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(def.FilmGrain);
        }

        Volume level = gameObject.AddComponent<Volume>();
        level.isGlobal = true;
        level.priority = 1f;
        level.sharedProfile = look;

        // ---- Menu blur ----
        VolumeProfile blurProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        DepthOfField dof = blurProfile.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(0f);
        dof.gaussianEnd.Override(1f);       // everything in this 2D scene is further than 1 unit
        dof.gaussianMaxRadius.Override(1.5f);
        dof.highQualitySampling.Override(false);

        var menuGo = new GameObject("MenuBlur");
        menuGo.transform.SetParent(transform, false);
        _menu = menuGo.AddComponent<Volume>();
        _menu.isGlobal = true;
        _menu.priority = 2f;
        _menu.sharedProfile = blurProfile;
        _menu.weight = _menuBlurWanted ? 1f : 0f;
    }

    private void Update()
    {
        if (_bloom != null && Pulse > 0f) _bloom.intensity.value = _bloomBase * (1f + 0.9f * Pulse);
        if (_menu == null) return;
        _menu.weight = Mathf.MoveTowards(_menu.weight, _menuBlurWanted ? 1f : 0f, Time.unscaledDeltaTime * 4f);
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }
}
