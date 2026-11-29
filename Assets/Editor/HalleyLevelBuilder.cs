using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Halley.Core;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Halley > Build Levels
///   Creates the level catalog (Assets/Resources/Halley/LevelCatalog.asset)
///   with one LevelDefinition per level (Assets/Levels/Definitions):
///   the three original levels, wired from GameController, plus two new
///   ones (Deep Space, Neon Hive) whose art is painted here into
///   Assets/Levels/Generated. Each level gets its own rules.
///
///   Safe to run again: existing definitions keep your tuning; only empty
///   fields are filled in. Delete a definition to reset it.
///   Writes a report to Logs/HalleyLevels-build.txt.
/// </summary>
public static class HalleyLevelBuilder
{
    private const string DefinitionFolder = "Assets/Levels/Definitions";
    private const string GeneratedFolder = "Assets/Levels/Generated";
    private const string CatalogFolder = "Assets/Resources/Halley";
    private const string CatalogPath = CatalogFolder + "/LevelCatalog.asset";
    private const string ReportPath = "Logs/HalleyLevels-build.txt";

    private static StringBuilder _report;

    [MenuItem("Halley/Build Levels", false, 20)]
    private static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Halley Levels", "Stop Play Mode first.", "OK");
            return;
        }

        GameController game = UnityEngine.Object.FindAnyObjectByType<GameController>(FindObjectsInactive.Include);
        if (game == null)
        {
            EditorUtility.DisplayDialog("Halley Levels", "Open Assets/Scenes/MainScene.unity first: the original levels are read from its GameController.", "OK");
            return;
        }

        _report = new StringBuilder();
        Line("Halley level build  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

        // The CC0 art may have been imported before HalleyArtImport existed: reimport so its rules apply.
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Halley/Fx", "Assets/Art/External" }))
            AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        EnsureFolder(DefinitionFolder);
        EnsureFolder(GeneratedFolder);
        EnsureFolder(CatalogFolder);

        try
        {
            AssetDatabase.StartAssetEditing();
            PaintArt();
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.Refresh();
        }
        ConfigureImports();

        var defs = new List<LevelDefinition>
        {
            Original(game, 0, "World of color", 0, "Easy", "#6EE7F2", false, WorldOfColorRules(),
                GeneratedFolder + "/World of Color Poster.png", null),
            Original(game, 1, "Hell", 1000, "Hard", "#FF6A3D", false, HellRules(),
                GeneratedFolder + "/Hell Poster.png", null),
            Original(game, 2, "Iceland", 1750, "Hard", "#9FE8FF", true, IcelandRules(),
                GeneratedFolder + "/Iceland Poster.png", null),
            NewLevel("3 Deep Space", "Deep Space", 2500, "Tricky", "#B388FF", DeepSpaceRules(),
                "Deep Space Block", "Deep Space Background", null, "Assets/Audio/Musics/Deep Space - Cosmic Navigation.ogg", "Deep Space Poster"),
            NewLevel("4 Neon Hive", "Neon Hive", 3500, "Expert", "#FF2BD6", NeonHiveRules(),
                "Neon Hive Block", "Neon Hive Background", null, "Assets/Audio/Musics/Neon Hive - Space City.ogg", "Neon Hive Poster"),
        };

        Section("Level art (CC0 textures, see Assets/Art/External/LICENSES.md)");
        for (int i = 0; i < defs.Count; i++) LevelArt.Apply(defs[i], i, GeneratedFolder, Line);

        Section("Looks");
        for (int i = 0; i < defs.Count; i++) ApplyLook(defs[i], i);

        Section("Catalog");
        LevelCatalog catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            Line("Created " + CatalogPath);
        }
        var levels = new List<LevelDefinition>(defs);
        // Keep anything appended by hand after the built-in five.
        if (catalog.Levels != null)
            for (int i = defs.Count; i < catalog.Levels.Length; i++)
                if (catalog.Levels[i] != null) levels.Add(catalog.Levels[i]);
        catalog.Levels = levels.ToArray();
        EditorUtility.SetDirty(catalog);
        for (int i = 0; i < catalog.Levels.Length; i++)
            Line("  [" + i + "] " + catalog.Levels[i].DisplayName + "  price " + catalog.Levels[i].Price + "  x" + catalog.Levels[i].Rules.CoinMultiplier + " coins");

        AssetDatabase.SaveAssets();
        LevelCatalog.ClearCache();

        Line("");
        Line("Next: run Halley > Build New UI (level cards and posters come from the catalog), save the scene, press Play.");
        WriteReport();
        Selection.activeObject = catalog;
        Debug.Log("[Halley Levels] Built " + catalog.Levels.Length + " levels. Report: " + ReportPath);
    }

    // =====================================================================
    // Definitions
    // =====================================================================

    private static LevelDefinition Original(GameController game, int index, string name, int price, string difficulty,
                                            string accent, bool bright, LevelRules rules, string poster, string title)
    {
        string path = DefinitionFolder + "/" + index + " " + name + ".asset";
        bool created;
        LevelDefinition def = LoadOrCreate(path, out created);
        Section(name + (created ? " (new definition)" : " (kept existing tuning)"));

        if (created)
        {
            def.DisplayName = name;
            def.Price = price;
            def.Difficulty = difficulty;
            def.AccentColor = Hex(accent);
            def.BrightBackground = bright;
            def.Rules = rules;
        }
        Fill(ref def.BlockPrefab, At(game.Block, index), "block prefab");
        Fill(ref def.BackgroundPrefab, At(game.Textures, index), "background");
        Fill(ref def.ParticlePrefab, At(game.Particle, index), "particles");
        AudioSource music = At(game.SFX, index);
        if (def.Music == null && music != null)
        {
            def.Music = music.clip;
            def.MusicVolume = music.volume;
            Line("  music: " + (music.clip != null ? music.clip.name : "(none on the AudioSource)"));
        }
        Fill(ref def.Poster, AssetDatabase.LoadAssetAtPath<Sprite>(poster), "poster");
        // Covers are painted with their emblem and no lettering (like Deep Space and Neon Hive): null = no title art.
        if (!string.IsNullOrEmpty(title)) Fill(ref def.Title, AssetDatabase.LoadAssetAtPath<Sprite>(title), "title art");
        EditorUtility.SetDirty(def);
        return def;
    }

    private static LevelDefinition NewLevel(string file, string name, int price, string difficulty, string accent, LevelRules rules,
                                            string block, string background, string particles, string musicPath, string poster)
    {
        string path = DefinitionFolder + "/" + file + ".asset";
        bool created;
        LevelDefinition def = LoadOrCreate(path, out created);
        Section(name + (created ? " (new definition)" : " (kept existing tuning)"));

        if (created)
        {
            def.DisplayName = name;
            def.Price = price;
            def.Difficulty = difficulty;
            def.AccentColor = Hex(accent);
            def.BrightBackground = false;
            def.Rules = rules;
            def.MusicVolume = 0.9f;
        }
        Fill(ref def.BlockPrefab, AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedFolder + "/" + block + ".prefab"), "block prefab");
        Fill(ref def.BackgroundPrefab, AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedFolder + "/" + background + ".prefab"), "background");
        // null = no particle prefab: the level's particles are designed in LevelExtras
        if (!string.IsNullOrEmpty(particles))
            Fill(ref def.ParticlePrefab, AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedFolder + "/" + particles + ".prefab"), "particles");
        Fill(ref def.Music, AssetDatabase.LoadAssetAtPath<AudioClip>(musicPath), "music");
        Fill(ref def.Poster, AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedFolder + "/" + poster + ".png"), "poster");
        EditorUtility.SetDirty(def);
        return def;
    }

    // ---- Looks: post-processing and extras, applied once (LookVersion) so later tuning sticks ----

    private const int LookVersion = 1;

    private static void ApplyLook(LevelDefinition def, int index)
    {
        if (def == null || def.LookVersion >= LookVersion) { Line("  kept look: " + (def != null ? def.DisplayName : "?")); return; }
        switch (index)
        {
            case 0: Look(def, AmbienceStyle.Prism, 1.0f, 0.8f, 15f, 10f, 0.5f, 0.55f, 1f, 0f, 0f); break;
            case 1: Look(def, AmbienceStyle.Embers, 1.3f, 0.75f, 12f, 14f, 0.6f, 0.6f, 0.8f, 0.05f, 0.1f); break;
            case 2: Look(def, AmbienceStyle.Snow, 0.45f, 1.1f, 5f, 6f, 0.35f, 0.45f, 0.6f, 0f, 0f); break;
            case 3: Look(def, AmbienceStyle.Stars, 1.2f, 0.8f, 15f, 10f, 0.55f, 0.5f, 0.9f, 0f, 0.12f); break;
            case 4: Look(def, AmbienceStyle.Pulse, 1.5f, 0.7f, 20f, 12f, 0.6f, 0.6f, 1f, 0.2f, 0f); break;
            default: return;
        }
        def.LookVersion = LookVersion;
        EditorUtility.SetDirty(def);
        Line("  look preset: " + def.DisplayName + " (" + def.Extras + ")");
    }

    private static void Look(LevelDefinition d, AmbienceStyle extras, float bloom, float threshold, float saturation, float contrast,
                             float vignette, float barGlow, float bokeh, float chroma, float grain)
    {
        d.Extras = extras; d.Bloom = bloom; d.BloomThreshold = threshold; d.Saturation = saturation; d.Contrast = contrast;
        d.Vignette = vignette; d.BarGlow = barGlow; d.Bokeh = bokeh; d.ChromaticAberration = chroma; d.FilmGrain = grain;
    }

    // ---- Rules: see the table in the README -------------------------------------------

    private static LevelRules WorldOfColorRules()
    {
        return new LevelRules
        {
            StartSpeed = 10f, Acceleration = 0.5f, MaxSpeed = 15f,
            GapStart = 2.08f, GapMin = 1.7f, SpacingStart = 8f, SpacingMin = 7.2f, RampScore = 90, MaxLateralStep = 2.4f,
            Patterns = new[]
            {
                new PatternRule(PatternKind.Static, 0, 3f),
                new PatternRule(PatternKind.Slider, 1, 1f),
                new PatternRule(PatternKind.Pulse, 40, 0.8f),
            },
            SliderSpeed = 2f, SliderEase = 1f, PulseAmount = 0.25f, PulseHz = 0.8f,
            CoinMultiplier = 1f, PassesPerCoin = 2, NearMissBonus = 1,
        };
    }

    private static LevelRules HellRules()
    {
        return new LevelRules
        {
            StartSpeed = 12f, Acceleration = 0.8f, MaxSpeed = 18f,
            GapStart = 1.95f, GapMin = 1.55f, SpacingStart = 7.8f, SpacingMin = 6.8f, RampScore = 70, MaxLateralStep = 2.3f,
            Patterns = new[]
            {
                new PatternRule(PatternKind.Static, 0, 2f),
                new PatternRule(PatternKind.Slider, 0, 1.5f),
                new PatternRule(PatternKind.Zigzag, 30, 0.8f),
            },
            SliderSpeed = 2.6f, SliderEase = 1f, ZigzagRows = 3, ZigzagSpacing = 0.6f,
            CoinMultiplier = 1.5f, PassesPerCoin = 2, NearMissBonus = 1,
        };
    }

    private static LevelRules IcelandRules()
    {
        return new LevelRules
        {
            StartSpeed = 11f, Acceleration = 0.6f, MaxSpeed = 17f,
            GapStart = 2f, GapMin = 1.6f, SpacingStart = 8f, SpacingMin = 7f, RampScore = 80, MaxLateralStep = 2.4f,
            Patterns = new[]
            {
                new PatternRule(PatternKind.Static, 0, 2f),
                new PatternRule(PatternKind.Slider, 0, 2f),
                new PatternRule(PatternKind.Narrow, 25, 0.8f),
            },
            SliderSpeed = 3.2f, SliderEase = 2.5f, NarrowAmount = 0.3f,
            CoinMultiplier = 1.5f, PassesPerCoin = 2, NearMissBonus = 1,
        };
    }

    private static LevelRules DeepSpaceRules()
    {
        return new LevelRules
        {
            StartSpeed = 10.5f, Acceleration = 0.6f, MaxSpeed = 16f,
            GapStart = 2.2f, GapMin = 1.8f, SpacingStart = 8.8f, SpacingMin = 7.6f, RampScore = 90, MaxLateralStep = 2.5f,
            Patterns = new[]
            {
                new PatternRule(PatternKind.Static, 0, 1.5f),
                new PatternRule(PatternKind.Pulse, 0, 2.5f),
                new PatternRule(PatternKind.Slider, 20, 0.8f),
                new PatternRule(PatternKind.Narrow, 50, 0.5f),
            },
            SliderSpeed = 2.2f, PulseAmount = 0.3f, PulseHz = 0.75f, NarrowAmount = 0.28f,
            CoinMultiplier = 2f, PassesPerCoin = 2, NearMissBonus = 1,
        };
    }

    private static LevelRules NeonHiveRules()
    {
        return new LevelRules
        {
            StartSpeed = 12.5f, Acceleration = 0.9f, MaxSpeed = 20f,
            GapStart = 1.95f, GapMin = 1.5f, SpacingStart = 7.6f, SpacingMin = 6.6f, RampScore = 70, MaxLateralStep = 2.2f,
            Patterns = new[]
            {
                new PatternRule(PatternKind.Static, 0, 1.5f),
                new PatternRule(PatternKind.Slider, 0, 1f),
                new PatternRule(PatternKind.Zigzag, 10, 1.2f),
                new PatternRule(PatternKind.Narrow, 15, 1f),
                new PatternRule(PatternKind.Pulse, 40, 0.6f),
            },
            SliderSpeed = 2.8f, PulseAmount = 0.25f, PulseHz = 1.1f, ZigzagRows = 3, ZigzagSpacing = 0.55f, NarrowAmount = 0.25f,
            CoinMultiplier = 2.5f, PassesPerCoin = 2, NearMissBonus = 1,
        };
    }

    // =====================================================================
    // Generated art
    // =====================================================================

    private static void PaintArt()
    {
        Section("Art (" + GeneratedFolder + ")");
        // Generated art is always repainted (it's deterministic); only definitions keep your edits.
        Paint("Deep Space Background.png", 512, 1024, SpaceBackground);
        Paint("Neon Hive Background.png", 512, 1024, HiveBackground);
        Paint("Deep Space Poster.png", 512, 512, SpacePoster);
        Paint("Neon Hive Poster.png", 512, 512, HivePoster);
        Paint("Deep Space Bar.png", BarW, BarH, SpaceBar);
        Paint("Neon Hive Bar.png", BarW, BarH, HiveBar);
        Paint("Bar Glow.png", BarW, BarH, BarGlowPixel);
    }

    /// <summary>Import settings, then the prefabs that use the textures.</summary>
    private static void ConfigureImports()
    {
        ImportAsTexture(GeneratedFolder + "/Deep Space Background.png");
        ImportAsTexture(GeneratedFolder + "/Neon Hive Background.png");
        ImportAsSprite(GeneratedFolder + "/Deep Space Poster.png", 512);
        ImportAsSprite(GeneratedFolder + "/Neon Hive Poster.png", 512);
        ImportAsSprite(GeneratedFolder + "/Deep Space Bar.png", 2048);
        ImportAsSprite(GeneratedFolder + "/Neon Hive Bar.png", 2048);
        ImportAsSprite(GeneratedFolder + "/Bar Glow.png", 2048);

        Sprite glow = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedFolder + "/Bar Glow.png");
        MakeBackground("Assets/Prefabs/Models/Textures/World Of Color.prefab", "Deep Space Background");
        MakeBackground("Assets/Prefabs/Models/Textures/World Of Color.prefab", "Neon Hive Background");
        // World of Color's bars (Blcok Group 1); "Blcok Group" is Hell's fire bars.
        MakeBlock("Deep Space Block", new[] { Hex("#9C8CFF"), Hex("#7FD8FF"), Hex("#C9B6FF"), Hex("#8CFFE6") },
            AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedFolder + "/Deep Space Bar.png"), glow, Hex("#7B5CFF", 0.75f));
        MakeBlock("Neon Hive Block", new[] { Hex("#FF2BD6"), Hex("#00F0FF"), Hex("#FFE600"), Hex("#B266FF") },
            AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedFolder + "/Neon Hive Bar.png"), glow, Hex("#FF2BD6", 0.6f));
        MakeParticles("Assets/Levels/Iceland/Snow.prefab", "Deep Space Dust", Hex("#E3E8FF"), Hex("#B388FF"));
        MakeParticles("Assets/Levels/World Of Color/ColorSparks.prefab", "Neon Hive Embers", Hex("#FF2BD6"), Hex("#00F0FF"));
    }

    private static void MakeBackground(string sourcePrefab, string name)
    {
        string prefabPath = GeneratedFolder + "/" + name + ".prefab";
        if (File.Exists(prefabPath)) { Line("  kept " + prefabPath); return; }
        if (!AssetDatabase.CopyAsset(sourcePrefab, prefabPath)) { Line("  FAILED to copy " + sourcePrefab); return; }

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(GeneratedFolder + "/" + name + ".png");
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            root.name = name;
            var renderer = root.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                var material = new Material(renderer.sharedMaterial) { name = name, mainTexture = tex };
                string matPath = GeneratedFolder + "/" + name + ".mat";
                AssetDatabase.CreateAsset(material, matPath);
                renderer.sharedMaterial = material;
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Line("  made " + prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void MakeBlock(string name, Color[] palette, Sprite body, Sprite glow, Color glowColor)
    {
        const string source = "Assets/Prefabs/Models/Blocks/Blcok Group 1.prefab";
        string prefabPath = GeneratedFolder + "/" + name + ".prefab";
        if (File.Exists(prefabPath)) AssetDatabase.DeleteAsset(prefabPath);   // rebuilt from scratch each time
        if (!AssetDatabase.CopyAsset(source, prefabPath)) { Line("  FAILED to copy " + source); return; }

        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            root.name = name;
            Blocks blocks = root.GetComponent<Blocks>();
            if (blocks != null) blocks.Colors = palette;
            // The original bars animate their back layer's colour; these have their own look.
            foreach (Animator a in root.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(a);
            foreach (SpriteRenderer r in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                bool isBody = r.GetComponent<BlockColor>() != null;
                r.sprite = isBody ? body : glow;
                r.color = isBody ? Color.white : glowColor;
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Line("  made " + prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void MakeParticles(string sourcePrefab, string name, Color a, Color b)
    {
        string prefabPath = GeneratedFolder + "/" + name + ".prefab";
        if (File.Exists(prefabPath)) AssetDatabase.DeleteAsset(prefabPath);
        if (!AssetDatabase.CopyAsset(sourcePrefab, prefabPath)) { Line("  FAILED to copy " + sourcePrefab); return; }

        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            root.name = name;
            foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                main.startColor = new ParticleSystem.MinMaxGradient(a, b);
                ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
                if (col.enabled)
                {
                    var g = new Gradient();
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                              new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
                    col.color = new ParticleSystem.MinMaxGradient(g);
                }
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Line("  made " + prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // ---- Painters (pixel functions, origin bottom-left) ------------------------------------

    private delegate Color Painter(int x, int y, int w, int h);

    private static void Paint(string file, int w, int h, Painter painter)
    {
        string path = GeneratedFolder + "/" + file;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = painter(x, y, w, h);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        Line("  painted " + path);
    }

    private static Color SpaceBackground(int x, int y, int w, int h)
    {
        float u = x / (float)w, v = y / (float)h;
        Color deep = Hex("#04051A"), mid = Hex("#0B0F33");
        Color c = Color.Lerp(deep, mid, 0.5f + 0.5f * Mathf.Sin(v * Mathf.PI * 2f));
        float n1 = Fbm(u * 3f, v * 6f, 3, 6, 11);
        float n2 = Fbm(u * 5f + 7f, v * 10f, 5, 10, 23);
        c = Color.Lerp(c, Hex("#4B2A8A"), Smooth(0.5f, 0.85f, n1) * 0.55f);
        c = Color.Lerp(c, Hex("#1E5AA8"), Smooth(0.55f, 0.9f, n2) * 0.35f);
        c += Stars(x, y, w, h, 31, 0.0045f) * new Color(0.95f, 0.97f, 1f);
        c.a = 1f;
        return c;
    }

    private static Color HiveBackground(int x, int y, int w, int h)
    {
        float v = y / (float)h;
        Color c = Color.Lerp(Hex("#0A0514"), Hex("#140A2A"), 0.5f + 0.5f * Mathf.Sin(v * Mathf.PI * 2f));
        // Pointy hex tiling, 6 rows per texture height so it tiles vertically.
        float scale = h / (6f * Mathf.Sqrt(3f));
        Vector2 p = new Vector2(x / scale, y / scale);
        Vector2 cell;
        float edge = HexEdge(p, out cell);                 // 0 at the edge, 0.5 at the centre
        int row = Mathf.RoundToInt(cell.y / (Mathf.Sqrt(3f) * 0.5f));
        int col = Mathf.RoundToInt(cell.x * 2f);
        float hash = Hash(((col % 64) + 64) % 64, ((row % 12) + 12) % 12, 5);
        Color line = hash < 0.5f ? Hex("#FF2BD6") : Hex("#00F0FF");
        float glow = Mathf.Exp(-edge * 38f) * 0.9f + Mathf.Exp(-edge * 9f) * 0.18f;
        c = Color.Lerp(c, line, Mathf.Clamp01(glow) * (0.35f + 0.4f * hash));
        if (hash > 0.88f) c = Color.Lerp(c, line, 0.10f);   // a few lit cells
        c.a = 1f;
        return c;
    }

    private static Color SpacePoster(int x, int y, int w, int h)
    {
        Color c = SpaceBackground(x, y * 2, w, h * 2);
        // Planet with rim light and a ring.
        Vector2 p = new Vector2(x - w * 0.62f, y - h * 0.42f);
        float r = w * 0.27f;
        float d = p.magnitude;
        if (d < r)
        {
            float k = d / r;
            Color body = Color.Lerp(Hex("#6A4CFF"), Hex("#1B1450"), Mathf.Clamp01((p.x + p.y) / (2f * r) + 0.5f));
            body = Color.Lerp(body, Hex("#B9F3FF"), Mathf.Pow(k, 8f) * 0.8f);
            c = Color.Lerp(c, body, Mathf.Clamp01((r - d) * 1.5f));
        }
        float ry = p.y * 3.2f - p.x * 0.9f;
        float ring = Mathf.Abs(Mathf.Sqrt(p.x * p.x + ry * ry) - r * 1.55f);
        bool behind = d < r && ry > 0f;
        if (!behind) c = Color.Lerp(c, Hex("#D6C8FF"), Mathf.Clamp01(1f - ring / 5f) * 0.75f);
        c.a = 1f;
        return c;
    }

    // ---- Bars ---------------------------------------------------------------------------
    // Same canvas as the original bar art (about 1280 x 430 px at 100 px/unit): the bar body is
    // 11 x 2 units in the middle (the collider), the margin holds glow and detail.
    // Bodies are painted light so the row's random tint (Blocks.Colors) colours them.

    private const int BarW = 1280, BarH = 448;
    private const float BodyHalfW = 548f, BodyHalfH = 96f;

    private static float BarDistance(int x, int y, float radius)
    {
        return RoundedRect(x + 0.5f - BarW * 0.5f, y + 0.5f - BarH * 0.5f, BodyHalfW, BodyHalfH, radius);
    }

    private static Color SpaceBar(int x, int y, int w, int h)
    {
        float d = BarDistance(x, y, 46f);
        float v = (y + 0.5f - h * 0.5f) / BodyHalfH;               // -1 bottom .. 1 top
        float u = (x + 0.5f - w * 0.5f) / BodyHalfW;               // -1 left .. 1 right

        // Faceted crystal: vertical light falloff plus diagonal facets.
        float shade = Mathf.Lerp(0.55f, 1f, (v + 1f) * 0.5f);
        float facet = Mathf.Repeat(u * 6f + v * 1.4f, 1f);
        shade += (facet < 0.5f ? 0.07f : -0.05f);
        shade += 0.18f * Mathf.Exp(-Mathf.Abs(v - 0.55f) * 9f);  // highlight band near the top
        // Tiny stars inside the slab.
        float star = Hash(x / 6, y / 6, 77) > 0.985f ? 0.5f : 0f;
        float g = Mathf.Clamp01(shade + star);

        float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 4f) / 4f);     // bright 4 px rim just inside the edge
        g = Mathf.Max(g, rim);
        float body = Mathf.Clamp01(0.5f - d);
        float halo = d > 0f ? 0.35f * Mathf.Exp(-d / 14f) : 0f;
        float a = Mathf.Clamp01(body + halo);
        return new Color(g, g, g, a);
    }

    private static Color HiveBar(int x, int y, int w, int h)
    {
        float d = BarDistance(x, y, 18f);
        // Dark panel with a faint hex pattern, then two neon edge lines.
        Vector2 cell;
        float hex = HexEdge(new Vector2(x / 26f, y / 26f), out cell);
        float fill = 0.16f + 0.18f * Mathf.Exp(-hex * 30f);
        float outer = Mathf.Clamp01(1f - Mathf.Abs(d + 6f) / 5f);
        float inner = Mathf.Clamp01(1f - Mathf.Abs(d + 24f) / 2.2f) * 0.6f;
        // Brighter caps at both ends, where the gap is.
        float u = Mathf.Abs((x + 0.5f - w * 0.5f) / BodyHalfW);
        float cap = Smooth(0.86f, 1f, u) * 0.35f;
        float g = Mathf.Clamp01(Mathf.Max(fill + cap, Mathf.Max(outer, inner)));
        float body = Mathf.Clamp01(0.5f - d);
        float halo = d > 0f ? 0.55f * Mathf.Exp(-d / 10f) : 0f;
        return new Color(g, g, g, Mathf.Clamp01(body + halo));
    }

    /// <summary>Soft glow behind a bar (white; the prefab tints it).</summary>
    private static Color BarGlowPixel(int x, int y, int w, int h)
    {
        float d = BarDistance(x, y, 70f);
        float a = d <= 0f ? 0.55f : 0.55f * Mathf.Exp(-d / 38f);
        return new Color(1f, 1f, 1f, a);
    }

    private static float RoundedRect(float x, float y, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(x) - hx + r, qy = Mathf.Abs(y) - hy + r;
        float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    private static Color HivePoster(int x, int y, int w, int h)
    {
        Color c = HiveBackground(x, y * 2, w, h * 2);
        Vector2 p = new Vector2((x - w * 0.5f) / (w * 0.32f), (y - h * 0.5f) / (w * 0.32f));
        float hex = HexDistance(p);
        float glow = Mathf.Exp(-Mathf.Abs(hex - 0.5f) * 40f) + 0.25f * Mathf.Exp(-Mathf.Abs(hex - 0.5f) * 8f);
        c = Color.Lerp(c, Hex("#FFE600"), Mathf.Clamp01(glow) * 0.85f);
        c.a = 1f;
        return c;
    }

    // ---- Noise and shapes ----------------------------------------------------------------

    /// <summary>GLSL-style smoothstep: 0 below edge0, 1 above edge1. (Mathf.SmoothStep interpolates instead.)</summary>
    private static float Smooth(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    /// <summary>Value noise that wraps every (px, py) lattice cells.</summary>
    private static float Noise(float x, float y, int px, int py, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        float sx = fx * fx * (3f - 2f * fx), sy = fy * fy * (3f - 2f * fy);
        Func<int, int, float> at = (ix, iy) => Hash(((ix % px) + px) % px, ((iy % py) + py) % py, seed);
        float a = Mathf.Lerp(at(x0, y0), at(x0 + 1, y0), sx);
        float b = Mathf.Lerp(at(x0, y0 + 1), at(x0 + 1, y0 + 1), sx);
        return Mathf.Lerp(a, b, sy);
    }

    private static float Fbm(float x, float y, int px, int py, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        for (int o = 0; o < 4; o++)
        {
            int f = 1 << o;
            sum += Noise(x * f, y * f, px * f, py * f, seed + o * 17) * amp;
            norm += amp;
            amp *= 0.5f;
        }
        return sum / norm;
    }

    /// <summary>Sparse stars on a pixel grid, wrapping vertically.</summary>
    private static float Stars(int x, int y, int w, int h, int seed, float density)
    {
        const int cell = 8;
        float best = 0f;
        for (int oy = -1; oy <= 1; oy++)
        {
            for (int ox = -1; ox <= 1; ox++)
            {
                int cx = x / cell + ox, cy = y / cell + oy;
                int rows = h / cell;
                int wy = ((cy % rows) + rows) % rows;
                if (Hash(cx, wy, seed) > density * cell * cell) continue;
                float sx = cx * cell + Hash(cx, wy, seed + 1) * cell;
                float sy = cy * cell + Hash(cx, wy, seed + 2) * cell;
                float size = 0.6f + Hash(cx, wy, seed + 3) * 1.4f;
                float dx = x - sx, dy = y - sy;
                float b = Mathf.Exp(-(dx * dx + dy * dy) / (size * size)) * (0.5f + 0.5f * Hash(cx, wy, seed + 4));
                best = Mathf.Max(best, b);
            }
        }
        return best;
    }

    private static float HexDistance(Vector2 p)
    {
        p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
        return Mathf.Max(Vector2.Dot(p, new Vector2(0.5f, 0.8660254f)), p.x);
    }

    /// <summary>Distance to the nearest hex edge (0 = on an edge) and that hex's centre.</summary>
    private static float HexEdge(Vector2 p, out Vector2 centre)
    {
        Vector2 r = new Vector2(1f, Mathf.Sqrt(3f));
        Vector2 half = r * 0.5f;
        Vector2 a = Mod(p, r) - half;
        Vector2 b = Mod(p - half, r) - half;
        Vector2 local = a.sqrMagnitude < b.sqrMagnitude ? a : b;
        centre = p - local;
        return 0.5f - HexDistance(local);
    }

    private static Vector2 Mod(Vector2 a, Vector2 m)
    {
        return new Vector2(a.x - m.x * Mathf.Floor(a.x / m.x), a.y - m.y * Mathf.Floor(a.y / m.y));
    }

    // =====================================================================
    // Asset helpers
    // =====================================================================

    private static void ImportAsTexture(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Default;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 1024;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
    }

    private static void ImportAsSprite(string path, int maxSize)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.spritePixelsPerUnit = 100;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = maxSize;
        importer.SaveAndReimport();
    }

    private static LevelDefinition LoadOrCreate(string path, out bool created)
    {
        LevelDefinition def = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
        created = def == null;
        if (created)
        {
            def = ScriptableObject.CreateInstance<LevelDefinition>();
            AssetDatabase.CreateAsset(def, path);
        }
        return def;
    }

    private static void Fill<T>(ref T field, T value, string what) where T : UnityEngine.Object
    {
        if (field != null) return;
        field = value;
        Line("  " + what + ": " + (value != null ? AssetDatabase.GetAssetPath(value) : "(missing)"));
    }

    private static T At<T>(T[] array, int index) where T : UnityEngine.Object
    {
        return array != null && index >= 0 && index < array.Length ? array[index] : null;
    }

    private static Color Hex(string hex)
    {
        Color c;
        ColorUtility.TryParseHtmlString(hex, out c);
        return c;
    }

    private static Color Hex(string hex, float alpha)
    {
        Color c = Hex(hex);
        c.a = alpha;
        return c;
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static void Section(string title) { _report.AppendLine(); _report.AppendLine("== " + title); }
    private static void Line(string text) { _report.AppendLine(text); }

    private static void WriteReport()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, _report.ToString());
    }
}
