using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Halley > Apply Release Settings
///   Google Play requires 64-bit builds. The project was Mono + ARMv7 only;
///   this switches Android to IL2CPP with ARMv7 + ARM64 and bumps the
///   version to 2.2.0 (code 4). The keystore settings are left alone.
/// </summary>
public static class HalleyReleaseSettings
{
    private const string Version = "2.2.0";
    private const int VersionCode = 4;

    [MenuItem("Halley/Apply Release Settings", false, 40)]
    private static void Apply()
    {
        NamedBuildTarget android = NamedBuildTarget.Android;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

        string before = PlayerSettings.bundleVersion + " (" + PlayerSettings.Android.bundleVersionCode + ")";
        if (PlayerSettings.Android.bundleVersionCode < VersionCode)
        {
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
        }
        AssetDatabase.SaveAssets();

        string message = "Android: IL2CPP, ARMv7 + ARM64.\nVersion: " + before + " -> " +
                         PlayerSettings.bundleVersion + " (" + PlayerSettings.Android.bundleVersionCode + ").\n\n" +
                         "Build an .aab (File > Build Profiles > Android, enable 'Build App Bundle').";
        Debug.Log("[Halley] Release settings applied. " + message.Replace("\n", " "));
        EditorUtility.DisplayDialog("Halley release settings", message, "OK");
    }
}
