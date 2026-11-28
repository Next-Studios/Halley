using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Halley > Clean Up Legacy Objects
///   The old gift system, the GameSparks backend and the old level shop were
///   removed from the code. Their components are left in the scene as
///   "missing script" entries. This removes those entries from the open
///   scene and the project's prefabs, and deletes GameObjects that held
///   nothing but such a script (e.g. GameSparksUnity). One Undo step for the
///   scene; writes Logs/HalleyCleanup.txt.
/// </summary>
public static class HalleyLegacyCleanup
{
    private const string ReportPath = "Logs/HalleyCleanup.txt";

    [MenuItem("Halley/Clean Up Legacy Objects", false, 30)]
    private static void Clean()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Halley Cleanup", "Stop Play Mode first.", "OK");
            return;
        }

        var report = new StringBuilder("Halley cleanup  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n\n== Scene\n");
        Scene scene = SceneManager.GetActiveScene();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Clean up legacy objects");

        int removed = 0, deleted = 0;

        // Prefab instances whose prefab was deleted with the GameSparks SDK.
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                GameObject go = t.gameObject;
                if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
                if (PrefabUtility.GetPrefabInstanceStatus(go) != PrefabInstanceStatus.MissingAsset) continue;
                if (go.name.IndexOf("GameSparks", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    report.AppendLine("  left " + Path(t) + " (its prefab is missing, but it isn't GameSparks; check it by hand)");
                    continue;
                }
                report.AppendLine("  deleted " + Path(t) + " (GameSparks; its prefab no longer exists)");
                Undo.DestroyObjectImmediate(go);
                deleted++;
            }

        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                GameObject go = t.gameObject;
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                if (missing == 0) continue;

                string path = Path(t);
                bool inPrefab = PrefabUtility.IsPartOfPrefabInstance(go);
                bool onlyMissing = go.GetComponents<Component>().Length - missing <= 1 && t.childCount == 0;
                if (onlyMissing && !inPrefab)
                {
                    Undo.DestroyObjectImmediate(go);
                    deleted++;
                    report.AppendLine("  deleted " + path + " (held only a removed script)");
                    continue;
                }

                // Works for plain objects and for components added on top of a prefab instance.
                Undo.RegisterCompleteObjectUndo(go, "Clean up legacy objects");
                int n = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0 && inPrefab)
                {
                    // The missing script comes from the prefab itself: unpack this instance, then remove it.
                    GameObject instance = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
                    if (instance != null && PrefabUtility.GetPrefabInstanceStatus(instance) == PrefabInstanceStatus.Connected)
                    {
                        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.UserAction);
                        report.AppendLine("  unpacked prefab instance " + Path(instance.transform));
                        n += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                    }
                }
                removed += n;
                report.AppendLine("  removed " + n + " of " + missing + " missing script(s) on " + path);
            }
        Undo.CollapseUndoOperations(group);
        if (removed + deleted > 0) EditorSceneManager.MarkSceneDirty(scene);

        report.AppendLine("\n== Prefabs");
        int prefabsFixed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset == null || !HasMissing(asset)) continue;

            GameObject contents = PrefabUtility.LoadPrefabContents(assetPath);
            try
            {
                int n = 0;
                foreach (Transform t in contents.GetComponentsInChildren<Transform>(true))
                    n += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                if (n > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(contents, assetPath);
                    prefabsFixed++;
                    report.AppendLine("  removed " + n + " missing script(s) in " + assetPath);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        report.AppendLine("\nScene: " + removed + " component(s) removed, " + deleted + " object(s) deleted. Prefabs fixed: " + prefabsFixed + ".");
        report.AppendLine("Next: save the scene (Ctrl+S).");
        Directory.CreateDirectory("Logs");
        File.WriteAllText(ReportPath, report.ToString());
        Debug.Log("[Halley Cleanup] " + removed + " missing scripts removed, " + deleted + " objects deleted, " + prefabsFixed + " prefabs fixed. Save the scene. Report: " + ReportPath);
    }

    private static bool HasMissing(GameObject root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) return true;
        return false;
    }

    private static string Path(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }
}
