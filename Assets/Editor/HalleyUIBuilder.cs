using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Halley > Build New UI
///   Paints the icon set, builds the menu (HalleyUI) and the in-run HUD
///   (HalleyHUD) in the open scene, hides the old menu canvas and the old HUD
///   visuals (kept active, because gameplay scripts still drive them), and
///   writes a report to Logs/HalleyUI-build.txt. Everything is one Undo step.
///
/// Halley > Restore Old UI
///   Removes HalleyUI and HalleyHUD and brings the old menu and HUD back.
/// </summary>
public static class HalleyUIBuilder
{
    private const string GeneratedFolder = "Assets/UI/Halley/Generated";
    private const string ReportPath = "Logs/HalleyUI-build.txt";
    private const string OldMenuCanvas = "MainCanvas";
    private const string HudCanvas = "Dynamic Canvas";

    // Old HUD elements the new HUD redraws. They stay active (scripts toggle them
    // by scale and find them by name) and are only made invisible.
    private static readonly string[] LegacyHud = { "Score", "CoinPlus", "HoldPanel", "Survive Panel" };

    private static StringBuilder _report;

    // =====================================================================
    // Menu items
    // =====================================================================

    [MenuItem("Halley/Build New UI", false, 0)]
    private static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Halley UI", "Stop Play Mode first. Changes made in Play Mode are lost.", "OK");
            return;
        }

        _report = new StringBuilder();
        _report.AppendLine("Halley UI build  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

        TMPro.TMP_FontAsset font = FindFont();
        if (font == null)
        {
            Line("STOPPED: LiberationSans SDF not found. Import TMP Essential Resources first.");
            WriteReport();
            EditorUtility.DisplayDialog("Halley UI",
                "TextMeshPro's default font isn't in the project yet.\n\nRun Window > TextMeshPro > Import TMP Essential Resources, click Import, then run Halley > Build New UI again.", "OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Halley UI");

        HalleyUIKit kit = BuildKit(font);

        Section("Menu and HUD");
        RemoveExisting(scene);
        HalleyUIRouter router = HalleyUIFactory.Build(kit);
        Register(router.gameObject, scene);
        Line("Created " + HalleyUIFactory.RootName + " (7 screens, top bar, tab bar, dialog, toast).");
        HalleyHud hud = HalleyUIFactory.BuildHud(kit, router);
        Register(hud.gameObject, scene);
        Line("Created " + HalleyUIFactory.HudName + " (score, run coins, hold hint, continue offer).");

        Section("Old menu");
        SetOldMenu(scene, false);

        Section("Old HUD");
        SetLegacyHudHidden(scene, true);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = router.gameObject;

        Line("");
        Line("Next: save the scene (Ctrl+S) and press Play.");
        WriteReport();
        Debug.Log("[Halley UI] Built. Save the scene (Ctrl+S), then press Play. Report: " + ReportPath);
    }

    [MenuItem("Halley/Restore Old UI", false, 1)]
    private static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorUtility.DisplayDialog("Halley UI", "Remove the new menu and HUD and turn the old ones back on?", "Restore", "Cancel")) return;

        _report = new StringBuilder();
        Scene scene = SceneManager.GetActiveScene();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Restore old Halley UI");
        RemoveExisting(scene);
        SetOldMenu(scene, true);
        SetLegacyHudHidden(scene, false);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Halley UI] Old menu and HUD restored. Save the scene to keep it.\n" + _report);
    }

    // =====================================================================
    // Kit
    // =====================================================================

    private static TMPro.TMP_FontAsset FindFont()
    {
        foreach (string guid in AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == "LiberationSans SDF")
                return AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(path);
        }
        return null;
    }

    private static HalleyUIKit BuildKit(TMPro.TMP_FontAsset font)
    {
        Section("Assets");
        var kit = new HalleyUIKit { Font = font };
        Line("Font: " + AssetDatabase.GetAssetPath(font));
        EnsureFolder(GeneratedFolder);

        const int r = (int)HalleyUIKit.SpriteRadius;
        kit.Rounded = Paint("Rounded", 128, r, false, HalleyIconPainter.Rounded);
        kit.Circle = Paint("Circle", 256, 0, true, HalleyIconPainter.Circle);
        kit.Ring = Paint("Ring", 256, 0, true, HalleyIconPainter.Ring);
        kit.RingThick = Paint("RingThick", 256, 0, true, HalleyIconPainter.RingThick);

        kit.Home = Icon("Home", HalleyIconPainter.Home);
        kit.Levels = Icon("Levels", HalleyIconPainter.Levels);
        kit.Shop = Icon("Shop", HalleyIconPainter.Shop);
        kit.Settings = Icon("Settings", HalleyIconPainter.Settings);
        kit.Gift = Icon("Gift", HalleyIconPainter.Gift);
        kit.Profile = Icon("Profile", HalleyIconPainter.Profile);
        kit.Leaderboard = Icon("Leaderboard", HalleyIconPainter.Leaderboard);
        kit.Play = Icon("Play", HalleyIconPainter.Play);
        kit.Coin = Icon("Coin", HalleyIconPainter.Coin);
        kit.Video = Icon("Video", HalleyIconPainter.Video);
        kit.Telegram = Icon("Telegram", HalleyIconPainter.Telegram);
        kit.Instagram = Icon("Instagram", HalleyIconPainter.Instagram);
        kit.Website = Icon("Website", HalleyIconPainter.Website);
        kit.Music = Icon("Music", HalleyIconPainter.Music);
        kit.Speaker = Icon("Speaker", HalleyIconPainter.Speaker);
        kit.Chevron = Icon("Chevron", HalleyIconPainter.Chevron);
        kit.Check = Icon("Check", HalleyIconPainter.Check);
        kit.Lock = Icon("Lock", HalleyIconPainter.Lock);
        kit.Touch = Icon("Touch", HalleyIconPainter.Touch);
        kit.Shield = Icon("Shield", HalleyIconPainter.Shield);
        kit.Bolt = Icon("Bolt", HalleyIconPainter.Bolt);
        Line("Painted 21 icons and 4 shapes into " + GeneratedFolder + ".");

        // The idle comet animation traces this exact triangle, so Home keeps it.
        kit.PlayTriangle = Art("Assets/UI/play-button.png");
        kit.LevelPosters = new[]
        {
            Art("Assets/Levels/World Of Color/Poster/Background.png"),
            Art("Assets/Levels/Hell/Poster/Hell.png"),
            Art("Assets/Levels/Iceland/poster/Background.png"),
        };
        kit.LevelTitles = new[]
        {
            Art("Assets/Levels/World Of Color/Poster/Typographi.png"),
            Art("Assets/Levels/Hell/Poster/poster 1.png"),
            Art("Assets/Levels/Iceland/poster/Poster 1.png"),
        };

        // Levels from the catalog (Halley > Build Levels): one card per level, its own poster.
        LevelCatalog.ClearCache();
        LevelCatalog catalog = LevelCatalog.Instance;
        if (catalog != null && catalog.Levels != null && catalog.Levels.Length > 0)
        {
            int n = catalog.Levels.Length;
            var posters = new Sprite[n];
            var titles = new Sprite[n];
            for (int i = 0; i < n; i++)
            {
                LevelDefinition def = catalog.Levels[i];
                posters[i] = def != null && def.Poster != null ? def.Poster : (i < kit.LevelPosters.Length ? kit.LevelPosters[i] : null);
                // A definition without title art means none: the cover carries the level (no old lettering on top).
                titles[i] = def != null ? def.Title : (i < kit.LevelTitles.Length ? kit.LevelTitles[i] : null);
            }
            kit.LevelPosters = posters;
            kit.LevelTitles = titles;
            Line("Levels: " + n + " from " + LevelCatalog.ResourcePath + ".");
        }
        else
        {
            Line("Levels: no LevelCatalog yet, using the original 3 (run Halley > Build Levels for all 5).");
        }

        // Sprites from the first build that the new set replaced (now Icon*).
        foreach (string old in new[] { "RoundedOutline", "Check", "Lock", "Chevron" })
        {
            string p = GeneratedFolder + "/" + old + ".png";
            if (File.Exists(p) && AssetDatabase.DeleteAsset(p)) Line("Deleted unused " + p);
        }
        return kit;
    }

    private static Sprite Paint(string name, int size, int border, bool mips, HalleyIconPainter.Sdf sdf)
    {
        return HalleyIconPainter.Paint(GeneratedFolder, name, size, border, mips, sdf);
    }

    private static Sprite Icon(string name, HalleyIconPainter.Sdf sdf)
    {
        return HalleyIconPainter.Paint(GeneratedFolder, "Icon" + name, 128, 0, true, sdf);
    }

    private static Sprite Art(string path)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Line("  (missing, skipped) " + path);
        return s;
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

    // =====================================================================
    // Scene edits
    // =====================================================================

    private static void Register(GameObject go, Scene scene)
    {
        SceneManager.MoveGameObjectToScene(go, scene);
        Undo.RegisterCreatedObjectUndo(go, "Build Halley UI");
    }

    private static void RemoveExisting(Scene scene)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.name != HalleyUIFactory.RootName && go.name != HalleyUIFactory.HudName) continue;
            string name = go.name;
            Undo.DestroyObjectImmediate(go);
            Line("Removed the previous " + name + ".");
        }
    }

    /// <summary>
    /// The old canvas stays active: Player.Start finds "Last Score Text" and
    /// "Coin Text" inside it with GameObject.Find, and the rewarded-ad component
    /// lives there. Only its rendering and input are switched off.
    /// </summary>
    private static void SetOldMenu(Scene scene, bool on)
    {
        GameObject old = Root(scene, OldMenuCanvas);
        if (old == null)
        {
            Line("  (not found) " + OldMenuCanvas);
        }
        else
        {
            var canvas = old.GetComponent<Canvas>();
            var raycaster = old.GetComponent<UnityEngine.UI.GraphicRaycaster>();
            if (canvas != null) { Undo.RecordObject(canvas, "Halley UI"); canvas.enabled = on; }
            if (raycaster != null) { Undo.RecordObject(raycaster, "Halley UI"); raycaster.enabled = on; }
            Line((on ? "Showing " : "Hid ") + OldMenuCanvas + " (Canvas + GraphicRaycaster " + (on ? "on" : "off") + ", GameObject left active).");
        }

        // BackBtnManager drives the old menu's Animator on Escape; the router owns Back now.
        foreach (BackBtnManager b in UnityEngine.Object.FindObjectsByType<BackBtnManager>(FindObjectsInactive.Include))
        {
            Undo.RecordObject(b, "Halley UI");
            b.enabled = on;
            Line((on ? "Enabled " : "Disabled ") + "BackBtnManager on " + b.gameObject.name + ".");
        }
    }

    /// <summary>
    /// Makes the old HUD elements invisible and click-through with a CanvasGroup,
    /// without deactivating them: SurviveScript, UIHandler and Player keep
    /// toggling them (by scale) and the new HUD mirrors that state.
    /// </summary>
    private static void SetLegacyHudHidden(Scene scene, bool hidden)
    {
        GameObject hud = Root(scene, HudCanvas);
        if (hud == null) { Line("  (not found) " + HudCanvas); return; }

        foreach (string name in LegacyHud)
        {
            Transform t = Deep(hud.transform, name);
            if (t == null) { Line("  (not found) " + HudCanvas + "/" + name); continue; }

            HalleyLegacyHidden marker = t.GetComponent<HalleyLegacyHidden>();
            if (hidden)
            {
                if (marker != null) continue;
                CanvasGroup group = t.GetComponent<CanvasGroup>();
                if (group == null) group = Undo.AddComponent<CanvasGroup>(t.gameObject);
                else Undo.RecordObject(group, "Halley UI");
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
                Undo.AddComponent<HalleyLegacyHidden>(t.gameObject);
                Line("Hid old HUD element " + name + " (still active, drawn by the new HUD).");
            }
            else if (marker != null)
            {
                CanvasGroup group = t.GetComponent<CanvasGroup>();
                if (group != null) Undo.DestroyObjectImmediate(group);
                Undo.DestroyObjectImmediate(marker);
                Line("Showing old HUD element " + name + ".");
            }
        }
    }

    private static GameObject Root(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects()) if (go.name == name) return go;
        return null;
    }

    private static Transform Deep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform hit = Deep(root.GetChild(i), name);
            if (hit != null) return hit;
        }
        return null;
    }

    // =====================================================================
    // Report
    // =====================================================================

    private static void Section(string title) { _report.AppendLine().AppendLine("== " + title); }
    private static void Line(string text) { _report.AppendLine(text); }

    private static void WriteReport()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, _report.ToString());
    }
}
