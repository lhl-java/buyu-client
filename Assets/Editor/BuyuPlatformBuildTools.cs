using System;
using System.Collections.Generic;
using System.IO;
using Buyu;
using UnityEditor;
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
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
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

        private static int CopyRuntimeAssetsFromArtDatabase(string outAssetsRoot, out long totalBytes)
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

            int copied = 0;
            totalBytes = 0;
            foreach (var rel in uniqueFiles)
            {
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
