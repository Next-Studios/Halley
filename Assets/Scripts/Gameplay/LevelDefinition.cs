using Halley.Core;
using UnityEngine;

/// <summary>
/// One level: its look and its rules. Created by Halley > Build Levels;
/// tune the numbers in the Inspector. The level's position in
/// LevelCatalog.Levels is its saved index, so never reorder, only append.
/// </summary>
[CreateAssetMenu(menuName = "Halley/Level", fileName = "Level")]
public class LevelDefinition : ScriptableObject
{
    [Header("Store")]
    public string DisplayName = "Level";
    public int Price;
    [Tooltip("Shown on the level card, e.g. Easy, Hard.")]
    public string Difficulty = "Easy";

    [Header("Look")]
    [Tooltip("A row of bars. Needs the Blocks component on its root.")]
    public GameObject BlockPrefab;
    [Tooltip("Scrolling background. Its Renderer's material offset is animated.")]
    public GameObject BackgroundPrefab;
    [Tooltip("Ambient particles parented to the camera.")]
    public GameObject ParticlePrefab;
    public AudioClip Music;
    [Range(0f, 1f)] public float MusicVolume = 1f;
    [Tooltip("Colour for impact bursts and HUD accents.")]
    public Color AccentColor = new Color(0.43f, 0.91f, 0.95f);
    [Tooltip("Bright backgrounds need a heavier menu scrim and dark old-UI text.")]
    public bool BrightBackground;
    public Sprite Poster;
    public Sprite Title;

    [Header("Ambience (added on top of the level art)")]
    [Tooltip("Glow behind the bars and on the gap edges.")]
    [Range(0f, 1f)] public float BarGlow = 0.5f;
    [Tooltip("Darkened, tinted screen edges.")]
    [Range(0f, 1f)] public float Vignette = 0.55f;
    [Tooltip("Soft out-of-focus lights drifting behind the bars.")]
    [Range(0f, 2f)] public float Bokeh = 1f;

    [Header("Post-processing (URP)")]
    [Tooltip("Glow around bright things: bars, comet, sparks.")]
    [Range(0f, 3f)] public float Bloom = 0.9f;
    [Tooltip("Brightness above which things glow. Raise it on bright levels.")]
    [Range(0.3f, 2f)] public float BloomThreshold = 0.85f;
    [Range(-50f, 50f)] public float Saturation = 10f;
    [Range(-50f, 50f)] public float Contrast = 8f;
    [Tooltip("Colour fringing at the screen edges.")]
    [Range(0f, 1f)] public float ChromaticAberration;
    [Range(0f, 1f)] public float FilmGrain;
    [Tooltip("Per-level extras: Embers (Hell), Snow (Iceland), Stars (Deep Space), Pulse (Neon Hive), Prism (World of Color).")]
    public AmbienceStyle Extras = AmbienceStyle.None;
    [Tooltip("Set by Halley > Build Levels when it applies its look presets; bump to re-apply.")]
    [HideInInspector] public int LookVersion;
    [Tooltip("Set by Halley > Build Levels when it assigns its painted backgrounds and bars; bump to re-apply.")]
    [HideInInspector] public int ArtVersion;

    [Header("Rules")]
    public LevelRules Rules = new LevelRules();
}

/// <summary>Signature effect layered on a level (LevelAmbience).</summary>
public enum AmbienceStyle { None, Prism, Embers, Snow, Stars, Pulse }
