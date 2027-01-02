using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Buyu
{
    /// <summary>
    /// Cross-platform Buyu artwork loader supporting all 5 target platforms:
    ///   - Unity Editor: loads directly from local UPM packages (com.lhl.buyu.art / com.lhl.buyu.ui-designs).
    ///   - PC / iOS / Android (jar:file://) / WebGL / WeChat Mini-Game (https:// CDN or StreamingAssets):
    ///     preloads textures via UnityWebRequestTexture so Android APK and WebGL/WeChat work seamlessly.
    /// </summary>
    public static class BuyuArtLoader
    {
        public const string DefaultFontFile = "assets/fonts/NotoSansCJKsc-Regular.otf";
        public const string DefaultDisplayFontFile = "assets/fonts/LXGWWenKaiLite-Medium.ttf";
        private const string DatabaseResource = "Buyu/art-database";
        private const string ArtPrefix = "assets/";
        private const string UiPrefix = "designs/ui/";

        private static ArtDatabase database;
        private static string runtimeBaseUrlOverride;

        private static readonly Dictionary<string, Texture2D> Textures =
            new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Font> Fonts =
            new Dictionary<string, Font>(StringComparer.Ordinal);
        private static readonly Dictionary<SpriteKey, Sprite> Sprites =
            new Dictionary<SpriteKey, Sprite>();
        private static readonly HashSet<Texture2D> OwnedTextures = new HashSet<Texture2D>();

        /// <summary>
        /// Optional CDN base URL for WeChat Mini-Game / WebGL remote art hosting
        /// (e.g. "https://cdn.example.com/buyu/BuyuArt"). When empty, falls back
        /// to Application.streamingAssetsPath + "/BuyuArt".
        /// </summary>
        public static string RuntimeArtBaseUrl
        {
            get { return runtimeBaseUrlOverride; }
            set { runtimeBaseUrlOverride = string.IsNullOrWhiteSpace(value) ? null : value.TrimEnd('/'); }
        }

        public static ArtDatabase LoadDatabase()
        {
            if (database != null)
                return database;

            var json = Resources.Load<TextAsset>(DatabaseResource);
            if (json == null || string.IsNullOrWhiteSpace(json.text))
                throw new FileNotFoundException(
                    "Buyu art database is missing or empty: Assets/Resources/" + DatabaseResource + ".json.");

            var parsed = JsonUtility.FromJson<ArtDatabase>(json.text);
            if (parsed == null || parsed.assets == null || parsed.clips == null ||
                parsed.screens == null || parsed.cannons == null ||
                string.IsNullOrWhiteSpace(parsed.fontFile))
                throw new InvalidDataException("Buyu art database is incomplete.");

            database = parsed;
            return database;
        }

        /// <summary>
        /// Asynchronously preloads all runtime artwork required by non-Editor
        /// builds (PC Standalone, Android APK, iOS, WebGL, WeChat Mini-Game) using
        /// UnityWebRequestTexture so jar:file:// and https:// StreamingAssets work.
        /// In Unity Editor this returns immediately because UPM assets load directly.
        /// </summary>
        public static IEnumerator PreloadRuntimeAssetsAsync(
            IEnumerable<string> relativeArtPaths,
            Action<float> onProgress = null)
        {
#if UNITY_EDITOR
            onProgress?.Invoke(1f);
            yield break;
#elif BUYU_PACKAGED_WEBGL
            // The pinned city catalog owns every remote request in packaged players.
            throw new InvalidOperationException("Missing WebGL city package configuration");
#else
            var unique = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var raw in relativeArtPaths)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var normalized = NormalizeArtPath(raw);
                if (!Textures.ContainsKey(normalized) && seen.Add(normalized))
                    unique.Add(normalized);
            }

            if (unique.Count == 0)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            // 6-way parallel batch download so WebGL / WeChat Mini-Game / Android boot smoothly
            const int maxConcurrent = 6;
            int nextIndex = 0;
            int completed = 0;
            var active = new List<(string rel, string url, UnityWebRequest req, UnityWebRequestAsyncOperation op)>(maxConcurrent);

            while (completed < unique.Count)
            {
                while (active.Count < maxConcurrent && nextIndex < unique.Count)
                {
                    string rel = unique[nextIndex++];
                    string url = ToRuntimeAssetUrl(rel);
                    var req = UnityWebRequestTexture.GetTexture(url, nonReadable: true);
                    active.Add((rel, url, req, req.SendWebRequest()));
                }

                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var item = active[i];
                    if (!item.op.isDone) continue;

                    if (item.req.result == UnityWebRequest.Result.Success)
                    {
                        var tex = DownloadHandlerTexture.GetContent(item.req);
                        if (tex != null)
                        {
                            tex.name = item.rel;
                            tex.filterMode = FilterMode.Bilinear;
                            tex.wrapMode = TextureWrapMode.Clamp;
                            tex.hideFlags = HideFlags.DontSave;
                            Textures[item.rel] = tex;
                            OwnedTextures.Add(tex);
                        }
                    }
                    else
                    {
                        Debug.LogError($"[BuyuArtLoader] Failed to load runtime texture ({item.url}): {item.req.error}");
                    }

                    item.req.Dispose();
                    active.RemoveAt(i);
                    completed++;
                    onProgress?.Invoke((float)completed / unique.Count);
                }

                if (completed < unique.Count)
                    yield return null;
            }
#endif
        }

        private static readonly Dictionary<string, (string file, int offset, int size)> Mounted = new(StringComparer.Ordinal);

        // The package gate checks the complete block hash first. Keep only an index
        // in RAM. Decode an original PNG on first use, without unpacking an entire sea.
        internal static void MountBlock(string file, byte[] bytes)
        {
            using var stream = new MemoryStream(bytes, false);
            using var reader = new BinaryReader(stream);
            while (stream.Position < stream.Length)
            {
                int nameSize = reader.ReadInt32(), size = reader.ReadInt32();
                if (nameSize < 1 || nameSize > 1024 || size < 8 || nameSize + (long)size > stream.Length - stream.Position)
                    throw new InvalidDataException("Invalid Buyu art block");
                var name = NormalizeArtPath(System.Text.Encoding.UTF8.GetString(reader.ReadBytes(nameSize)));
                Mounted[name] = (file, (int)stream.Position, size);
                stream.Position += size;
            }
        }

        internal static bool Available(string path) => Mounted.ContainsKey(path) || Textures.ContainsKey(path);

        private static Texture2D ReadMounted(string path)
        {
            var entry = Mounted[path];
            using var stream = File.OpenRead(entry.file);
            stream.Position = entry.offset;
            using var reader = new BinaryReader(stream);
            return DecodePng(path, reader.ReadBytes(entry.size));
        }

#if BUYU_PACKAGED_WEBGL
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int BuyuBootDecode(IntPtr data, int size, IntPtr rgb, int width, int height);

        private static unsafe Texture2D DecodeSplash(string path, TextAsset startup)
        {
            const int width = 1920, height = 1080;
            var data = startup.GetData<byte>();
            if (data.Length < 12 || data[0] != 'B' || data[1] != 'R' || data[2] != 'G' || (data[3] != '2' && data[3] != '3'))
                return DecodePng(path, startup.bytes);
            if ((data[4] | data[5] << 8 | data[6] << 16 | data[7] << 24) != width ||
                (data[8] | data[9] << 8 | data[10] << 16 | data[11] << 24) != height)
                throw new InvalidDataException("Invalid splash dimensions");
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false, false)
            {
                name = path, hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            try
            {
                // Borrow Unity storage for this synchronous call only. Apply discards
                // the writable texture buffer and the caller unloads the TextAsset.
                var rgb = tex.GetRawTextureData<byte>();
                if (rgb.Length != width * height * 3 ||
                    BuyuBootDecode((IntPtr)Unity.Collections.LowLevel.Unsafe.NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(data),
                        data.Length, (IntPtr)Unity.Collections.LowLevel.Unsafe.NativeArrayUnsafeUtility.GetUnsafePtr(rgb),
                        width, height) != 1)
                    throw new InvalidDataException("Invalid WebGL splash");
                tex.Apply(false, true);
            }
            catch
            {
                UnityEngine.Object.Destroy(tex);
                throw;
            }
            OwnedTextures.Add(tex);
            Textures[path] = tex;
            return tex;
        }
#endif

        private static Texture2D DecodePng(string path, byte[] png)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
            {
                name = path, hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            if (!ImageConversion.LoadImage(tex, png, true))
            {
                DestroyOwnedObject(tex);
                throw new InvalidDataException("Invalid packed PNG " + path);
            }
            OwnedTextures.Add(tex);
            Textures[path] = tex;
            return tex;
        }

        // Drop cache references only. Images still visible in a modal keep their sprites
        // until they are replaced and Unity can safely collect the unused assets.
        public static void ReleaseTheme(string theme)
        {
            string prefix = "assets/themes/" + theme + "/";
            foreach (var path in new List<string>(Textures.Keys))
            {
                if (!path.StartsWith(prefix, StringComparison.Ordinal)) continue;
                OwnedTextures.Remove(Textures[path]);
                Textures.Remove(path);
            }
            foreach (var pair in new List<KeyValuePair<SpriteKey, Sprite>>(Sprites))
                if (pair.Value != null && pair.Value.name.StartsWith(prefix, StringComparison.Ordinal))
                    Sprites.Remove(pair.Key);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int BuyuWeb_ReadBootPng(int index, IntPtr destination, int capacity);

        private static Texture2D ReadWebBootPng(string path)
        {
            int index = path.EndsWith("/progress-fill.png", StringComparison.Ordinal) ? 0 : 1;
            int size = BuyuWeb_ReadBootPng(index, IntPtr.Zero, 0);
            if (size == 0) return null; // Other Unity templates can still use bundled Resources.
            if (size < 8 || size > 4 * 1024 * 1024) throw new InvalidDataException(path);
            var bytes = new byte[size];
            var pin = System.Runtime.InteropServices.GCHandle.Alloc(bytes, System.Runtime.InteropServices.GCHandleType.Pinned);
            try
            {
                if (BuyuWeb_ReadBootPng(index, pin.AddrOfPinnedObject(), size) != size)
                    throw new InvalidDataException("Missing web boot image " + path);
            }
            finally { pin.Free(); }
            return DecodePng(path, bytes);
        }
#endif

        public static Texture2D LoadTexture(string file)
        {
            var relativePath = NormalizeArtPath(file);
            if (Textures.TryGetValue(relativePath, out var texture) && texture != null)
                return texture;
            if (Mounted.ContainsKey(relativePath)) return ReadMounted(relativePath);
            if (relativePath == "assets/ui/ui-fidelity-v4/loading-shell-empty.png" ||
                relativePath == "assets/ui/hud/progress-fill.png")
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                var shared = ReadWebBootPng(relativePath);
                if (shared != null) return shared;
#endif
                var startup = Resources.Load<TextAsset>("Buyu/Boot/" + Path.GetFileNameWithoutExtension(relativePath));
                if (startup != null)
                {
                    try
                    {
#if BUYU_PACKAGED_WEBGL
                        if (relativePath == "assets/ui/ui-fidelity-v4/loading-shell-empty.png")
                            return DecodeSplash(relativePath, startup);
#endif
                        return DecodePng(relativePath, startup.bytes);
                    }
                    finally { Resources.UnloadAsset(startup); }
                }
            }

#if UNITY_EDITOR
            if (BuyuClient.Theme.CityPackageGate.Settings != null)
                throw new FileNotFoundException("Not mounted by the package gate: " + relativePath);
            var packagePath = ToEditorPackagePath(relativePath);
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(packagePath);
            if (texture == null)
                throw new FileNotFoundException(
                    "Buyu texture was not imported from the local UPM package: " + packagePath, packagePath);
#else
            // Desktop / iOS direct filesystem fallback when PreloadRuntimeAssetsAsync wasn't called yet.
            var localPath = ToLocalFileStreamingAssetsPath(relativePath);
            if (!string.IsNullOrEmpty(localPath) && File.Exists(localPath))
            {
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                texture.name = relativePath;
                texture.hideFlags = HideFlags.DontSave;
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(localPath), true))
                {
                    DestroyOwnedObject(texture);
                    throw new InvalidDataException("Could not decode Buyu PNG: " + localPath);
                }
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                OwnedTextures.Add(texture);
            }
            else
            {
                throw new FileNotFoundException(
                    $"Buyu runtime texture '{relativePath}' is not preloaded. Call BuyuArtLoader.PreloadRuntimeAssetsAsync before entering the scene on Android/WebGL/WeChat, and run 'Buyu/Build Prep/Export Runtime Art' before building.");
            }
#endif
            Textures[relativePath] = texture;
            return texture;
        }

        public static Sprite LoadSprite(ArtFrame frame)
        {
            ValidateFrame(frame);
            var relativePath = NormalizeArtPath(frame.file);
            var border = GetBorder(frame);
            var key = new SpriteKey(relativePath, frame, border);
            if (Sprites.TryGetValue(key, out var sprite) && sprite != null)
                return sprite;

            var texture = LoadTexture(relativePath);
            if (texture.width != frame.width || texture.height != frame.height)
                throw new InvalidDataException(
                    $"Buyu texture dimensions differ from native frame metadata for {relativePath}: " +
                    $"texture {texture.width}x{texture.height}, metadata {frame.width}x{frame.height}.");

            sprite = Sprite.Create(texture, new Rect(0, 0, frame.width, frame.height),
                new Vector2(frame.pivotX, 1f - frame.pivotY), 100f, 0,
                SpriteMeshType.FullRect, border, false);
            sprite.name = relativePath;
            sprite.hideFlags = HideFlags.DontSave;
            Sprites[key] = sprite;
            return sprite;
        }

        public static Font LoadFont(string file)
        {
            var relativePath = NormalizeArtPath(file);
            if (!relativePath.StartsWith("assets/fonts/", StringComparison.Ordinal))
                throw new ArgumentException("Buyu font must reference assets/fonts/: " + file, nameof(file));

            if (Fonts.TryGetValue(relativePath, out var font) && font != null)
                return font;

#if UNITY_EDITOR
            var packagePath = ToEditorPackagePath(relativePath);
            font = AssetDatabase.LoadAssetAtPath<Font>(packagePath);
            if (font == null)
                throw new FileNotFoundException("Buyu bundled font was not imported: " + packagePath, packagePath);
#else
            var resourcePath = "Buyu/Fonts/" + Path.GetFileNameWithoutExtension(relativePath);
            font = Resources.Load<Font>(resourcePath);
            if (font == null)
                font = Font.CreateDynamicFontFromOSFont(new[] { "PingFang SC", "Microsoft YaHei", "Noto Sans CJK SC", "Heiti SC", "sans-serif" }, 28);
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#endif
            Fonts[relativePath] = font;
            return font;
        }

#if BUYU_PACKAGED_WEBGL
        // Only called after the sole owning screen has been detached. Never evict
        // atlas sprites or the underlying mounted block needed to decode again.
        internal static void ReleaseExclusive(string file)
        {
            string path = NormalizeArtPath(file);
            if (!Textures.TryGetValue(path, out var tex) || !OwnedTextures.Remove(tex)) return;
            Textures.Remove(path);
            foreach (var pair in new List<KeyValuePair<SpriteKey, Sprite>>(Sprites))
            {
                if (pair.Value == null || pair.Value.texture != tex) continue;
                Sprites.Remove(pair.Key);
                DestroyOwnedObject(pair.Value);
            }
            DestroyOwnedObject(tex);
        }
#endif

        public static void ClearSpriteCache()
        {
            foreach (var sprite in Sprites.Values)
                DestroyOwnedObject(sprite);
            Sprites.Clear();
        }

        public static void ClearCaches()
        {
            ClearSpriteCache();
            foreach (var texture in OwnedTextures)
                DestroyOwnedObject(texture);
            OwnedTextures.Clear();
            Textures.Clear();
            Mounted.Clear();
            Fonts.Clear();
            database = null;
        }

        internal static void ValidateFrame(ArtFrame frame)
        {
            if (frame == null)
                throw new ArgumentNullException(nameof(frame), "Buyu frame metadata is null.");
            NormalizeArtPath(frame.file);
            if (frame.width <= 0 || frame.height <= 0)
                throw new InvalidDataException("Buyu frame needs positive native dimensions: " + frame.file);
            if (!IsFinite(frame.pivotX) || !IsFinite(frame.pivotY) ||
                frame.pivotX < 0f || frame.pivotX > 1f || frame.pivotY < 0f || frame.pivotY > 1f)
                throw new InvalidDataException("Buyu frame needs a normalized top-left pivot: " + frame.file);
            if (!IsFinite(frame.displayWidth) || !IsFinite(frame.displayHeight) ||
                frame.displayWidth <= 0f || frame.displayHeight <= 0f)
                throw new InvalidDataException("Buyu frame needs positive display dimensions: " + frame.file);
        }

        private static Vector4 GetBorder(ArtFrame frame)
        {
            var asset = frame as ArtAsset;
            if (asset == null || asset.nineSlice == null || asset.nineSlice.Length == 0)
                return Vector4.zero;
            if (asset.nineSlice.Length != 4)
                throw new InvalidDataException("Buyu nineSlice must have four border values: " + frame.file);
            for (var i = 0; i < 4; i++)
                if (!IsFinite(asset.nineSlice[i]) || asset.nineSlice[i] < 0f)
                    throw new InvalidDataException("Buyu nineSlice has an invalid border: " + frame.file);
            var border = new Vector4(asset.nineSlice[0], asset.nineSlice[1], asset.nineSlice[2], asset.nineSlice[3]);
            if (border.x + border.z > frame.width || border.y + border.w > frame.height)
                throw new InvalidDataException("Buyu nineSlice exceeds native frame size: " + frame.file);
            return border;
        }

        private static string NormalizeArtPath(string file)
        {
            if (string.IsNullOrWhiteSpace(file))
                throw new ArgumentException("Buyu artwork path is empty.", nameof(file));
            var path = file.Trim().Replace('\\', '/');
            if (!path.StartsWith(ArtPrefix, StringComparison.Ordinal) &&
                !path.StartsWith(UiPrefix, StringComparison.Ordinal))
                throw new ArgumentException("Buyu artwork must start with assets/ or designs/ui/: " + file, nameof(file));
            foreach (var segment in path.Split('/'))
                if (segment.Length == 0 || segment == "." || segment == ".." || segment.IndexOf(':') >= 0)
                    throw new ArgumentException("Buyu artwork path is not canonical: " + file, nameof(file));
            return path;
        }

#if UNITY_EDITOR
        private static string ToEditorPackagePath(string relativePath)
        {
            return relativePath.StartsWith(ArtPrefix, StringComparison.Ordinal)
                ? "Packages/com.lhl.buyu.art/" + relativePath.Substring(ArtPrefix.Length)
                : "Packages/com.lhl.buyu.ui-designs/" + relativePath.Substring(UiPrefix.Length);
        }
#else
        private static string ToRuntimeAssetUrl(string relativePath)
        {
            if (!string.IsNullOrEmpty(runtimeBaseUrlOverride))
                return runtimeBaseUrlOverride + "/" + relativePath;

            string root = Application.streamingAssetsPath.TrimEnd('/', '\\');
            if (root.Contains("://") || root.StartsWith("jar:", StringComparison.Ordinal))
                return root + "/BuyuArt/" + relativePath;

            string fullPath = Path.Combine(root, "BuyuArt", relativePath.Replace('/', Path.DirectorySeparatorChar));
            return new Uri(fullPath).AbsoluteUri;
        }

        private static string ToLocalFileStreamingAssetsPath(string relativePath)
        {
            string root = Application.streamingAssetsPath;
            if (root.Contains("://") || root.StartsWith("jar:", StringComparison.Ordinal))
                return null;
            return Path.Combine(root, "BuyuArt", relativePath.Replace('/', Path.DirectorySeparatorChar));
        }
#endif

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static void DestroyOwnedObject(UnityEngine.Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }

        private struct SpriteKey : IEquatable<SpriteKey>
        {
            private readonly string file;
            private readonly int width;
            private readonly int height;
            private readonly float pivotX;
            private readonly float pivotY;
            private readonly Vector4 border;

            public SpriteKey(string file, ArtFrame frame, Vector4 border)
            {
                this.file = file;
                width = frame.width;
                height = frame.height;
                pivotX = frame.pivotX;
                pivotY = frame.pivotY;
                this.border = border;
            }

            public bool Equals(SpriteKey other) =>
                file == other.file && width == other.width && height == other.height &&
                pivotX.Equals(other.pivotX) && pivotY.Equals(other.pivotY) && border.Equals(other.border);

            public override bool Equals(object obj) => obj is SpriteKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = file.GetHashCode();
                    h = h * 397 ^ width;
                    h = h * 397 ^ height;
                    h = h * 397 ^ pivotX.GetHashCode();
                    h = h * 397 ^ pivotY.GetHashCode();
                    return h * 397 ^ border.GetHashCode();
                }
            }
        }
    }
}
