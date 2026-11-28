using System;
using System.Collections.Generic;
using System.IO;
using Buyu;
using UnityEditor;
using UnityEngine;

namespace BuyuClient.Editor
{
    /// <summary>
    /// Prepares buyu-client runtime artwork for non-Editor 5-platform builds:
    /// PC Standalone, Android APK, iOS, WebGL, and WeChat Mini-Game.
    /// Copies exact source PNGs into Assets/StreamingAssets/BuyuArt/ and bundled
    /// Noto CJK font into Assets/Resources/Buyu/Fonts/ (both excluded from git
    /// bloat or exported at build time on demand).
    /// </summary>
    public static class BuyuPlatformBuildTools
    {
        [MenuItem("Buyu/Build Prep/Export Runtime Art for PC, Android, iOS, WebGL & WeChat")]
        public static void ExportRuntimeArtForBuilds()
        {
            var db = BuyuArtLoader.LoadDatabase();
            var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.lhl.buyu.art/package.json");
            if (pkg == null || string.IsNullOrEmpty(pkg.resolvedPath))
                throw new InvalidDataException("Could not resolve local UPM package com.lhl.buyu.art.");

            string srcAssetsRoot = pkg.resolvedPath;
            string streamingOutRoot = Path.Combine(Application.dataPath, "StreamingAssets", "BuyuArt", "assets");
            Directory.CreateDirectory(streamingOutRoot);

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
            foreach (var rel in uniqueFiles)
            {
                string src = Path.Combine(srcAssetsRoot, rel.Replace('/', Path.DirectorySeparatorChar));
                string dst = Path.Combine(streamingOutRoot, rel.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(src))
                    throw new FileNotFoundException($"Missing runtime art source file: {src}", src);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.Copy(src, dst, overwrite: true);
                copied++;
            }

            // Copy primary bundled Noto CJK OTF into Resources/Buyu/Fonts for non-Editor builds
            if (!string.IsNullOrEmpty(db.fontFile) && db.fontFile.StartsWith("assets/", StringComparison.Ordinal))
            {
                string fontRel = db.fontFile.Substring("assets/".Length);
                string fontSrc = Path.Combine(srcAssetsRoot, fontRel.Replace('/', Path.DirectorySeparatorChar));
                string fontDstDir = Path.Combine(Application.dataPath, "Resources", "Buyu", "Fonts");
                Directory.CreateDirectory(fontDstDir);
                File.Copy(fontSrc, Path.Combine(fontDstDir, Path.GetFileName(fontSrc)), overwrite: true);
            }

            AssetDatabase.Refresh();
            Debug.Log($"[Buyu] Exported {copied} runtime art PNGs to StreamingAssets/BuyuArt and bundled font to Resources/Buyu/Fonts for PC/Android/iOS/WebGL/WeChat builds.");
        }
    }
}
