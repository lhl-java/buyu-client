// [UNITY-SKILL:SPRITEATLAS]
// [TYPE:PREBUILD]
// Generated following Unity SpriteAtlas V2 Skill: strict Editor/Runtime separation,
// Padding >= 4px, Allow Rotation = Off, Tight Packing = Off, Mipmap = Off, sRGB = On,
// ASTC/WebGL platform overrides, oversized 1680x944 shells excluded, and -GameTheme physical stripping.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Buyu;
using BuyuClient.Art;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace BuyuClient.Editor
{
    public sealed class BuyuSpriteAtlasPrebuildGenerator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public const string StagingRoot = "Assets/BuyuGenerated/AtlasSources";
        internal static bool ExportWebBundle { get; set; }
        public static string AtlasResourcesRoot => ExportWebBundle
            ? "Assets/BuyuGenerated/WebAtlases" : "Assets/Resources/Buyu/Atlases";
        private const int MaxPackableDimension = 768; // Oversized 1680x944 shells & 1920x1080 maps stay out of 2048 icon atlases!

        public void OnPreprocessBuild(BuildReport report)
        {
            // The packaged WebGL build has already frozen both V2 atlases in its bundle.
            if (ExportWebBundle) return;
            string themeFilter = ResolveActiveBuildThemeFlag();
            GenerateThemeAtlasesForBuild(themeFilter, packPreview: false);
        }

        public static string ResolveActiveBuildThemeFlag()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++)
                {
                    if (string.Equals(args[i], "-GameTheme", StringComparison.OrdinalIgnoreCase))
                        return args[i + 1].Trim().ToLowerInvariant();
                }
            }
            catch { }

#if GAME_THEME_COC_CARTOON && !GAME_THEME_ALL
            return "coc_cartoon";
#elif GAME_THEME_NATIVE && !GAME_THEME_ALL
            return "native";
#elif GAME_THEME_DAO_Q && !GAME_THEME_ALL
            return "dao_q";
#else
            return "all";
#endif
        }

        public static void GenerateThemeAtlasesForBuild(string gameThemeFlag, bool packPreview)
        {
            // CRITICAL Step 4 of manage-sprite-atlas: Enable SpriteAtlasV2 and read back to confirm!
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            var readBackMode = EditorSettings.spritePackerMode;
            if (readBackMode != SpritePackerMode.SpriteAtlasV2)
                throw new InvalidOperationException($"[SpriteAtlas V2] Failed to enable SpriteAtlasV2; read back {readBackMode}");

            string[] allThemes = { "dao_q", "coc_cartoon", "native" };
            string normalized = string.IsNullOrWhiteSpace(gameThemeFlag) ? "all" : gameThemeFlag.Trim().ToLowerInvariant();
            string[] targetThemes = normalized == "all"
                ? allThemes
                : allThemes.Where(t => t == normalized).DefaultIfEmpty("dao_q").ToArray();

            // Physically purge non-target theme staged sprites & atlases so single-theme builds carry 0 bytes of other themes!
            PurgeNonTargetThemes(allThemes, targetThemes);

            var db = BuyuArtLoader.LoadDatabase();
            var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.lhl.buyu.art/package.json");
            if (pkg == null || string.IsNullOrEmpty(pkg.resolvedPath))
            {
                Debug.LogWarning("[SpriteAtlas V2] Could not resolve com.lhl.buyu.art package path.");
                return;
            }

            Directory.CreateDirectory(StagingRoot);
            Directory.CreateDirectory(AtlasResourcesRoot);

            var createdAtlasPaths = new List<string>();
            foreach (string theme in targetThemes)
            {
                bool includeSharedCommon = theme == "dao_q" || targetThemes.Length == 1;
                StageThemeSpritesIntoAssetsFolder(db, pkg.resolvedPath, theme, includeSharedCommon, out string iconsDir, out string uiCommonDir);

                string iconsAtlasPath = $"{AtlasResourcesRoot}/Atlas_Icons_{theme}.spriteatlasv2";
                string uiAtlasPath = $"{AtlasResourcesRoot}/Atlas_UI_Common_{theme}.spriteatlasv2";

                if (BuildSingleV2Atlas(iconsDir, iconsAtlasPath))
                    createdAtlasPaths.Add(iconsAtlasPath);
                if (BuildSingleV2Atlas(uiCommonDir, uiAtlasPath))
                    createdAtlasPaths.Add(uiAtlasPath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (packPreview && createdAtlasPaths.Count > 0)
            {
                var runtimeAtlases = createdAtlasPaths
                    .Select(p => AssetDatabase.LoadAssetAtPath<SpriteAtlas>(p))
                    .Where(a => a != null)
                    .ToArray();
                if (runtimeAtlases.Length > 0)
                {
                    SpriteAtlasUtility.PackAtlases(runtimeAtlases, EditorUserBuildSettings.activeBuildTarget, false);
                }
            }

            Debug.Log($"[SpriteAtlas V2] mode={readBackMode}, themeFlag={normalized}, generated {createdAtlasPaths.Count} V2 atlases.");
        }

        private static void PurgeNonTargetThemes(string[] allThemes, string[] targetThemes)
        {
            var keep = new HashSet<string>(targetThemes, StringComparer.Ordinal);
            foreach (string t in allThemes)
            {
                if (keep.Contains(t)) continue;
                string stageDir = $"{StagingRoot}/{t}";
                if (AssetDatabase.IsValidFolder(stageDir))
                    AssetDatabase.DeleteAsset(stageDir);

                foreach (string prefix in new[] { "Atlas_Icons_", "Atlas_UI_Common_" })
                {
                    string ap = $"{AtlasResourcesRoot}/{prefix}{t}.spriteatlasv2";
                    if (File.Exists(ap))
                        AssetDatabase.DeleteAsset(ap);
                }
            }
        }

        private static void StageThemeSpritesIntoAssetsFolder(
            ArtDatabase db,
            string packageResolvedRoot,
            string theme,
            bool includeSharedCommon,
            out string iconsFolder,
            out string uiCommonFolder)
        {
            iconsFolder = $"{StagingRoot}/{theme}/Icons";
            uiCommonFolder = $"{StagingRoot}/{theme}/UI_Common";
            Directory.CreateDirectory(iconsFolder);
            Directory.CreateDirectory(uiCommonFolder);

            if (db?.assets == null) return;

            bool importedNew = false;
            var bordersByPath = new Dictionary<string, Vector4>(StringComparer.Ordinal);

            foreach (var asset in db.assets)
            {
                if (asset == null || string.IsNullOrEmpty(asset.id) || string.IsNullOrEmpty(asset.file)) continue;
                if (!asset.file.StartsWith("assets/", StringComparison.Ordinal)) continue;

                // Exclude oversized 1680x944 shells & 1920x1080 maps from 2048 icon/widget atlases
                if (asset.width > MaxPackableDimension || asset.height > MaxPackableDimension) continue;

                bool belongsToTheme = false;
                bool isIconBucket = false;

                if (asset.id.StartsWith($"themes/{theme}/", StringComparison.Ordinal))
                {
                    belongsToTheme = true;
                    isIconBucket = asset.id.Contains("/icons/", StringComparison.Ordinal) || asset.id.Contains("/pet-", StringComparison.Ordinal);
                }
                else if (asset.id.StartsWith("themes/shared/", StringComparison.Ordinal))
                {
                    belongsToTheme = true;
                    isIconBucket = true;
                }
                else if (includeSharedCommon)
                {
                    if (asset.id.StartsWith("icons/", StringComparison.Ordinal) || asset.id.StartsWith("skills/", StringComparison.Ordinal))
                    {
                        belongsToTheme = true;
                        isIconBucket = true;
                    }
                    else if (asset.id.StartsWith("ui/buttons/", StringComparison.Ordinal) ||
                             asset.id.StartsWith("ui/ui-fidelity-v3/", StringComparison.Ordinal) ||
                             asset.id.StartsWith("ui/monetization-v1/", StringComparison.Ordinal) ||
                             asset.id.StartsWith("ui/tournament-v1/", StringComparison.Ordinal))
                    {
                        belongsToTheme = true;
                        isIconBucket = false;
                    }
                }

                if (!belongsToTheme) continue;

                string srcRel = asset.file.Substring("assets/".Length).Replace('/', Path.DirectorySeparatorChar);
                string srcFull = Path.Combine(packageResolvedRoot, srcRel);
                if (!File.Exists(srcFull)) continue;

                string keyName = BuyuSpriteAtlasRegistry.NormalizeAtlasSpriteKey(asset.id) + ".png";
                string dstAssetPath = (isIconBucket ? iconsFolder : uiCommonFolder) + "/" + keyName;
                if (!File.Exists(dstAssetPath) || new FileInfo(srcFull).Length != new FileInfo(dstAssetPath).Length)
                {
                    File.Copy(srcFull, dstAssetPath, overwrite: true);
                    importedNew = true;
                }

                if (asset.nineSlice != null && asset.nineSlice.Length == 4)
                {
                    bordersByPath[dstAssetPath] = new Vector4(asset.nineSlice[0], asset.nineSlice[1], asset.nineSlice[2], asset.nineSlice[3]);
                }
            }

            if (importedNew)
                AssetDatabase.Refresh();

            // Configure crisp Sprite TextureImporter settings inside Assets/ folder
            foreach (string folder in new[] { iconsFolder, uiCommonFolder })
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!IsValidProjectAsset(path)) continue;
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;
                    bool dirty = false;
                    if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
                    if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                    if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
                    if (!ti.sRGBTexture) { ti.sRGBTexture = true; dirty = true; }
                    if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
                    if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                    if (bordersByPath.TryGetValue(path, out var border) && ti.spriteBorder != border)
                    {
                        ti.spriteBorder = border;
                        dirty = true;
                    }
                    if (dirty) ti.SaveAndReimport();
                }
            }
        }

        // CRITICAL Rule 6 of manage-sprite-atlas: ONLY add sprites from project's Assets/ folder!
        private static bool IsValidProjectAsset(string assetPath)
        {
            return !string.IsNullOrEmpty(assetPath) &&
                   assetPath.StartsWith("Assets/", StringComparison.Ordinal) &&
                   !assetPath.Contains("/Packages/", StringComparison.Ordinal);
        }

        private static bool BuildSingleV2Atlas(string spriteFolder, string atlasPath)
        {
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { spriteFolder });
            UnityEngine.Object[] sprites = guids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(IsValidProjectAsset)
                .OrderBy(p => p, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                .Where(s => s != null)
                .Cast<UnityEngine.Object>()
                .ToArray();

            if (sprites.Length == 0)
                return false;

            SpriteAtlasAsset atlasAsset;
            if (File.Exists(atlasPath))
            {
                atlasAsset = SpriteAtlasAsset.Load(atlasPath);
                var existingRuntimeAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
                if (existingRuntimeAtlas != null)
                {
                    var existingPackables = existingRuntimeAtlas.GetPackables();
                    if (existingPackables != null && existingPackables.Length > 0)
                        atlasAsset.Remove(existingPackables);
                }
            }
            else
            {
                atlasAsset = new SpriteAtlasAsset();
                Directory.CreateDirectory(Path.GetDirectoryName(atlasPath));
            }

            // Two-step V2 authoring pattern: Save -> ImportAsset -> Configure SpriteAtlasImporter -> SaveAndReimport
            atlasAsset.Add(sprites);
            SpriteAtlasAsset.Save(atlasAsset, atlasPath);
            AssetDatabase.ImportAsset(atlasPath);

            var importer = AssetImporter.GetAtPath(atlasPath) as SpriteAtlasImporter;
            if (importer != null)
            {
                importer.includeInBuild = !ExportWebBundle;

                var texSettings = importer.textureSettings;
                texSettings.filterMode = FilterMode.Bilinear;
                texSettings.generateMipMaps = false;
                texSettings.sRGB = true;
                importer.textureSettings = texSettings;

                var packSettings = importer.packingSettings;
                packSettings.padding = 4;               // Hard spec: Padding >= 4px
                packSettings.enableRotation = false;    // Hard spec: Allow Rotation = Off
                packSettings.enableTightPacking = false;// Hard spec: Tight Packing = Off
                packSettings.enableAlphaDilation = true;
                importer.packingSettings = packSettings;

                SetPlatformOverride(importer, "Android", TextureImporterFormat.ASTC_6x6);
                SetPlatformOverride(importer, "iOS", TextureImporterFormat.ASTC_4x4);
                SetPlatformOverride(importer, "WebGL", TextureImporterFormat.ASTC_6x6);

                importer.SaveAndReimport();
            }

            return true;
        }

        private static void SetPlatformOverride(SpriteAtlasImporter importer, string platformName, TextureImporterFormat fmt)
        {
            var ps = new TextureImporterPlatformSettings
            {
                name = platformName,
                overridden = true,
                maxTextureSize = 2048,
                format = fmt,
            };
            importer.SetPlatformSettings(ps);
        }
    }
}
