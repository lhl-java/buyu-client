using System;
using System.IO;
using BuyuClient.Theme;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BuyuClient.Editor
{
    public static class BuyuPackagePlayerBuild
    {
        // Run on a staged project. Do not mutate the developer's scenes or delete
        // their local fonts/StreamingAssets to prepare a slim build.
        public static void Build()
        {
            var boot = CityPackageGate.Settings ?? throw new InvalidDataException("Missing package bootstrap");
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            bool web = target == BuildTarget.WebGL;
            if ((!web && target != BuildTarget.StandaloneWindows64) ||
                !BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
                throw new BuildFailedException("Install the selected build support module");
            if (Directory.Exists(Path.Combine(Application.streamingAssetsPath, "BuyuArt")))
                throw new BuildFailedException("StreamingAssets contains unstaged artwork");
            var root = Directory.GetParent(Application.dataPath).Parent.FullName;
            string output = Path.Combine(root, "dist", web ? "webgl-" + boot.default_theme
                : $"win64-{boot.default_theme}-{boot.orientation}");
            Directory.CreateDirectory(output);
            BuyuOnlineSceneBuilder.CreateOrOpenMainScene();
            BuyuSpriteAtlasPrebuildGenerator.GenerateThemeAtlasesForBuild(boot.default_theme, true);
            PlayerSettings.runInBackground = true;
            bool portrait = boot.orientation == "portrait";
            PlayerSettings.defaultWebScreenWidth = PlayerSettings.defaultScreenWidth = portrait ? 720 : 1280;
            PlayerSettings.defaultWebScreenHeight = PlayerSettings.defaultScreenHeight = portrait ? 1280 : 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            if (web)
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
                PlayerSettings.WebGL.decompressionFallback = false;
                PlayerSettings.WebGL.dataCaching = true;
                PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
                PlayerSettings.stripEngineCode = true;
                PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
#if UNITY_WEBGL
                // This is a per-editor setting. Select it on every isolated build, including CI.
                Debug.Log($"[Buyu] WebGL previous optimization: {UnityEditor.WebGL.UserBuildSettings.codeOptimization}");
                UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO;
                AssetDatabase.SaveAssets();
                Debug.Log($"[Buyu] WebGL build optimization: {UnityEditor.WebGL.UserBuildSettings.codeOptimization}");
#endif
            }
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { BuyuOnlineSceneBuilder.MainScenePath },
                locationPathName = web ? output : Path.Combine(output, "BuyuClient.exe"),
                target = target,
                extraScriptingDefines = new[] {
                    "GAME_THEME_" + (boot.allow_runtime_theme_switch ? "ALL" : boot.default_theme.ToUpperInvariant()),
                    "GAME_ORIENTATION_" + boot.orientation.ToUpperInvariant()
                }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Buyu {target} failed: {report.summary.totalErrors} errors");
            Debug.Log($"[Buyu] {target} player built ({boot.default_theme}, {boot.orientation})");
        }
    }
}
