using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Batchmode helpers for the Play Store icon work (2026-12-16).
/// Run: Unity -batchmode -quit -projectPath . -executeMethod OwrPlayStoreTools.AssignAndroidIcons
/// </summary>
public static class OwrPlayStoreTools
{
    const string IconDir = "Assets/GameAssets/Images/Icons/";

    /// <summary>Sets Android legacy, round and adaptive icons to the chosen variant A (crown).</summary>
    public static void AssignAndroidIcons()
    {
        var legacy = Load("owr_icon_512.png");
        var bg = Load("owr_adaptive_background.png");
        var fg = Load("owr_adaptive_foreground.png");
        var target = NamedBuildTarget.Android;

        Fill(target, AndroidPlatformIconKind.Legacy, icon => icon.SetTexture(legacy));
        Fill(target, AndroidPlatformIconKind.Round, icon => icon.SetTexture(legacy));
        // Adaptive layer order is [background, foreground] per Unity's PlatformIcon docs.
        Fill(target, AndroidPlatformIconKind.Adaptive, icon => icon.SetTextures(bg, fg));
        AssetDatabase.SaveAssets();
        Debug.Log("[ok] Android icons assigned");
    }

    /// <summary>
    /// Compile/packaging check only: debug-signed APK. The real upload keystore is Joseph's and
    /// is not on this PC, so custom signing is switched off just for this build and restored after.
    /// </summary>
    public static void BuildCheckApk()
    {
        bool customKeystore = PlayerSettings.Android.useCustomKeystore;
        bool aab = EditorUserBuildSettings.buildAppBundle;
        try
        {
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(scenes, "Builds/owr_check.apk", BuildTarget.Android, BuildOptions.None);
            Debug.Log($"[build] result={report.summary.result} size={report.summary.totalSize} errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
        finally
        {
            // Never leave the project with Joseph's signing config changed.
            PlayerSettings.Android.useCustomKeystore = customKeystore;
            EditorUserBuildSettings.buildAppBundle = aab;
            // BuildPlayer saves ProjectSettings with the temporary value; save again so the restore persists.
            AssetDatabase.SaveAssets();
        }
    }

    static Texture2D Load(string file)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + file);
        if (tex == null) throw new Exception("Icon not found: " + IconDir + file);
        return tex;
    }

    static void Fill(NamedBuildTarget target, PlatformIconKind kind, Action<PlatformIcon> set)
    {
        var icons = PlayerSettings.GetPlatformIcons(target, kind);
        foreach (var icon in icons) set(icon);
        PlayerSettings.SetPlatformIcons(target, kind, icons);
    }
}
