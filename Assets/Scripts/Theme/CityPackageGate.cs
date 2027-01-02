using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Buyu;
using BuyuClient.Art;
using BuyuClient.UI;
using UnityEngine;
using BuyuClient.Net;
using UnityEngine.UI;

namespace BuyuClient.Theme
{
    public interface ICityPackageGate
    {
        bool Busy { get; }
        bool HasFeature(string feature);
        bool IsThemeReadyLocally(ThemeId theme, int sea);
        long EstimatePendingThemeBytes(ThemeId theme, int sea);
        IEnumerator EnsurePortrait(string file);
        IEnumerator EnsureOrientation(UiOrientation orientation, Action ready);
        IEnumerator EnsureFeature(string feature, Action ready);
        IEnumerator Ensure(ThemeId theme, int sea, Action ready, Action cancelled = null);
    }

    // The embedded bootstrap pins the catalog pair. Paths from remote data are never
    // used for cache writes. Only immutable, verified SHA-256 blocks are persisted.
    public sealed class CityPackageGate : ICityPackageGate
    {
        public const int Harbor = 0;
        [Serializable] public sealed class SeaSpecies
        {
            public int sea;
            public int[] indices;
        }
        [Serializable] public sealed class Bootstrap
        {
            public string default_theme, orientation, cdn_base_url, sha256, city_catalog_sha256;
            public bool allow_runtime_theme_switch;
            public SeaSpecies[] sea_species;

            public int[] SpeciesFor(int sea)
            {
                if (sea_species != null)
                    foreach (var stock in sea_species)
                        if (stock.sea == sea && stock.indices?.Length > 0) return stock.indices;
                throw new InvalidDataException($"Missing species for sea {sea}");
            }
        }
        [Serializable] private sealed class City
        {
            public string theme, name, id, sha256, feature;
            public int sea;
            public long size;
        }
        [Serializable] private sealed class Index { public City[] cities, features; }
        [Serializable] private sealed class Pack { public string id; public Block[] blocks; }
        [Serializable] private sealed class Block { public string sha256, portrait; public int size; public bool portraitOnly; }

        public static Bootstrap Settings { get; } = ReadSettings();
        private static Bootstrap ReadSettings()
        {
            var asset = Resources.Load<TextAsset>("Buyu/package-bootstrap");
            return asset == null ? null : JsonUtility.FromJson<Bootstrap>(asset.text);
        }

        private readonly Transform root;
        private readonly BuyuArtCatalog art;
        private readonly Action<float, string> bootProgress;
        private readonly string baseUrl;
        private readonly string cache;
        private readonly HashSet<string> mounted = new();
        private readonly Dictionary<string, Pack> packs = new();
        private Index index;
        private byte[] received;
        private string error;
        private bool cancel;
        private bool actionConfirmed;
        private bool boot = true;
        public bool Busy { get; private set; }

        public CityPackageGate(Transform overlay, BuyuArtCatalog catalog, Action<float, string> progress)
        {
            root = overlay;
            art = catalog;
            bootProgress = progress;
#if UNITY_EDITOR
            cache = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/BuyuArt-v1"));
#else
            cache = Path.Combine(Application.persistentDataPath, "BuyuArt-v1");
#endif
            baseUrl = Settings.cdn_base_url?.TrimEnd('/');
            if (!string.IsNullOrEmpty(baseUrl)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            baseUrl = Application.streamingAssetsPath.TrimEnd('/') + "/BuyuArt";
#else
            var path = Path.Combine(Application.dataPath, "..", "BuyuArt");
            baseUrl = new Uri(Path.GetFullPath(path)).AbsoluteUri.TrimEnd('/');
#endif
        }

        private static bool Valid(byte[] bytes, string hash)
        {
            using var sha = SHA256.Create();
            return string.Equals(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", ""),
                hash, StringComparison.OrdinalIgnoreCase);
        }

        private string CachePath(string hash) => Path.Combine(cache, hash);

        private IEnumerator Fetch(string relative, string hash, Action<long> progress = null)
        {
            received = null;
            if (hash == null || hash.Length != 64 || !Array.TrueForAll(hash.ToCharArray(), Uri.IsHexDigit))
            {
                error = "资源索引无效";
                yield break;
            }
            var file = CachePath(hash);
            try
            {
                if (File.Exists(file))
                {
                    byte[] local = File.ReadAllBytes(file);
                    if (Valid(local, hash)) received = local;
                    else File.Delete(file);
                }
            }
            catch (IOException) { error = "无法读取缓存"; }
            if (error != null || received != null) yield break;
            var req = new BuyuHttp();
            yield return req.Download(baseUrl + "/" + relative, progress, () => cancel);
            if (cancel) yield break;
            if (req.Error != null)
            {
                Debug.LogWarning($"[Buyu] {relative}: {req.Error}");
                error = "资源下载失败";
                yield break;
            }
            byte[] data = req.Data;
            if (data == null || !Valid(data, hash)) { error = "资源校验失败"; yield break; }
            try
            {
                Directory.CreateDirectory(cache);
                File.WriteAllBytes(file + ".part", data);
                File.Move(file + ".part", file);
                received = data;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                error = "无法保存资源，请检查存储空间";
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [Serializable] private sealed class AtlasPack { public string theme; public Block[] blocks; }

        private IEnumerator LoadWebAtlas()
        {
            if (BuyuSpriteAtlasRegistry.HasWebAtlas) yield break;
            var pin = Resources.Load<TextAsset>("Buyu/web-atlas");
            if (pin == null) { error = "资源索引无效"; yield break; }
            var pack = JsonUtility.FromJson<AtlasPack>(pin.text);
            if (pack.theme != Settings.default_theme || pack.blocks == null || pack.blocks.Length == 0)
            { error = "资源版本不匹配"; yield break; }
            int size = 0;
            foreach (var b in pack.blocks) size += b.size;
            var bundleData = new byte[size];
            int offset = 0;
            foreach (var b in pack.blocks)
            {
                yield return Fetch("blocks/" + b.sha256 + ".bin", b.sha256,
                    n => bootProgress((offset + n) / (float)size, "正在进入仙港"));
                if (error != null || cancel) yield break;
                if (received.Length != b.size) { error = "资源长度异常"; yield break; }
                Buffer.BlockCopy(received, 0, bundleData, offset, b.size);
                offset += b.size;
                received = null;
            }
            var request = AssetBundle.LoadFromMemoryAsync(bundleData);
            yield return request;
            var bundle = request.assetBundle;
            if (bundle == null) { error = "资源版本不匹配"; yield break; }
            bool valid = false;
            try
            {
                valid = BuyuSpriteAtlasRegistry.RegisterWebAtlas(pack.theme, bundle.LoadAllAssets<UnityEngine.U2D.SpriteAtlas>());
                if (!valid) error = "资源版本不匹配";
            }
            finally { bundle.Unload(!valid); }
        }
#endif

        private IEnumerator ReadIndex()
        {
            if (index != null) yield break;
            yield return Fetch("theme_catalog.json", Settings.sha256);
            if (cancel || error != null) yield break;
            var info = JsonUtility.FromJson<Bootstrap>(Encoding.UTF8.GetString(received));
            if (info.city_catalog_sha256 != Settings.city_catalog_sha256)
            {
                error = "资源版本不匹配";
                yield break;
            }
            yield return Fetch("city_pack_catalog.json", info.city_catalog_sha256);
            if (!cancel && error == null)
                index = JsonUtility.FromJson<Index>(Encoding.UTF8.GetString(received));
        }

        private readonly HashSet<string> activeFeatures = new(StringComparer.Ordinal);
        public bool HasFeature(string feature) => activeFeatures.Contains(feature);

        private bool TryGetCachedPack(City city, out Pack pack)
        {
            pack = null;
            if (city == null) return false;
            if (packs.TryGetValue(city.id, out pack) && pack?.blocks != null) return true;
            var file = CachePath(city.sha256);
            if (!File.Exists(file)) return false;
            try
            {
                byte[] raw = File.ReadAllBytes(file);
                if (!Valid(raw, city.sha256)) return false;
                var parsed = JsonUtility.FromJson<Pack>(Encoding.UTF8.GetString(raw));
                if (parsed == null || parsed.id != city.id || parsed.blocks == null || parsed.blocks.Length == 0)
                    return false;
                packs[city.id] = pack = parsed;
                return true;
            }
            catch { return false; }
        }

        private bool IsSingleCityReadyLocally(string key, int sea)
        {
            var city = Array.Find(index.cities, c => c.theme == key && c.sea == sea);
            if (!TryGetCachedPack(city, out var pack)) return false;
            bool portrait = BuyuThemeManager.Instance.ActiveOrientation == UiOrientation.Portrait;
            foreach (var block in pack.blocks)
            {
                if (block.portraitOnly && !portrait) continue;
                if (mounted.Contains(block.sha256)) continue;
                var path = CachePath(block.sha256);
                if (!File.Exists(path)) return false;
                try { if (new FileInfo(path).Length != block.size) return false; }
                catch { return false; }
            }
            return true;
        }

        public bool IsThemeReadyLocally(ThemeId theme, int sea)
        {
            if (Settings == null) return true;
            if (theme == BuyuThemeManager.Instance.ActiveTheme && sea == Harbor && !boot) return true;
            if (index?.cities == null) return false;
            string key = BuyuThemeManager.ToThemeKey(theme);
            if (!IsSingleCityReadyLocally(key, Harbor)) return false;
            return sea == Harbor || IsSingleCityReadyLocally(key, sea);
        }

        public long EstimatePendingThemeBytes(ThemeId theme, int sea)
        {
            if (Settings == null) return 0L;
            if (IsThemeReadyLocally(theme, sea)) return 0L;
            if (index?.cities == null) return -1L;
            string key = BuyuThemeManager.ToThemeKey(theme);
            bool portrait = BuyuThemeManager.Instance.ActiveOrientation == UiOrientation.Portrait;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            long pending = 0L;
            foreach (int targetSea in sea == Harbor ? new[] { Harbor } : new[] { Harbor, sea })
            {
                var city = Array.Find(index.cities, c => c.theme == key && c.sea == targetSea);
                if (city == null || !TryGetCachedPack(city, out var pack)) return -1L;
                foreach (var block in pack.blocks)
                {
                    if (block.portraitOnly && !portrait) continue;
                    if (!seen.Add(block.sha256) || mounted.Contains(block.sha256)) continue;
                    var path = CachePath(block.sha256);
                    try { if (File.Exists(path) && new FileInfo(path).Length == block.size) continue; }
                    catch { }
                    pending += block.size;
                }
            }
            return pending;
        }

        public IEnumerator EnsurePortrait(string file)
        {
            if (string.IsNullOrEmpty(file)) throw new ArgumentException(nameof(file));
            return EnsureContent(BuyuThemeManager.Instance.ActiveTheme, Harbor, "friends", null, null, file);
        }

        public IEnumerator EnsureOrientation(UiOrientation orientation, Action ready)
            => EnsureContent(BuyuThemeManager.Instance.ActiveTheme, Harbor, null, ready, null, orientation: orientation);

        public IEnumerator EnsureFeature(string feature, Action ready)
            => EnsureContent(BuyuThemeManager.Instance.ActiveTheme, Harbor, feature, ready, null);

        public IEnumerator Ensure(ThemeId theme, int sea, Action ready, Action cancelled = null)
            => EnsureContent(theme, sea, null, ready, cancelled);

        private IEnumerator EnsureContent(ThemeId theme, int sea, string feature, Action ready, Action cancelled, string portrait = null, UiOrientation? orientation = null)
        {
            if (Busy || sea < Harbor || sea > 4 || (!Settings.allow_runtime_theme_switch &&
                BuyuThemeManager.ToThemeKey(theme) != Settings.default_theme))
            {
                cancelled?.Invoke();
                yield break;
            }
            Busy = true;
            bool success = false;
            try
            {
                do
                {
                    cancel = false;
                    error = null;
                    actionConfirmed = false;
#if UNITY_WEBGL && !UNITY_EDITOR
                    if (boot) yield return LoadWebAtlas();
#endif
                    if (!cancel && error == null) yield return ReadIndex();
                    string key = BuyuThemeManager.ToThemeKey(theme);
                    if (!cancel && error == null) yield return Mount(key, Harbor, orientation: orientation);
                    if (!cancel && error == null && feature != null)
                    {
                        boot = false;
                        yield return Mount(key, Harbor, feature, portrait);
                        if (!cancel && error == null && portrait == null) activeFeatures.Add(feature);
                    }
                    if (!cancel && error == null && sea != Harbor)
                    {
                        boot = false;
                        yield return Mount(key, sea);
                    }
                    if (cancel) break;
                    if (error == null) { success = true; boot = false; break; }
                    if (boot)
                    {
                        bootProgress(0, error + "，点击屏幕重试");
                        while (!Input.GetMouseButtonDown(0) && !Input.GetKeyDown(KeyCode.Return) && Input.touchCount == 0)
                            yield return null;
                        yield return null;
                    }
                    else
                    {
                        bool waiting = true;
                        BuyuUiToolkit.ShowConfirmDialog(root, art, "下载中断", error,
                            () => waiting = false, "重试", () => cancel = true, "暂不进入");
                        while (waiting && !cancel) yield return null;
                    }
                } while (!cancel);
            }
            finally { Busy = false; received = null; }
            if (success) ready?.Invoke();
            else cancelled?.Invoke();
        }

        private IEnumerator Mount(string theme, int sea, string feature = null, string portrait = null, UiOrientation? orientation = null)
        {
            var city = feature == null
                ? Array.Find(index.cities, c => c.theme == theme && c.sea == sea)
                : Array.Find(index.features ?? Array.Empty<City>(), c => c.feature == feature);
            if (city == null) { error = "找不到海域资源"; yield break; }
            if (!packs.TryGetValue(city.id, out var pack))
            {
                yield return Fetch(city.id + ".json", city.sha256);
                if (cancel || error != null) yield break;
                pack = JsonUtility.FromJson<Pack>(Encoding.UTF8.GetString(received));
                if (pack.id != city.id || pack.blocks == null || pack.blocks.Length == 0)
                {
                    error = "海域清单无效";
                    yield break;
                }
                packs.Add(city.id, pack);
            }
            if (portrait != null && !Array.Exists(pack.blocks, b => b.portrait == portrait))
            {
                error = "找不到头像资源";
                yield break;
            }
            long total = 0;
            var missing = new List<Block>();
            foreach (var block in pack.blocks)
            {
                if (block.portraitOnly && (orientation ?? BuyuThemeManager.Instance.ActiveOrientation) != UiOrientation.Portrait)
                    continue;
                if (portrait != null && block.portrait != portrait) continue;
                if (mounted.Contains(block.sha256)) continue;
                var path = CachePath(block.sha256);
                if (File.Exists(path))
                {
                    try
                    {
                        var data = File.ReadAllBytes(path);
                        if (data.Length == block.size && Valid(data, block.sha256))
                        {
                            BuyuArtLoader.MountBlock(path, data);
                            mounted.Add(block.sha256);
                        }
                        else File.Delete(path);
                    }
                    catch (IOException) { error = "读取资源失败"; }
                    if (error != null) yield break;
                    yield return null;
                    if (mounted.Contains(block.sha256)) continue;
                }
                missing.Add(block);
                total += block.size;
            }
            if (total == 0) yield break;
            Debug.Log($"[Buyu] {city.id} missing {missing.Count} blocks ({total} bytes)");
            const float mib = 1048576f;
            Text status = null;
            Slider progressBar = null;
            RectTransform dialog = null;
            // Auto-load only the signed single block for the player's own avatar.
            if (!boot && portrait == null)
            {
                bool isThemeSwitch = feature == null && orientation == null &&
                                     !string.Equals(theme, BuyuThemeManager.Instance.ActiveThemeKey, StringComparison.Ordinal);
                string dlgTitle = isThemeSwitch
                    ? $"切换版本 · {BuyuThemeManager.ToThemeDisplayName(BuyuThemeManager.ParseThemeKey(theme))}"
                    : city.name;
                string dlgBody = isThemeSwitch
                    ? $"该版本未打入当前默认首包，需按需拉取【{city.name}】主题资源包（{total / mib:F1} MiB），校验通过后立即切换。"
                    : $"需要下载 {total / mib:F1} MiB，校验通过后自动进入。";
                string okLabel = isThemeSwitch ? "拉取资源并切换" : "立即下载并进入";
                string cancelLabel = isThemeSwitch ? "暂不切换" : "暂不进入";
                if (!actionConfirmed)
                {
                    bool waiting = true;
                    BuyuUiToolkit.ShowConfirmDialog(root, art, dlgTitle, dlgBody,
                        () => { waiting = false; actionConfirmed = true; }, okLabel, () => cancel = true, cancelLabel);
                    while (waiting && !cancel) yield return null;
                    if (cancel) yield break;
                }
                dialog = BuyuUiToolkit.ShowConfirmDialog(root, art, dlgTitle, "正在连接…",
                    null, null, () => cancel = true, "取消下载");
                status = Array.Find(dialog.GetComponentsInChildren<Text>(true), t => t.name == "Message");
                if (status != null)
                {
                    progressBar = BuyuUiToolkit.CreateJadeSlider(status.transform, art, 0, null, out _);
                    progressBar.interactable = false;
                    var track = (RectTransform)progressBar.transform;
                    track.anchorMin = new Vector2(0, 0);
                    track.anchorMax = new Vector2(1, 0);
                    track.pivot = new Vector2(.5f, 0);
                    track.sizeDelta = new Vector2(0, 40);
                    track.anchoredPosition = Vector2.zero;
                }
            }
            long done = 0;
            float start = Time.realtimeSinceStartup;
            void UpdateProgress(long n)
            {
                float p = Mathf.Clamp01((done + n) / (float)total);
                if (boot) bootProgress(p, "正在进入仙港");
                else if (status != null)
                {
                    progressBar.value = p;
                    float speed = (done + n) / mib / Mathf.Max(.1f, Time.realtimeSinceStartup - start);
                    status.text = $"已下载 {(done + n) / mib:F1} / {total / mib:F1} MiB  {p:P0}\n{speed:F1} MiB/s";
                }
            }
            try
            {
                foreach (var block in missing)
                {
                    if (cancel) break;
                    yield return Fetch("blocks/" + block.sha256 + ".bin", block.sha256, UpdateProgress);
                    if (cancel || error != null) break;
                    if (status != null) status.text = $"正在校验资源  {(done + block.size) / (float)total:P0}";
                    if (received.Length != block.size) { error = "资源长度异常"; break; }
                    BuyuArtLoader.MountBlock(CachePath(block.sha256), received);
                    mounted.Add(block.sha256);
                    done += block.size;
                    received = null;
                    yield return null;
                }
            }
            finally { if (dialog != null) UnityEngine.Object.Destroy(dialog.gameObject); }
            if (!cancel && error == null && boot) bootProgress(1, "资源校验完成");
        }
    }
}
