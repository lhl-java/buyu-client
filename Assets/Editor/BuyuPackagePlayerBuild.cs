using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine.U2D;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using BuyuClient.Theme;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BuyuClient.Editor
{
    public static class BuyuPackagePlayerBuild
    {
        [Serializable] private sealed class Chunk { public string sha256; public int size; }
        [Serializable] private sealed class AtlasPack
        {
            public string theme;
            public List<Chunk> blocks = new();
        }

        // Retain the same packed WebGL textures, borders and metadata. No re-encoding of art.
        [Serializable] private sealed class WebSettings
        {
            public bool packed_icons;
            public string[] atlas_widgets;
        }

        private static void CheckIconCoverage(string atlasPath, string widgetAtlasPath)
        {
            var bootstrap = Resources.Load<TextAsset>("Buyu/package-bootstrap");
            var settings = JsonUtility.FromJson<WebSettings>(bootstrap.text);
            if (!settings.packed_icons) return;
            var pending = new HashSet<string>(settings.atlas_widgets ?? Array.Empty<string>(), StringComparer.Ordinal);
            int widgets = pending.Count;
            var ui = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(widgetAtlasPath);
            var icons = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            int covered = 0;
            foreach (var frame in Buyu.BuyuArtLoader.LoadDatabase().assets)
            {
                bool widget = pending.Remove(frame.id);
                if (!widget && !frame.file.StartsWith("assets/icons/", StringComparison.Ordinal) &&
                    !frame.file.StartsWith("assets/skills/", StringComparison.Ordinal)) continue;
                string key = BuyuClient.Art.BuyuSpriteAtlasRegistry.NormalizeAtlasSpriteKey(frame.id);
                var sprite = (widget ? ui : icons).GetSprite(key);
                if (sprite == null) throw new BuildFailedException("Missing icon: " + key);
                try
                {
                    if (sprite.rect.width != frame.width || sprite.rect.height != frame.height)
                        throw new BuildFailedException("Scaled icon: " + key);
                    if (widget && frame.nineSlice is { Length: 4 } b &&
                        sprite.border != new Vector4(b[0], b[1], b[2], b[3]))
                        throw new BuildFailedException("Inconsistent sprite border: " + key);
                    if (!widget) covered++;
                }
                finally { UnityEngine.Object.DestroyImmediate(sprite); }
            }
            if (pending.Count != 0)
                throw new BuildFailedException("Missing atlas widgets: " + string.Join(", ", pending));
            Debug.Log($"[Buyu] WebGL confirmed {covered} icons and {widgets} common widgets in the atlas");
        }

        private static void ExportAtlas(string root, string theme)
        {
            string folder = BuyuSpriteAtlasPrebuildGenerator.AtlasResourcesRoot;
            var paths = new[] { $"{folder}/Atlas_Icons_{theme}.spriteatlasv2",
                                $"{folder}/Atlas_UI_Common_{theme}.spriteatlasv2" };
            foreach (string path in paths)
            {
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
                if (atlas == null || atlas.spriteCount == 0)
                    throw new BuildFailedException("Missing packed sprites: " + path);
            }
            CheckIconCoverage(paths[0], paths[1]);
            string scratch = Path.Combine(root, "AtlasBuild");
            Directory.CreateDirectory(scratch);
            var spec = new AssetBundleBuild { assetBundleName = "buyu-atlas", assetNames = paths };
            var manifest = BuildPipeline.BuildAssetBundles(scratch, new[] { spec },
                BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, BuildTarget.WebGL);
            if (manifest == null || manifest.GetAllDependencies(spec.assetBundleName).Length != 0)
                throw new BuildFailedException("WebGL atlas bundle must be self-contained");
            var pack = new AtlasPack { theme = theme };
            var data = File.ReadAllBytes(Path.Combine(scratch, spec.assetBundleName));
            string cdn = Path.Combine(root, "dist", "cdn-" + theme, "BuyuArt");
            string blocks = Path.Combine(cdn, "blocks");
            Directory.CreateDirectory(blocks);
            const int limit = 4 * 1024 * 1024;
            using var sha = SHA256.Create();
            for (int i = 0; i < data.Length; i += limit)
            {
                int size = Math.Min(limit, data.Length - i);
                var hash = BitConverter.ToString(sha.ComputeHash(data, i, size)).Replace("-", "").ToLowerInvariant();
                using var output = File.Create(Path.Combine(blocks, hash + ".bin"));
                output.Write(data, i, size);
                pack.blocks.Add(new Chunk { sha256 = hash, size = size });
            }
            if (pack.blocks.Count == 0) throw new BuildFailedException("Empty atlas bundle");
            // The player pins its own hashes. The CDN copy is for independent deployment verification.
            var json = JsonUtility.ToJson(pack);
            File.WriteAllText(Path.Combine(cdn, "web-atlas.json"), json);
            const string pin = "Assets/Resources/Buyu/web-atlas.json";
            File.WriteAllText(pin, json);
            AssetDatabase.ImportAsset(pin, ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[Buyu] {theme} remote WebGL atlas bundle: {data.Length} bytes");
        }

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
            if (web && Directory.Exists("Assets/Resources/Buyu/Atlases"))
                throw new BuildFailedException("Use an isolated project without embedded sprite atlases");
            BuyuSpriteAtlasPrebuildGenerator.ExportWebBundle = web;
            BuyuOnlineSceneBuilder.CreateOrOpenMainScene();
            BuyuSpriteAtlasPrebuildGenerator.GenerateThemeAtlasesForBuild(boot.default_theme, true);
            if (web) ExportAtlas(root, boot.default_theme);
            PlayerSettings.runInBackground = true;
            bool portrait = boot.orientation == "portrait";
            PlayerSettings.defaultWebScreenWidth = PlayerSettings.defaultScreenWidth = portrait ? 720 : 1280;
            PlayerSettings.defaultWebScreenHeight = PlayerSettings.defaultScreenHeight = portrait ? 1280 : 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            if (web)
            {
                // Use URP's build analysis. Do not change the camera, volume profiles or renderer.
                if (!GraphicsSettings.TryGetRenderPipelineSettings<URPShaderStrippingSetting>(out var stripping))
                    throw new BuildFailedException("Missing URP shader stripping settings");
                stripping.stripUnusedPostProcessingVariants = true;
                // The complete game has its own full-resolution loading screen.
                PlayerSettings.SplashScreen.show = false;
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
                    web ? "BUYU_PACKAGED_WEBGL" : "BUYU_PACKAGED_DESKTOP",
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
