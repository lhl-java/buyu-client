using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace BuyuClient.Art
{
    /// <summary>
    /// Runtime-only Unity SpriteAtlas V2 Icon & UI Common lookup registry.
    /// Strictly adheres to V2 separation (zero Editor types in runtime code) and caches
    /// SpriteAtlas.GetSprite(key) results to eliminate runtime clone GC allocations.
    /// </summary>
    public static class BuyuSpriteAtlasRegistry
    {
        private static bool _initialized;
#if UNITY_WEBGL && !UNITY_EDITOR
        // Keep the two default-theme atlases available across theme cache resets, like Resources.
        private static SpriteAtlas webIcons, webUi;
        internal static bool HasWebAtlas => webIcons != null && webUi != null;

        internal static bool RegisterWebAtlas(string theme, SpriteAtlas[] atlases)
        {
            var icons = Array.Find(atlases, a => a.name == "Atlas_Icons_" + theme);
            var ui = Array.Find(atlases, a => a.name == "Atlas_UI_Common_" + theme);
            if (icons == null || icons.spriteCount <= 0 || ui == null || ui.spriteCount <= 0) return false;
            webIcons = icons;
            webUi = ui;
            Debug.Log($"[Buyu] WebGL atlas {theme} icons={icons.spriteCount} ui={ui.spriteCount}");
            return true;
        }
#endif
        private static readonly Dictionary<string, SpriteAtlas> LoadedAtlases = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, Sprite> CachedSprites = new(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            SpriteAtlasManager.atlasRequested -= HandleAtlasRequested;
            SpriteAtlasManager.atlasRequested += HandleAtlasRequested;
        }

        private static void HandleAtlasRequested(string tag, Action<SpriteAtlas> callback)
        {
            var atlas = LoadAtlas(tag);
            if (atlas != null)
                callback?.Invoke(atlas);
        }

        public static SpriteAtlas LoadAtlas(string atlasName)
        {
            if (string.IsNullOrEmpty(atlasName)) return null;
            if (LoadedAtlases.TryGetValue(atlasName, out var cached) && cached != null)
                return cached;

#if UNITY_WEBGL && !UNITY_EDITOR
            if (webIcons != null && atlasName == webIcons.name) return webIcons;
            if (webUi != null && atlasName == webUi.name) return webUi;
#endif
            var atlas = Resources.Load<SpriteAtlas>("Buyu/Atlases/" + atlasName);
            if (atlas != null)
                LoadedAtlases[atlasName] = atlas;
            return atlas;
        }

        public static string NormalizeAtlasSpriteKey(string assetId)
        {
            if (string.IsNullOrEmpty(assetId)) return string.Empty;
            return assetId.Trim().Replace("/", "__");
        }

        public static Sprite TryGetSprite(string themeKey, string assetId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(assetId)) return null;
            string tKey = string.IsNullOrEmpty(themeKey) ? "dao_q" : themeKey;
            string spriteKey = NormalizeAtlasSpriteKey(assetId);
            string cacheKey = tKey + "::" + spriteKey;
            if (CachedSprites.TryGetValue(cacheKey, out var hit) && hit != null)
                return hit;

            // Search Icons atlas first for icon/*, skills/*, pets/*, then UI_Common atlas
            bool preferIcons = assetId.StartsWith("icons/", StringComparison.Ordinal) ||
                               assetId.StartsWith("skills/", StringComparison.Ordinal) ||
                               assetId.Contains("/pet-", StringComparison.Ordinal);

            string firstAtlas = preferIcons ? $"Atlas_Icons_{tKey}" : $"Atlas_UI_Common_{tKey}";
            string secondAtlas = preferIcons ? $"Atlas_UI_Common_{tKey}" : $"Atlas_Icons_{tKey}";

            var spr = QueryAtlas(firstAtlas, spriteKey) ?? QueryAtlas(secondAtlas, spriteKey);
            if (spr == null)
            {
                // Shared gameplay icons fall back to the configured default-priority icon atlas (or dao_q in multi-theme Editor)
                string defaultTheme = BuyuClient.Theme.CityPackageGate.Settings?.default_theme;
                if (!string.IsNullOrEmpty(defaultTheme) && !string.Equals(tKey, defaultTheme, StringComparison.Ordinal))
                    spr = QueryAtlas($"Atlas_Icons_{defaultTheme}", spriteKey);
                if (spr == null && !string.Equals(tKey, "dao_q", StringComparison.Ordinal))
                    spr = QueryAtlas("Atlas_Icons_dao_q", spriteKey);
            }
            if (spr != null)
            {
                spr.hideFlags = HideFlags.DontSave;
                CachedSprites[cacheKey] = spr;
            }
            return spr;
        }

        private static Sprite QueryAtlas(string atlasName, string spriteKey)
        {
            var atlas = LoadAtlas(atlasName);
            if (atlas == null || atlas.spriteCount <= 0) return null;
            return atlas.GetSprite(spriteKey);
        }

        public static void ReleaseTheme(string key)
        {
            foreach (var name in new List<string>(CachedSprites.Keys))
                if (name.StartsWith(key + "::", StringComparison.Ordinal)) CachedSprites.Remove(name);
            LoadedAtlases.Remove("Atlas_Icons_" + key);
            LoadedAtlases.Remove("Atlas_UI_Common_" + key);
        }

        public static void ClearCache()
        {
            foreach (var spr in CachedSprites.Values)
            {
                if (spr == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(spr);
                else UnityEngine.Object.DestroyImmediate(spr);
            }
            CachedSprites.Clear();
            LoadedAtlases.Clear();
        }
    }
}
