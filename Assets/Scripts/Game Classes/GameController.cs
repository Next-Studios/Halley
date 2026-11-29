using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Dresses the scene for the selected level when it loads: background,
/// first row, ambient particles, music and old-UI tint.
///
/// Levels come from LevelCatalog (Halley > Build Levels). Without a catalog
/// the arrays below are used, which only hold the original three levels.
/// </summary>
public class GameController : MonoBehaviour
{
    [Header("Legacy wiring (used only when there's no LevelCatalog)")]
    public GameObject[] Block, Particle, LevelBTN, Textures;
    public AudioSource[] SFX;

    [Header("Scene")]
    public ScreenAndCamera screenandcamera;
    public GameObject camera;
    public Text highscore;
    public Image[] UI;
    [Tooltip("[0] = normal old-UI tint, [1] = tint on bright backgrounds.")]
    public Color[] Color;
    public Text[] Text;

    public static bool checker;
    public static int levelnum;

    private ParticleSystem _ambient;

    private void Start()
    {
        int level = HalleyStore.CurrentLevel;
        LevelDefinition def = LevelCatalog.Get(level);

        TintOldUi(def != null ? def.BrightBackground : level == 2);
        if (highscore != null) highscore.text = highscore.text + " " + Player.HighScore;
        GameObject button = At(LevelBTN, level);
        if (button != null) button.SetActive(true);

        // Background
        GameObject background = Spawn(def != null && def.BackgroundPrefab != null ? def.BackgroundPrefab : At(Textures, level));
        if (background != null)
        {
            if (camera != null) background.transform.SetParent(camera.transform, true);
            if (screenandcamera != null) screenandcamera.texture = background.GetComponentInChildren<Renderer>();
        }

        // First row, at the prefab's own position (the spawner continues from it)
        Spawn(def != null && def.BlockPrefab != null ? def.BlockPrefab : At(Block, level));

        // Ambient particles. A level with designed particles (LevelExtras, created below with the
        // ambience) skips the old prefab, so no level repeats another's particles.
        bool designed = def != null && def.Extras != AmbienceStyle.None;
        GameObject particles = designed ? null : Spawn(def != null && def.ParticlePrefab != null ? def.ParticlePrefab : At(Particle, level));
        if (particles != null)
        {
            if (camera != null) particles.transform.SetParent(camera.transform, true);
            _ambient = particles.GetComponentInChildren<ParticleSystem>();
            if (_ambient != null) _ambient.Play();
        }

        PlayMusic(def, level);

        // Vignette and drifting lights on top of the level art (bars get their glow in Blocks).
        if (def != null && camera != null) LevelAmbience.Create(camera.GetComponent<Camera>(), def);
        LevelPostFx.Create(def);   // bloom, grading, vignette (URP only)
    }

    private void PlayMusic(LevelDefinition def, int level)
    {
        if (SFX != null) foreach (AudioSource s in SFX) if (s != null && s.isPlaying) s.Stop();

        if (def != null && def.Music != null)
        {
            // Reuse a scene source so the music keeps its mixer routing (and the mute switch).
            AudioSource source = At(SFX, Mathf.Min(level, SFX != null ? SFX.Length - 1 : 0));
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.clip = def.Music;
            source.volume = def.MusicVolume;
            source.loop = true;
            source.Play();
            return;
        }
        AudioSource legacy = At(SFX, level);
        if (legacy != null) legacy.Play();
    }

    private void TintOldUi(bool bright)
    {
        if (Color == null || Color.Length == 0) return;
        UnityEngine.Color tint = Color[bright && Color.Length > 1 ? 1 : 0];
        if (UI != null) foreach (Image i in UI) if (i != null) i.color = tint;
        if (Text != null) foreach (Text t in Text) if (t != null) t.color = tint;
    }

    public void SetLevel(int level = 0)
    {
        levelnum = Mathf.Clamp(level, 0, LevelCatalog.Count - 1);
        PlayerPrefs.SetInt("Level", levelnum);
        PlayerPrefs.Save();
        checker = true;
        SceneManager.LoadScene(0);
    }

    private static GameObject Spawn(GameObject prefab)
    {
        return prefab != null ? Instantiate(prefab) : null;
    }

    private static T At<T>(T[] array, int index) where T : Object
    {
        return array != null && index >= 0 && index < array.Length ? array[index] : null;
    }
}
