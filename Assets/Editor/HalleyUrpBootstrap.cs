using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Turns the URP code (Halley.Rendering, Halley.Editor.URP) on once Unity has
/// actually loaded the URP package.
///
/// Why: Unity only adds a newly installed package to its compile set after a
/// successful compile and domain reload. If code that uses URP is compiled
/// before that, every compile fails and URP never gets in. So the URP
/// assemblies also require HALLEY_URP_ENABLED, which this script (always
/// compiles, no URP references) sets after a reload where URP's types are
/// present, and removes if URP is uninstalled.
/// </summary>
[InitializeOnLoad]
public static class HalleyUrpBootstrap
{
    private const string Define = "HALLEY_URP_ENABLED";
    private static readonly NamedBuildTarget[] Targets = { NamedBuildTarget.Android, NamedBuildTarget.Standalone, NamedBuildTarget.iOS };

    static HalleyUrpBootstrap()
    {
        EditorApplication.delayCall += Sync;
    }

    private static void Sync()
    {
        bool urpLoaded = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime") != null;
        bool changed = false;
        foreach (NamedBuildTarget target in Targets)
        {
            string defines = PlayerSettings.GetScriptingDefineSymbols(target);
            bool has = (";" + defines + ";").Contains(";" + Define + ";");
            if (urpLoaded == has) continue;
            string updated = urpLoaded
                ? (string.IsNullOrEmpty(defines) ? Define : defines + ";" + Define)
                : string.Join(";", Array.FindAll(defines.Split(';'), d => d != Define && d.Length > 0));
            PlayerSettings.SetScriptingDefineSymbols(target, updated);
            changed = true;
        }
        if (changed)
            Debug.Log(urpLoaded
                ? "[Halley] URP is loaded: enabling the URP code (" + Define + "). Unity will recompile once more."
                : "[Halley] URP isn't loaded: URP code disabled (" + Define + " removed).");
    }
}
