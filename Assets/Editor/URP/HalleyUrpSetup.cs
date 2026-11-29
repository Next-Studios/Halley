using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Halley > Rendering > Switch to URP
///   Moves the project off the deprecated Built-in Render Pipeline:
///   1. Creates Assets/Settings/Rendering/HalleyURP (+ _Renderer) and assigns it in
///      Graphics settings and every Quality level.
///   2. Converts the project's materials from a snapshot taken before each change:
///        Unlit/Texture             -> URP Unlit (opaque)
///        Unlit/Transparent etc.    -> URP Unlit (transparent)
///        Legacy particle additive  -> URP Particles/Unlit (additive)
///        Legacy particle alpha     -> URP Particles/Unlit (alpha)
///      Texture, tint, tiling and offset are copied over and read back.
///   3. Replaces Unity's built-in Default-Particle material on particle renderers
///      (it goes magenta on URP) with Assets/Settings/Rendering/HalleyDefaultParticle.
///   4. Camera: URP camera data with post-processing on; the old Built-in image
///      effects (Blur/BlurOptimized) are disabled, since URP doesn't run them.
///      The menu blur is done by a URP Volume instead (LevelPostFx).
///   5. Writes runtime materials to Assets/Resources/Halley/Rendering
///      (Additive, SoftAlpha) used by trails and effects.
///   Report: Logs/HalleyURP.txt. Commit or back up first; this changes project settings.
/// </summary>
public static class HalleyUrpSetup
{
    private const string Folder = "Assets/Settings/Rendering";
    private const string RuntimeFolder = "Assets/Resources/Halley/Rendering";
    private const string AssetPath = Folder + "/HalleyURP.asset";
    private const string RendererPath = Folder + "/HalleyURP_Renderer.asset";
    private const string DefaultParticlePath = Folder + "/HalleyDefaultParticle.mat";
    private const string PostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
    private const string ReportPath = "Logs/HalleyURP.txt";

    private static StringBuilder _report;

    [MenuItem("Halley/Rendering/Switch to URP", false, 60)]
    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Halley URP", "Stop Play Mode first.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Switch to URP",
            "This assigns a URP asset in Graphics and Quality settings and converts the project's materials.\n\nMake sure your work is committed (git) first.",
            "Switch", "Cancel")) return;

        _report = new StringBuilder("Halley URP switch  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n");
        EnsureFolder(Folder);
        EnsureFolder(RuntimeFolder);

        UniversalRenderPipelineAsset asset = SetupPipelineAsset();
        if (asset == null) { Write(); return; }
        AssignPipeline(asset);
        ConvertMaterials();
        Material defaultParticle = CreateDefaultParticleMaterial();
        ReplaceDefaultParticleMaterial(defaultParticle);
        CreateRuntimeMaterials();
        SetupCameras();

        AssetDatabase.SaveAssets();
        Verify(asset);
        Line("\nNext: save the scene (Ctrl+S), press Play, and check each level.");
        Write();
        Debug.Log("[Halley URP] Done. Save the scene, then press Play. Report: " + ReportPath);
    }

    // ---- 1-2. Pipeline asset -------------------------------------------------------------------

    private static UniversalRenderPipelineAsset SetupPipelineAsset()
    {
        Section("Pipeline asset");
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
        if (asset != null)
        {
            Line("Reusing " + AssetPath);
        }
        else
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
            AssetDatabase.CreateAsset(renderer, RendererPath);
            asset = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(asset, AssetPath);
            Line("Created " + AssetPath + " and " + RendererPath);
        }

        // A 2D sprite game: no shadows, HDR for bloom, light MSAA, depth texture for the menu blur.
        asset.supportsHDR = true;
        asset.msaaSampleCount = 2;
        asset.supportsCameraDepthTexture = true;
        asset.supportsCameraOpaqueTexture = false;
        asset.shadowDistance = 0f;
        asset.renderScale = 1f;
        EditorUtility.SetDirty(asset);

        var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (rendererData != null && rendererData.postProcessData == null)
        {
            rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
            EditorUtility.SetDirty(rendererData);
            Line("Assigned PostProcessData to the renderer.");
        }
        return asset;
    }

    private static void AssignPipeline(UniversalRenderPipelineAsset asset)
    {
        Section("Graphics and Quality");
        GraphicsSettings.defaultRenderPipeline = asset;
        int original = QualitySettings.GetQualityLevel();
        string[] names = QualitySettings.names;
        for (int i = 0; i < names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
            Line("  Quality " + i + " (" + names[i] + ") -> " + asset.name);
        }
        QualitySettings.SetQualityLevel(original, false);
        Line("Graphics default -> " + asset.name);
    }

    // ---- 2. Materials ----------------------------------------------------------------------------

    private class Snapshot
    {
        public Texture Tex;
        public Vector2 Scale = Vector2.one, Offset;
        public Color Tint = Color.white;
        public string Source;
    }

    private static void ConvertMaterials()
    {
        Section("Materials");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        Shader particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (unlit == null || particles == null) { Line("STOPPED: URP shaders not found. Is the URP package installed?"); return; }

        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith("Assets/TextMesh Pro/") || path.StartsWith(Folder) || path.StartsWith(RuntimeFolder)) continue;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null || mat.shader == null) continue;
            string src = mat.shader.name;

            // Snapshot first: after the shader changes, _MainTex may be gone.
            var snap = new Snapshot { Source = src };
            if (mat.HasProperty("_MainTex"))
            {
                snap.Tex = mat.GetTexture("_MainTex");
                snap.Scale = mat.GetTextureScale("_MainTex");
                snap.Offset = mat.GetTextureOffset("_MainTex");
            }
            if (mat.HasProperty("_TintColor")) snap.Tint = mat.GetColor("_TintColor") * 2f;   // legacy particles double the tint
            else if (mat.HasProperty("_Color")) snap.Tint = mat.GetColor("_Color");

            string target;
            if (src == "Unlit/Texture") { Convert(mat, unlit, snap, false, false); target = unlit.name + " (opaque)"; }
            else if (src.StartsWith("Unlit/")) { Convert(mat, unlit, snap, true, false); target = unlit.name + " (transparent)"; }
            else if (src.Contains("Particles/Additive") || src.Contains("Particles/~Additive")) { Convert(mat, particles, snap, true, true); target = particles.name + " (additive)"; }
            else if (src.Contains("Particles/")) { Convert(mat, particles, snap, true, false); target = particles.name + " (alpha)"; }
            else continue;   // already URP, sprites, UI or text: leave alone

            bool ok = mat.shader != null && target.StartsWith(mat.shader.name)
                      && (snap.Tex == null || mat.GetTexture("_BaseMap") == snap.Tex);
            Line((ok ? "  converted " : "  CHECK ") + path + ": " + src + " -> " + mat.shader.name + (ok ? "" : " (texture or shader did not stick)"));
        }
    }

    private static void Convert(Material mat, Shader shader, Snapshot snap, bool transparent, bool additive)
    {
        mat.shader = shader;
        mat.shaderKeywords = null;
        if (mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", snap.Tex);
            mat.SetTextureScale("_BaseMap", snap.Scale);
            mat.SetTextureOffset("_BaseMap", snap.Offset);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", snap.Tint);
        SetBlend(mat, transparent, additive);
        EditorUtility.SetDirty(mat);
    }

    /// <summary>URP surface/blend properties, then URP's own keyword and render-queue setup.</summary>
    private static void SetBlend(Material mat, bool transparent, bool additive)
    {
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", transparent ? 1f : 0f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);   // 0 Alpha, 2 Additive
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);                     // sprites and particles: both faces
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", transparent ? 0f : 1f);
        BaseShaderGUI.SetupMaterialBlendMode(mat);
    }

    private static Material CreateDefaultParticleMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(DefaultParticlePath);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "HalleyDefaultParticle" };
        mat.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
        SetBlend(mat, true, false);
        AssetDatabase.CreateAsset(mat, DefaultParticlePath);
        return mat;
    }

    private static void ReplaceDefaultParticleMaterial(Material replacement)
    {
        Section("Default particle material");
        Material builtin = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
        if (builtin == null || replacement == null) { Line("  skipped (built-in Default-Particle not found)"); return; }

        int fixedCount = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || !UsesMaterial(prefab, builtin)) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (HasMissingScripts(root))
                {
                    Line("  skipped " + path + " because it contains missing scripts");
                    continue;
                }

                int n = Swap(root, builtin, replacement);
                if (n == 0) continue;

                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved)
                {
                    Line("  could not save " + path);
                    continue;
                }

                fixedCount += n;
                Line("  " + path + ": " + n + " renderer(s)");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        Scene scene = SceneManager.GetActiveScene();
        int inScene = 0;
        foreach (GameObject root in scene.GetRootGameObjects()) inScene += Swap(root, builtin, replacement);
        if (inScene > 0) { EditorSceneManager.MarkSceneDirty(scene); Line("  open scene: " + inScene + " renderer(s)"); }
        Line("Replaced Default-Particle on " + (fixedCount + inScene) + " renderer(s).");
    }

    private static bool HasMissingScripts(GameObject root)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0) return true;
        return false;
    }

    private static bool UsesMaterial(GameObject root, Material mat)
    {
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            foreach (Material m in r.sharedMaterials) if (m == mat) return true;
        return false;
    }

    private static int Swap(GameObject root, Material from, Material to)
    {
        int n = 0;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++) if (mats[i] == from) { mats[i] = to; changed = true; }
            if (!changed) continue;
            Undo.RecordObject(r, "Switch to URP");
            r.sharedMaterials = mats;
            n++;
        }
        return n;
    }

    // ---- 5. Runtime materials ----------------------------------------------------------------------

    private static void CreateRuntimeMaterials()
    {
        Section("Runtime materials (" + RuntimeFolder + ")");
        MakeRuntime("Additive", true);
        MakeRuntime("SoftAlpha", false);
    }

    private static void MakeRuntime(string name, bool additive)
    {
        string path = RuntimeFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool created = mat == null;
        if (created) mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        mat.SetColor("_BaseColor", Color.white);
        SetBlend(mat, true, additive);
        if (created) AssetDatabase.CreateAsset(mat, path); else EditorUtility.SetDirty(mat);
        Line("  " + path + (additive ? " (additive)" : " (alpha)"));
    }

    // ---- 4. Cameras ----------------------------------------------------------------------------

    private static void SetupCameras()
    {
        Section("Cameras");
        foreach (Camera cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            var data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = Undo.AddComponent<UniversalAdditionalCameraData>(cam.gameObject);
            Undo.RecordObject(data, "Switch to URP");
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;

            foreach (MonoBehaviour b in cam.GetComponents<MonoBehaviour>())
            {
                if (b == null) continue;
                string ns = b.GetType().Namespace ?? "";
                if (!ns.StartsWith("UnityStandardAssets.ImageEffects")) continue;
                Undo.RecordObject(b, "Switch to URP");
                b.enabled = false;
                Line("  " + cam.name + ": disabled Built-in image effect " + b.GetType().Name + " (URP doesn't run OnRenderImage)");
            }
            Line("  " + cam.name + ": URP camera data, post-processing on");
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    // ---- Verify ------------------------------------------------------------------------------

    private static void Verify(UniversalRenderPipelineAsset asset)
    {
        Section("Verify (saved state)");
        Line("Graphics default: " + (GraphicsSettings.defaultRenderPipeline != null ? GraphicsSettings.defaultRenderPipeline.name : "NONE"));
        string[] names = QualitySettings.names;
        for (int i = 0; i < names.Length; i++)
        {
            RenderPipelineAsset q = QualitySettings.GetRenderPipelineAssetAt(i);
            Line("Quality " + names[i] + ": " + (q != null ? q.name : "inherits Graphics"));
        }
        var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        Line("Renderer post-process data: " + (rendererData != null && rendererData.postProcessData != null ? "ok" : "MISSING"));

        int left = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (mat == null || mat.shader == null) continue;
            string s = mat.shader.name;
            if (s.StartsWith("Unlit/") || s.StartsWith("Legacy Shaders/Particles") || s.StartsWith("Particles/") || s == "Standard")
            { left++; Line("  still Built-in: " + AssetDatabase.GetAssetPath(mat) + " (" + s + ")"); }
        }
        Line(left == 0 ? "No Built-in shaders left on project materials." : left + " material(s) still on Built-in shaders.");
    }

    // ---- Helpers ------------------------------------------------------------------------------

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

    private static void Section(string t) { _report.AppendLine(); _report.AppendLine("== " + t); }
    private static void Line(string t) { _report.AppendLine(t); }

    private static void Write()
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllText(ReportPath, _report.ToString());
    }
}
