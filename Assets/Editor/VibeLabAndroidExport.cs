using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// VibeLab 用：把 Unity 工程导出成 Android Gradle 工程。
/// 命令行：
/// Unity.exe -batchmode -quit -projectPath D:\yyyyyy\RiddleShot-Export -buildTarget Android
///           -executeMethod VibeLabAndroidExport.Export -logFile D:\yyyyyy\unity-export.log
/// </summary>
public static class VibeLabAndroidExport
{
    public static void Export()
    {
        const string outDir = "D:/yyyyyy/RiddleShot-Android";

        ForceHandTracking();

        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);

        EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.Generic;

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        List<string> scenes = new List<string>();
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (s.enabled) scenes.Add(s.path);
        }

        Debug.Log("[VibeLabExport] scenes: " + string.Join(", ", scenes));

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = outDir,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[VibeLabExport] result=" + report.summary.result +
                  " errors=" + report.summary.totalErrors +
                  " size=" + report.summary.totalSize);

        if (report.summary.result != BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
        }
    }

    /// <summary>
    /// 打包前强制打开 PICO 手部追踪。
    /// 之前用批处理导出时这个开关会被重置成 0，导致真机拿不到手部数据。
    /// </summary>
    static void ForceHandTracking()
    {
        const string path = "Assets/Resources/PXR_ProjectSetting.asset";
        ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
        if (asset == null)
        {
            Debug.LogWarning("[VibeLabExport] PXR_ProjectSetting not found: " + path);
            return;
        }

        System.Type type = asset.GetType();
        FieldInfo hand = type.GetField("handTracking", BindingFlags.Public | BindingFlags.Instance);
        if (hand != null) hand.SetValue(asset, true);

        FieldInfo adaptive = type.GetField("adaptiveHand", BindingFlags.Public | BindingFlags.Instance);
        if (adaptive != null) adaptive.SetValue(asset, false);

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        object value = hand != null ? hand.GetValue(asset) : null;
        Debug.Log("[VibeLabExport] PXR handTracking forced to " + value);
    }
}
