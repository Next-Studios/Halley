using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Level backgrounds and bars painted from CC0 textures (Assets/Art/External,
/// see LICENSES.md), so all five levels share one level of finish:
///   background  source texture graded to the level's palette; per-pixel only, so it stays seamless
///   bars        the level's texture inside a rounded bar with bevel light, rim and glow
/// Called by Halley > Build Levels. Each level is done once (ArtVersion); the
/// original prefabs are left untouched, only the definition's references change.
/// </summary>
public static class LevelArt
{
    private const int Version = 2;
    private const string Ext = "Assets/Art/External/";
    private const string BarSourcePrefab = "Assets/Prefabs/Models/Blocks/Blcok Group 1.prefab";
    private const string BackgroundSourcePrefab = "Assets/Prefabs/Models/Textures/World Of Color.prefab";

    // Bar canvas matches the original bar art (~1280x430 px at 100 px/unit): body is the 11x2 collider.
    private const int BarW = 1280, BarH = 448;
    private const float HalfW = 548f, HalfH = 96f, Radius = 44f;

    private class Recipe
    {
        public string Name;
        public string Background;           // source under Art/External
        public string BackgroundOverlay;    // optional second layer, added (starfield)
        public Func<Color, Color> GradeBackground;
        public string BarTexture;
        public Func<Color, float, float, Color> GradeBar;   // (texel, u -1..1, v -1..1)
        public Color Rim;
        public float SnowCap;               // 0 = none
        public Color[] Palette;             // null = keep the prefab's palette
        public float TexScale = 300f;      // bar pixels per texture tile
        public Color Glow;
    }

    private static Recipe For(int index)
    {
        switch (index)
        {
            case 0: return new Recipe
            {
                Name = "World of Color",
                Background = "ScreamingBrain/Abstract_26.png",
                GradeBackground = c => Grade(c, 0.5f, 1.15f, 1.05f, new Color(0.25f, 0.2f, 0.45f), 0.15f),
                BarTexture = "ScreamingBrain/Abstract_08.png",
                GradeBar = (c, u, v) => { float l = Lum(c); return Gray(0.55f + 0.45f * l); },   // glossy, tinted by the row colour
                Rim = Color.white, Palette = null, Glow = new Color(1f, 1f, 1f, 0.45f),
            };
            case 1: return new Recipe
            {
                Name = "Hell",
                Background = "ambientCG/Lava001_Color.jpg",
                GradeBackground = c => Grade(c, 0.62f, 1.25f, 1.1f, new Color(0.35f, 0.04f, 0.02f), 0.12f),
                BarTexture = "ambientCG/Lava004_Color.jpg",
                GradeBar = (c, u, v) => Grade(c, 1.15f, 1.2f, 1.1f, Color.black, 0f),
                Rim = new Color(1f, 0.85f, 0.45f),
                Palette = new[] { Color.white, new Color(1f, 0.93f, 0.85f), new Color(1f, 0.88f, 0.78f) },
                Glow = new Color(1f, 0.4f, 0.08f, 0.6f),
            };
            case 2: return new Recipe
            {
                Name = "Iceland",
                Background = "ambientCG/Ice003_Color.jpg",   // cracked lake ice, brightened to a pale icy blue
                GradeBackground = c => Grade(c, 1.75f, 1.05f, 0.7f, new Color(0.72f, 0.88f, 1f), 0.5f),
                BarTexture = "ambientCG/Ice003_Color.jpg",
                GradeBar = (c, u, v) => Grade(c, 1.35f, 1.15f, 1.1f, new Color(0.55f, 0.85f, 1f), 0.3f),
                Rim = new Color(0.85f, 0.97f, 1f), SnowCap = 1f,
                Palette = new[] { Color.white, new Color(0.9f, 0.96f, 1f), new Color(0.85f, 0.93f, 1f) },
                Glow = new Color(0.45f, 0.75f, 1f, 0.55f),
            };
            case 3: return new Recipe
            {
                Name = "Deep Space",
                Background = "ScreamingBrain/PurpleNebula_6.png",
                BackgroundOverlay = "ScreamingBrain/Starfield_8.png",
                GradeBackground = c => Grade(c, 1.05f, 1.1f, 1.05f, Color.black, 0f),
                BarTexture = "ScreamingBrain/BlueNebula_8.png",
                GradeBar = (c, u, v) =>
                {
                    float facet = Mathf.Repeat(u * 2.5f + v * 0.9f, 1f) < 0.5f ? 0.022f : -0.016f;   // crystal facets
                    return Grade(c, 1.4f, 1.2f, 1.1f, new Color(0.7f, 0.6f, 1f), 0.2f) + new Color(facet, facet, facet, 0f);
                },
                Rim = new Color(0.85f, 0.8f, 1f),
                TexScale = 700f,   // the nebula repeats visibly at smaller scales
                Palette = new[] { Color.white, new Color(0.92f, 0.9f, 1f), new Color(0.88f, 0.95f, 1f) },
                Glow = new Color(0.55f, 0.4f, 1f, 0.6f),
            };
            case 4: return new Recipe
            {
                Name = "Neon Hive",
                Background = "ambientCG/Tiles072_Color.jpg",
                GradeBackground = c =>
                {
                    Color g = Grade(c, 0.55f, 1.3f, 0.8f, new Color(0.45f, 0.2f, 0.75f), 0.5f);
                    float hi = Mathf.Pow(Lum(c), 3f);                                          // grout lines catch neon light
                    return Color.Lerp(g, new Color(1f, 0.17f, 0.84f), Mathf.Clamp01(hi * 1.6f) * 0.5f);
                },
                BarTexture = "ambientCG/Tiles072_Color.jpg",
                GradeBar = (c, u, v) => Grade(c, 1.6f, 1.5f, 0.6f, new Color(0.6f, 0.45f, 0.9f), 0.45f),   // violet hex panel; the row colour tints it, the rim glows
                Rim = Color.white,
                Palette = null,   // keep the neon palette: it colours the rim, the dark panel stays dark
                Glow = new Color(1f, 0.17f, 0.84f, 0.55f),
            };
            default: return null;
        }
    }

    public static void Apply(LevelDefinition def, int index, string folder, Action<string> log)
    {
        Recipe r = For(index);
        if (def == null || r == null) return;
        if (def.ArtVersion >= Version)
        {
            // Art is kept, but the background material is always repaired: earlier builds cloned
            // World of Color's black Unlit/Color material, which drew the backgrounds solid black.
            if (def.BackgroundPrefab != null && FixBackgroundMaterial(def.BackgroundPrefab.GetComponentInChildren<Renderer>(true)))
                log("  repaired background material: " + def.DisplayName);
            log("  kept art: " + def.DisplayName);
            return;
        }

        string bgPng = folder + "/" + r.Name + " Background v2.png";
        string barPng = folder + "/" + r.Name + " Bar v2.png";
        string glowPng = folder + "/Bar Glow v2.png";

        Texture2D bg = LoadSource(r.Background);
        Texture2D barTex = LoadSource(r.BarTexture);
        if (bg == null || barTex == null) { log("  SKIPPED " + r.Name + ": source texture missing under " + Ext); return; }
        Texture2D overlay = r.BackgroundOverlay != null ? LoadSource(r.BackgroundOverlay) : null;
        Texture2D snow = r.SnowCap > 0f ? LoadSource("ambientCG/Snow010A_Color.jpg") : null;

        WriteBackground(bgPng, bg, overlay, r.GradeBackground);
        WriteBar(barPng, barTex, r);
        if (!File.Exists(glowPng)) WriteGlow(glowPng);
        UnityEngine.Object.DestroyImmediate(bg);
        UnityEngine.Object.DestroyImmediate(barTex);
        if (overlay != null) UnityEngine.Object.DestroyImmediate(overlay);
        if (snow != null) UnityEngine.Object.DestroyImmediate(snow);

        AssetDatabase.Refresh();
        ImportTexture(bgPng);
        ImportSprite(barPng);
        ImportSprite(glowPng);

        GameObject bgPrefab = MakeBackground(folder, r.Name, AssetDatabase.LoadAssetAtPath<Texture2D>(bgPng));
        GameObject barPrefab = MakeBars(folder, r, AssetDatabase.LoadAssetAtPath<Sprite>(barPng), AssetDatabase.LoadAssetAtPath<Sprite>(glowPng));
        if (bgPrefab != null) def.BackgroundPrefab = bgPrefab;
        if (barPrefab != null) def.BlockPrefab = barPrefab;
        def.ArtVersion = Version;
        EditorUtility.SetDirty(def);
        log("  art: " + r.Name + " -> background " + r.Background + ", bars " + r.BarTexture);
    }

    // ---- Painting ------------------------------------------------------------------------------

    private static void WriteBackground(string path, Texture2D src, Texture2D overlay, Func<Color, Color> grade)
    {
        int w = src.width, h = src.height;
        var outTex = new Texture2D(w, h, TextureFormat.RGB24, false);
        Color[] px = src.GetPixels();
        Color[] ov = overlay != null ? Resample(overlay, w, h) : null;
        for (int i = 0; i < px.Length; i++)
        {
            Color c = grade(px[i]);
            if (ov != null) c += ov[i];
            c.a = 1f;
            px[i] = Clamp(c);
        }
        outTex.SetPixels(px);
        outTex.Apply();
        File.WriteAllBytes(path, outTex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(outTex);
    }

    private static void WriteBar(string path, Texture2D src, Recipe r)
    {
        var outTex = new Texture2D(BarW, BarH, TextureFormat.RGBA32, false);
        var px = new Color[BarW * BarH];
        Texture2D snow = r.SnowCap > 0f ? LoadSource("ambientCG/Snow010A_Color.jpg") : null;

        for (int y = 0; y < BarH; y++)
        {
            for (int x = 0; x < BarW; x++)
            {
                float lx = x + 0.5f - BarW * 0.5f, ly = y + 0.5f - BarH * 0.5f;
                float d = RoundedRect(lx, ly, HalfW, HalfH, Radius);
                float u = lx / HalfW, v = ly / HalfH;

                // Snow cap sits on top of the bar with a wavy lower edge (Iceland).
                float capEdge = HalfH - 26f - 10f * Mathf.Sin(lx * 0.035f) - 6f * Mathf.Sin(lx * 0.091f + 1.3f);
                float capD = snow != null ? Mathf.Max(RoundedRect(lx, ly - 8f, HalfW + 6f, HalfH + 8f, Radius + 8f), capEdge - ly) : 9999f;

                if (d > 0f && capD > 0f) { px[y * BarW + x] = new Color(1f, 1f, 1f, 0f); continue; }

                Color tex = src.GetPixelBilinear(x / r.TexScale, y / r.TexScale);
                Color c = r.GradeBar(tex, u, v);

                // Bevel light: top brighter, bottom darker, a soft highlight band.
                float shade = Mathf.Lerp(0.72f, 1.1f, (v + 1f) * 0.5f);
                c = c * shade + new Color(1f, 1f, 1f, 0f) * (0.18f * Mathf.Exp(-Mathf.Abs(v - 0.62f) * 7f));
                // Bright rim just inside the edge.
                float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 4f) / 4f);
                c = Color.Lerp(c, r.Rim, rim * 0.9f);
                // Darker inner border for depth.
                float inner = Mathf.Clamp01(1f - Mathf.Abs(d + 13f) / 5f) * 0.25f;
                c = c * (1f - inner);

                if (snow != null && capD <= 0f)
                {
                    Color s = snow.GetPixelBilinear(x / 220f, y / 220f) * 1.08f;
                    float shadeCap = Mathf.Lerp(0.9f, 1.05f, Mathf.Clamp01((ly - capEdge) / 30f));
                    float capRim = Mathf.Clamp01(1f - Mathf.Abs(capD + 2.5f) / 2.5f);
                    c = Color.Lerp(s * shadeCap, new Color(0.75f, 0.87f, 1f), capRim * 0.6f);
                    d = Mathf.Min(d, capD);
                }
                c.a = Mathf.Clamp01(0.5f - Mathf.Min(d, capD));
                px[y * BarW + x] = Clamp(c);
            }
        }
        if (snow != null) UnityEngine.Object.DestroyImmediate(snow);
        outTex.SetPixels(px);
        outTex.Apply();
        File.WriteAllBytes(path, outTex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(outTex);
    }

    private static void WriteGlow(string path)
    {
        var tex = new Texture2D(BarW, BarH, TextureFormat.RGBA32, false);
        var px = new Color[BarW * BarH];
        for (int y = 0; y < BarH; y++)
            for (int x = 0; x < BarW; x++)
            {
                float d = RoundedRect(x + 0.5f - BarW * 0.5f, y + 0.5f - BarH * 0.5f, HalfW, HalfH, 70f);
                float a = d <= 0f ? 0.6f : 0.6f * Mathf.Exp(-d / 40f);
                px[y * BarW + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    // ---- Prefabs --------------------------------------------------------------------------------

    private static GameObject MakeBackground(string folder, string name, Texture2D tex)
    {
        string prefabPath = folder + "/" + name + " Background v2.prefab";
        if (!File.Exists(prefabPath) && !AssetDatabase.CopyAsset(BackgroundSourcePrefab, prefabPath)) return null;
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            root.name = name + " Background";
            var renderer = root.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                string matPath = folder + "/" + name + " Background v2.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(renderer.sharedMaterial) { name = name + " Background v2" };
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                renderer.sharedMaterial = mat;
                FixBackgroundMaterial(renderer);
                mat.mainTexture = tex;
                // The plane is 10 x 12 units: repeat vertically so texels stay square.
                mat.mainTextureScale = new Vector2(1f, 1.2f);
                EditorUtility.SetDirty(mat);
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
    }

    private static GameObject MakeBars(string folder, Recipe r, Sprite body, Sprite glow)
    {
        string prefabPath = folder + "/" + r.Name + " Block v2.prefab";
        if (File.Exists(prefabPath)) AssetDatabase.DeleteAsset(prefabPath);
        if (!AssetDatabase.CopyAsset(BarSourcePrefab, prefabPath)) return null;
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            root.name = r.Name + " Block";
            Blocks blocks = root.GetComponent<Blocks>();
            if (blocks != null && r.Palette != null) blocks.Colors = r.Palette;
            if (blocks != null && r.Name == "Neon Hive")
                blocks.Colors = new[] { new Color(1f, 0.17f, 0.84f), new Color(0f, 0.94f, 1f), new Color(1f, 0.9f, 0f), new Color(0.7f, 0.4f, 1f) };
            foreach (Animator a in root.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(a);
            foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                bool isBody = sr.GetComponent<BlockColor>() != null;
                sr.sprite = isBody ? body : glow;
                sr.color = isBody ? Color.white : r.Glow;
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
    }

    /// <summary>
    /// Makes a background material draw its texture at full brightness: an opaque unlit texture
    /// shader for the active pipeline and a white tint. Keeps the texture, tiling and offset.
    /// Returns true when something had to change.
    /// </summary>
    private static bool FixBackgroundMaterial(Renderer renderer)
    {
        Material mat = renderer != null ? renderer.sharedMaterial : null;
        if (mat == null) return false;
        bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
        Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Texture");
        if (shader == null) return false;

        Texture tex = mat.mainTexture;
        Vector2 scale = mat.mainTextureScale, offset = mat.mainTextureOffset;
        bool changed = mat.shader != shader;
        if (changed)
        {
            mat.shader = shader;
            mat.mainTexture = tex;
            mat.mainTextureScale = scale;
            mat.mainTextureOffset = offset;
        }
        foreach (string prop in new[] { "_Color", "_BaseColor" })
        {
            if (!mat.HasProperty(prop) || mat.GetColor(prop) == Color.white) continue;
            mat.SetColor(prop, Color.white);
            changed = true;
        }
        if (changed) EditorUtility.SetDirty(mat);
        return changed;
    }

    // ---- Helpers ------------------------------------------------------------------------------

    /// <summary>Reads a source image from disk (no dependency on its import settings).</summary>
    private static Texture2D LoadSource(string relative)
    {
        string path = Ext + relative;
        if (!File.Exists(path)) return null;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        tex.LoadImage(File.ReadAllBytes(path));
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    private static Color[] Resample(Texture2D src, int w, int h)
    {
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = src.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
        return px;
    }

    /// <summary>Exposure, contrast and saturation, then a tint blend.</summary>
    private static Color Grade(Color c, float exposure, float contrast, float saturation, Color tint, float tintAmount)
    {
        c *= exposure;
        c = new Color((c.r - 0.5f) * contrast + 0.5f, (c.g - 0.5f) * contrast + 0.5f, (c.b - 0.5f) * contrast + 0.5f, c.a);
        float l = Lum(c);
        c = new Color(l + (c.r - l) * saturation, l + (c.g - l) * saturation, l + (c.b - l) * saturation, c.a);
        if (tintAmount > 0f)
        {
            Color tinted = new Color(tint.r * (0.4f + l), tint.g * (0.4f + l), tint.b * (0.4f + l), c.a);
            c = Color.Lerp(c, tinted, tintAmount);
        }
        return Clamp(c);
    }

    private static float Lum(Color c) { return c.r * 0.299f + c.g * 0.587f + c.b * 0.114f; }
    private static Color Gray(float v) { return new Color(v, v, v, 1f); }
    private static Color Clamp(Color c) { return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), Mathf.Clamp01(c.a)); }

    private static float RoundedRect(float x, float y, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(x) - hx + r, qy = Mathf.Abs(y) - hy + r;
        float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    private static void ImportTexture(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Default;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.mipmapEnabled = true;
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();
    }

    private static void ImportSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
    }
}
