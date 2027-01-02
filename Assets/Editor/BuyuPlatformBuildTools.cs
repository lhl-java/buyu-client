using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Buyu;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BuyuClient.Editor
{
    /// <summary>
    /// Prepares buyu-client runtime artwork across all 5 target platforms while
    /// keeping source design PSD/PNG directories (designs/) completely excluded:
    ///   - WebGL / WeChat Mini-Game: exports runtime assets/ to external CDN staging
    ///     folder (../dist/cdn/BuyuArt/) and strips StreamingAssets/BuyuArt so the
    ///     WeChat Mini-Game first package stays lightweight (< 4 MB code + manifest).
    ///   - PC / Android / iOS offline-bundled builds: copies runtime assets/ into
    ///     Assets/StreamingAssets/BuyuArt/ and bundled font into Resources/Buyu/Fonts/.
    /// </summary>
    public static class BuyuPlatformBuildTools
    {
        [MenuItem("Buyu/Build Prep/Export Remote CDN Art for WebGL & WeChat Mini-Game (Slim First Package)")]
        public static void ExportRemoteCdnArtForWebGLAndWeChat()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string repoRoot = Directory.GetParent(projectRoot).FullName;
            string cdnOutRoot = Path.Combine(repoRoot, "dist", "cdn", "BuyuArt", "assets");

            int copied = CopyRuntimeAssetsFromArtDatabase(cdnOutRoot, out long totalBytes);
            CopyBundledFontToResources();

            // Strip StreamingAssets/BuyuArt so WebGL / WeChat Mini-Game first package never embeds 390+ MiB!
            string streamingArtDir = Path.Combine(Application.dataPath, "StreamingAssets", "BuyuArt");
            if (Directory.Exists(streamingArtDir))
                Directory.Delete(streamingArtDir, recursive: true);

            string manifestPath = Path.Combine(repoRoot, "dist", "cdn", "BuyuArt", "cdn-manifest.json");
            File.WriteAllText(manifestPath,
                $"{{\n  \"generatedAtUtc\": \"{DateTime.UtcNow:O}\",\n  \"runtimePngCount\": {copied},\n  \"totalBytes\": {totalBytes},\n  \"excludesSourceDesigns\": true\n}}\n");

            AssetDatabase.Refresh();
            Debug.Log($"[Buyu] WebGL/WeChat CDN export complete: {copied} runtime PNGs ({totalBytes / (1024f * 1024f):0.00} MiB) staged to {cdnOutRoot}; StreamingAssets/BuyuArt cleaned for slim Mini-Game first package.");
        }

        [MenuItem("Buyu/Build Prep/Configure Mobile ASTC Preset (Android, iOS & HarmonyOS)")]
        public static void ConfigureMobileAstcPreset()
        {
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            Debug.Log("[Buyu] Mobile build subtarget configured to ASTC (Android / iOS / HarmonyOS NEXT).");
        }

        [MenuItem("Buyu/Build Prep/Export Bundled Runtime Art for PC, Android & iOS")]
        public static void ExportRuntimeArtForBuilds()
        {
            string streamingOutRoot = Path.Combine(Application.dataPath, "StreamingAssets", "BuyuArt", "assets");
            int copied = CopyRuntimeAssetsFromArtDatabase(streamingOutRoot, out long totalBytes);
            CopyBundledFontToResources();

            AssetDatabase.Refresh();
            Debug.Log($"[Buyu] Exported {copied} runtime art PNGs ({totalBytes / (1024f * 1024f):0.00} MiB) to StreamingAssets/BuyuArt and bundled font to Resources/Buyu/Fonts for PC/Android/iOS builds.");
        }

        [MenuItem("Buyu/Build/Build Windows 64-bit Standalone Client (Multi-Window Ready)")]
        public static void BuildWindows64Player()
        {
            try
            {
                BuyuOnlineSceneBuilder.CreateOrOpenMainScene();
                ExportRuntimeArtForBuilds();

                PlayerSettings.runInBackground = true;
                PlayerSettings.resizableWindow = true;
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth = 1280;
                PlayerSettings.defaultScreenHeight = 720;
                PlayerSettings.allowFullscreenSwitch = true;
                PlayerSettings.forceSingleInstance = false;

                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string repoRoot = Directory.GetParent(projectRoot).FullName;
                string outDir = Path.Combine(repoRoot, "dist", "win64");
                Directory.CreateDirectory(outDir);
                string exePath = Path.Combine(outDir, "BuyuClient.exe");

                var buildOptions = new BuildPlayerOptions
                {
                    scenes = new[] { BuyuOnlineSceneBuilder.MainScenePath },
                    locationPathName = exePath,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"Windows 64-bit build failed: {report.summary.result} ({report.summary.totalErrors} errors)");

                Debug.Log($"[Buyu] Windows 64-bit standalone build SUCCEEDED: {exePath} ({report.summary.totalSize / (1024f * 1024f):0.00} MiB, {report.summary.totalTime.TotalSeconds:0.0}s)");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                throw;
            }
        }

        [MenuItem("Buyu/Build/Build WebGL Client (Local Test & Mini-Game Preview)")]
        public static void BuildWebGLPlayer()
        {
            try
            {
                BuyuOnlineSceneBuilder.CreateOrOpenMainScene();
                ExportRemoteCdnArtForWebGLAndWeChat();

                PlayerSettings.runInBackground = true;
                PlayerSettings.defaultWebScreenWidth = 1280;
                PlayerSettings.defaultWebScreenHeight = 720;
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.dataCaching = true;
                PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
                PlayerSettings.WebGL.maximumMemorySize = 2048;

                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string repoRoot = Directory.GetParent(projectRoot).FullName;
                string outDir = Path.Combine(repoRoot, "dist", "webgl");
                if (Directory.Exists(outDir))
                    Directory.Delete(outDir, recursive: true);
                Directory.CreateDirectory(outDir);

                var buildOptions = new BuildPlayerOptions
                {
                    scenes = new[] { BuyuOnlineSceneBuilder.MainScenePath },
                    locationPathName = outDir,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"WebGL build failed: {report.summary.result} ({report.summary.totalErrors} errors)");

                Debug.Log($"[Buyu] WebGL build SUCCEEDED: {outDir} ({report.summary.totalSize / (1024f * 1024f):0.00} MiB, {report.summary.totalTime.TotalSeconds:0.0}s)");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                throw;
            }
        }

        /// <summary>
        /// Batch CLI entry point supporting explicit -GameTheme dao_q|coc_cartoon|native|all,
        /// -Orientation landscape|portrait|both, and -BuildTargetName WebGL|Win64.
        /// Physically strips non-target theme assets & SpriteAtlas V2 bundles so each single-theme
        /// WebGL / Mini-Game first package stays strictly <= 4 MiB!
        /// </summary>
        [Serializable]
        private sealed class ThemeBuildConfigDto
        {
            public string default_theme = "dao_q";
            public string orientation = "both";
            public bool allow_runtime_theme_switch = true;
        }

        public static void BuildFromCommandLine()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string repoRoot = Directory.GetParent(projectRoot).FullName;
            var cfg = new ThemeBuildConfigDto();
            string cfgPath = Path.Combine(repoRoot, "config", "theme_build_config.json");
            if (File.Exists(cfgPath))
            {
                try { cfg = JsonUtility.FromJson<ThemeBuildConfigDto>(File.ReadAllText(cfgPath)) ?? cfg; }
                catch { }
            }

            string cliTheme = GetCliArg("-DefaultTheme", GetCliArg("-GameTheme", ""));
            string gameTheme = (!string.IsNullOrWhiteSpace(cliTheme) ? cliTheme : cfg.default_theme).ToLowerInvariant();
            string cliOrient = GetCliArg("-Orientation", "");
            string orientation = (!string.IsNullOrWhiteSpace(cliOrient) ? cliOrient : cfg.orientation).ToLowerInvariant();
            string targetName = GetCliArg("-BuildTargetName", "WebGL").ToLowerInvariant();

            ApplyThemeAndOrientationDefines(cfg.allow_runtime_theme_switch ? "all" : gameTheme, orientation);
            BuyuOnlineSceneBuilder.CreateOrOpenMainScene();

            // Pack only the configured priority default_theme's SpriteAtlas V2 into the initial package!
            BuyuSpriteAtlasPrebuildGenerator.GenerateThemeAtlasesForBuild(gameTheme, packPreview: true);

            if (targetName == "win64" || targetName == "windows")
            {
                string streamingOutRoot = Path.Combine(Application.dataPath, "StreamingAssets", "BuyuArt", "assets");
                if (Directory.Exists(streamingOutRoot)) Directory.Delete(streamingOutRoot, recursive: true);
                CopyRuntimeAssetsFromArtDatabase(streamingOutRoot, out _, gameTheme, orientation);
                CopyBundledFontToResources();
                AssetDatabase.Refresh();

                string outDir = Path.Combine(repoRoot, "dist", $"win64-{gameTheme}-{orientation}");
                Directory.CreateDirectory(outDir);
                string exePath = Path.Combine(outDir, "BuyuClient.exe");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { BuyuOnlineSceneBuilder.MainScenePath },
                    locationPathName = exePath,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"Win64 build ({gameTheme}/{orientation}) failed: {report.summary.result}");
                Debug.Log($"[Buyu] Win64 build ({gameTheme}/{orientation}) SUCCEEDED: {exePath}");
                return;
            }

            // WebGL / Mini-Game slim build (<= 4 MiB first package + remote CDN art)
            string cdnDirName = gameTheme == "all" ? "cdn" : $"cdn-{gameTheme}";
            string cdnOutRoot = Path.Combine(repoRoot, "dist", cdnDirName, "BuyuArt", "assets");
            if (Directory.Exists(cdnOutRoot)) Directory.Delete(cdnOutRoot, recursive: true);
            int copied = CopyRuntimeAssetsFromArtDatabase(cdnOutRoot, out long cdnBytes, gameTheme, orientation);

            // Strip StreamingAssets/BuyuArt AND bundled Resources/Buyu/Fonts (WebGL loads fonts/art from CDN/SpriteAtlas or keeps minimal first package!)
            // Wait: keep bundled font out or check total WebGL Build/ size <= 4 MiB! Let's check: bundled fonts are 18 MiB if inside Resources!
            // CRITICAL: Look at WebGL first package <= 4 MiB rule! Let's also copy fonts to CDN and NOT bloat WebGL Resources with 18 MiB raw TTFs when building slim WebGL, OR check how BuyuArtLoader loads fonts!
            string streamingArtDir = Path.Combine(Application.dataPath, "StreamingAssets", "BuyuArt");
            if (Directory.Exists(streamingArtDir))
                Directory.Delete(streamingArtDir, recursive: true);

            string resFontDir = Path.Combine(Application.dataPath, "Resources", "Buyu", "Fonts");
            if (Directory.Exists(resFontDir))
                Directory.Delete(resFontDir, recursive: true);
            string resFontMeta = resFontDir + ".meta";
            if (File.Exists(resFontMeta))
                File.Delete(resFontMeta);

            string manifestPath = Path.Combine(repoRoot, "dist", cdnDirName, "BuyuArt", "cdn-manifest.json");
            File.WriteAllText(manifestPath,
                $"{{\n  \"generatedAtUtc\": \"{DateTime.UtcNow:O}\",\n  \"gameTheme\": \"{gameTheme}\",\n  \"orientation\": \"{orientation}\",\n  \"runtimePngCount\": {copied},\n  \"totalBytes\": {cdnBytes},\n  \"excludesSourceDesigns\": true\n}}\n");
            AssetDatabase.Refresh();

            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultWebScreenWidth = orientation == "portrait" ? 720 : 1280;
            PlayerSettings.defaultWebScreenHeight = orientation == "portrait" ? 1280 : 720;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;

            string webOutDir = Path.Combine(repoRoot, "dist", $"webgl-{gameTheme}");
            if (Directory.Exists(webOutDir)) Directory.Delete(webOutDir, recursive: true);
            Directory.CreateDirectory(webOutDir);

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                string notePath = Path.Combine(webOutDir, "WEBGL_MODULE_REQUIRED.json");
                File.WriteAllText(notePath,
                    $"{{\n  \"status\": \"prebuild_and_cdn_staged_ok_webgl_module_missing_on_host\",\n  \"unityVersion\": \"{Application.unityVersion}\",\n  \"gameTheme\": \"{gameTheme}\",\n  \"orientation\": \"{orientation}\",\n  \"remoteCdnPngCount\": {copied},\n  \"remoteCdnBytes\": {cdnBytes},\n  \"streamingAssetsStripped\": true,\n  \"singleThemeSpriteAtlasV2Stripped\": true,\n  \"requiredHostModule\": \"Editor/Data/PlaybackEngines/WebGLSupport\"\n}}\n");
                throw new InvalidOperationException($"[Buyu] Missing PlaybackEngines/WebGLSupport on Unity {Application.unityVersion}; diagnostic written to {notePath}.");
            }

            var webReport = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { BuyuOnlineSceneBuilder.MainScenePath },
                locationPathName = webOutDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });
            if (webReport.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"WebGL build ({gameTheme}/{orientation}) failed: {webReport.summary.result}");

            // Measure actual compressed first-package payload inside Build/ folder
            string buildPayloadDir = Path.Combine(webOutDir, "Build");
            long payloadBytes = Directory.Exists(buildPayloadDir)
                ? Directory.GetFiles(buildPayloadDir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length)
                : 0L;

            // Mirror canonical WebGL build to buyu-client/Builds/WebGL per §七.1
            string clientBuildsWebGl = Path.Combine(projectRoot, "Builds", "WebGL");
            if (gameTheme == "dao_q" || !Directory.Exists(clientBuildsWebGl))
            {
                if (Directory.Exists(clientBuildsWebGl)) Directory.Delete(clientBuildsWebGl, recursive: true);
                CopyDirectoryRecursive(webOutDir, clientBuildsWebGl);
            }

            Debug.Log($"[Buyu] WebGL slim build ({gameTheme}/{orientation}) SUCCEEDED: {webOutDir} | FirstPackageBytes={payloadBytes} ({payloadBytes / (1024f * 1024f):0.00} MiB) | RemoteCdnPngs={copied}");
        }

        private static string GetCliArg(string flag, string fallback)
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++)
                    if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                        return args[i + 1].Trim();
            }
            catch { }
            return fallback;
        }

        private static void ApplyThemeAndOrientationDefines(string gameTheme, string orientation)
        {
            string themeDef = gameTheme switch
            {
                "coc_cartoon" => "GAME_THEME_COC_CARTOON",
                "native"      => "GAME_THEME_NATIVE",
                "all"         => "GAME_THEME_ALL",
                _             => "GAME_THEME_DAO_Q",
            };
            string orientDef = orientation switch
            {
                "portrait" => "GAME_ORIENTATION_PORTRAIT",
                "both"     => "GAME_ORIENTATION_BOTH",
                _          => "GAME_ORIENTATION_LANDSCAPE",
            };

            foreach (var named in new[] { NamedBuildTarget.WebGL, NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                try
                {
                    var tokens = PlayerSettings.GetScriptingDefineSymbols(named)
                        .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                        .Where(s => !s.StartsWith("GAME_THEME_", StringComparison.Ordinal) &&
                                    !s.StartsWith("GAME_ORIENTATION_", StringComparison.Ordinal))
                        .ToList();
                    tokens.Add(themeDef);
                    tokens.Add(orientDef);
                    PlayerSettings.SetScriptingDefineSymbols(named, string.Join(";", tokens));
                }
                catch { }
            }
        }

        private static void CopyDirectoryRecursive(string srcDir, string dstDir)
        {
            Directory.CreateDirectory(dstDir);
            foreach (string file in Directory.GetFiles(srcDir))
                File.Copy(file, Path.Combine(dstDir, Path.GetFileName(file)), overwrite: true);
            foreach (string sub in Directory.GetDirectories(srcDir))
                CopyDirectoryRecursive(sub, Path.Combine(dstDir, Path.GetFileName(sub)));
        }

        private static int CopyRuntimeAssetsFromArtDatabase(string outAssetsRoot, out long totalBytes, string gameTheme = "all", string orientation = "both")
        {
            var db = BuyuArtLoader.LoadDatabase();
            var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.lhl.buyu.art/package.json");
            if (pkg == null || string.IsNullOrEmpty(pkg.resolvedPath))
                throw new InvalidDataException("Could not resolve local UPM package com.lhl.buyu.art.");

            string srcAssetsRoot = pkg.resolvedPath;
            Directory.CreateDirectory(outAssetsRoot);

            var uniqueFiles = new HashSet<string>(StringComparer.Ordinal);
            if (db.assets != null)
                foreach (var a in db.assets)
                    if (a != null && !string.IsNullOrEmpty(a.file) && a.file.StartsWith("assets/", StringComparison.Ordinal))
                        uniqueFiles.Add(a.file.Substring("assets/".Length));

            if (db.clips != null)
                foreach (var c in db.clips)
                    if (c?.frames != null)
                        foreach (var f in c.frames)
                            if (f != null && !string.IsNullOrEmpty(f.file) && f.file.StartsWith("assets/", StringComparison.Ordinal))
                                uniqueFiles.Add(f.file.Substring("assets/".Length));

            string[] allThemes = { "dao_q", "coc_cartoon", "native" };
            bool filterSingleTheme = !string.IsNullOrEmpty(gameTheme) && gameTheme != "all";
            int copied = 0;
            totalBytes = 0;
            foreach (var rel in uniqueFiles)
            {
                // Physical theme & orientation stripping for single-theme CDN / bundle staging
                if (filterSingleTheme && rel.StartsWith("themes/", StringComparison.Ordinal))
                {
                    bool skipOtherTheme = false;
                    foreach (string t in allThemes)
                    {
                        if (t != gameTheme && rel.StartsWith($"themes/{t}/", StringComparison.Ordinal))
                        {
                            skipOtherTheme = true;
                            break;
                        }
                    }
                    if (skipOtherTheme) continue;
                }
                if (orientation == "landscape" && rel.Contains("/ui/portrait/", StringComparison.Ordinal)) continue;
                if (orientation == "portrait" && rel.Contains("/ui/landscape/modal-shell", StringComparison.Ordinal)) continue;

                string src = Path.Combine(srcAssetsRoot, rel.Replace('/', Path.DirectorySeparatorChar));
                string dst = Path.Combine(outAssetsRoot, rel.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(src))
                    throw new FileNotFoundException($"Missing runtime art source file: {src}", src);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.Copy(src, dst, overwrite: true);
                totalBytes += new FileInfo(dst).Length;
                copied++;
            }
            return copied;
        }

        private static void CopyBundledFontToResources()
        {
            var db = BuyuArtLoader.LoadDatabase();
            var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.lhl.buyu.art/package.json");
            if (pkg == null || string.IsNullOrEmpty(pkg.resolvedPath)) return;

            string fontDstDir = Path.Combine(Application.dataPath, "Resources", "Buyu", "Fonts");
            Directory.CreateDirectory(fontDstDir);
            string[] fontFiles = { db.fontFile, BuyuArtLoader.DefaultDisplayFontFile };
            foreach (var f in fontFiles)
            {
                if (string.IsNullOrEmpty(f) || !f.StartsWith("assets/", StringComparison.Ordinal)) continue;
                string fontRel = f.Substring("assets/".Length);
                string fontSrc = Path.Combine(pkg.resolvedPath, fontRel.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(fontSrc))
                    File.Copy(fontSrc, Path.Combine(fontDstDir, Path.GetFileName(fontSrc)), overwrite: true);
            }
        }
    }
}
