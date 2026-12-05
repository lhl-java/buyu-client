using System;
using Buyu;
using BuyuClient.Art;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.UI
{
    /// <summary>
    /// Exact same-canvas right-edge clipped progress bar matching multiplayer-v1
    /// specifications for boss-health (1248x240, fillRect [214,134,1035,170]) and
    /// cannon-rage-energy (1248x240, fillRect [201,119,1049,163]) plus optional
    /// full-energy aura overlay.
    /// </summary>
    public sealed class BuyuClippedBar : MonoBehaviour
    {
        private RectTransform _maskRect;
        private Image _auraImage;
        private Text _label;
        private float _fillLeftNorm;
        private float _fillSpanNorm;
        private bool _auraActive;

        public static BuyuClippedBar Create(
            Transform parent,
            BuyuArtCatalog catalog,
            string frameId,
            string fillId,
            string auraId,
            Vector2 displaySize,
            Rect fillRectSourcePx,
            Vector2 sourceCanvasPx,
            int labelFontSize)
        {
            var go = new GameObject($"Bar_{frameId}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var bar = go.AddComponent<BuyuClippedBar>();

            var frameImg = go.GetComponent<Image>();
            frameImg.sprite = catalog.LoadSprite(frameId);
            frameImg.type = Image.Type.Simple;
            frameImg.raycastTarget = false;
            var rootRt = frameImg.rectTransform;
            rootRt.sizeDelta = displaySize;

            bar._fillLeftNorm = fillRectSourcePx.xMin / sourceCanvasPx.x;
            bar._fillSpanNorm = (fillRectSourcePx.xMax - fillRectSourcePx.xMin) / sourceCanvasPx.x;

            // Clipping mask aligned strictly to [fillLeftNorm, fillLeftNorm + span * ratio]
            var maskGo = new GameObject("FillClipMask", typeof(RectTransform), typeof(RectMask2D));
            maskGo.transform.SetParent(rootRt, false);
            bar._maskRect = maskGo.GetComponent<RectTransform>();
            bar._maskRect.anchorMin = new Vector2(bar._fillLeftNorm, 0f);
            bar._maskRect.anchorMax = new Vector2(bar._fillLeftNorm, 1f);
            bar._maskRect.offsetMin = Vector2.zero;
            bar._maskRect.offsetMax = Vector2.zero;

            // Fill artwork kept at exact same canvas size & pixel origin as frame!
            var fillGo = new GameObject("FillArt", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bar._maskRect, false);
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.sprite = catalog.LoadSprite(fillId);
            fillImg.type = Image.Type.Simple;
            fillImg.raycastTarget = false;
            var fillRt = fillImg.rectTransform;
            fillRt.anchorMin = fillRt.anchorMax = new Vector2(0f, 0.5f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.anchoredPosition = new Vector2(-bar._fillLeftNorm * displaySize.x, 0f);
            fillRt.sizeDelta = displaySize;

            if (!string.IsNullOrEmpty(auraId))
            {
                var auraGo = new GameObject("AuraOverlay", typeof(RectTransform), typeof(Image));
                auraGo.transform.SetParent(rootRt, false);
                bar._auraImage = auraGo.GetComponent<Image>();
                bar._auraImage.sprite = catalog.LoadSprite(auraId);
                bar._auraImage.type = Image.Type.Simple;
                bar._auraImage.raycastTarget = false;
                BuyuUiToolkit.StretchFull(bar._auraImage.rectTransform);
                bar._auraImage.gameObject.SetActive(false);
            }

            if (labelFontSize > 0)
            {
                bar._label = BuyuUiToolkit.CreateText(rootRt, "BarLabel", catalog.PrimaryFont, "", labelFontSize, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
                BuyuUiToolkit.AddTextOutline(bar._label, 0.85f);
                var lblRt = bar._label.rectTransform;
                float topNorm = 1f - (fillRectSourcePx.yMin / sourceCanvasPx.y);
                float botNorm = 1f - (fillRectSourcePx.yMax / sourceCanvasPx.y);
                lblRt.anchorMin = new Vector2(bar._fillLeftNorm, Mathf.Clamp01(botNorm - 0.14f));
                lblRt.anchorMax = new Vector2(bar._fillLeftNorm + bar._fillSpanNorm, Mathf.Clamp01(topNorm + 0.14f));
                lblRt.offsetMin = lblRt.offsetMax = Vector2.zero;
            }

            return bar;
        }

        public void SetProgress(float ratio01, string labelText = null, bool showAura = false)
        {
            float clamped = Mathf.Clamp01(ratio01);
            if (_maskRect != null)
            {
                _maskRect.anchorMin = new Vector2(_fillLeftNorm, 0f);
                _maskRect.anchorMax = new Vector2(_fillLeftNorm + _fillSpanNorm * clamped, 1f);
                _maskRect.offsetMin = _maskRect.offsetMax = Vector2.zero;
            }
            if (_label != null && labelText != null)
                _label.text = labelText;

            _auraActive = showAura;
            if (_auraImage != null && _auraImage.gameObject.activeSelf != showAura)
                _auraImage.gameObject.SetActive(showAura);
        }

        private void Update()
        {
            if (_auraActive && _auraImage != null)
            {
                float alpha = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 7f);
                _auraImage.color = new Color(1f, 1f, 1f, alpha);
            }
        }
    }

    /// <summary>
    /// Renders gold jackpot numbers ("+12,500", "×300") from the 13 independent
    /// jackpot-glyphs PNGs using Codex's exact advancePx & uniformDisplayScale.
    /// </summary>
    public static class BuyuArtNumberStrip
    {
        public static RectTransform Create(Transform parent, BuyuArtCatalog catalog, string text, float scale = 0.22f)
        {
            var container = new GameObject("ArtNumberStrip", typeof(RectTransform));
            container.transform.SetParent(parent, false);
            var rootRt = container.GetComponent<RectTransform>();
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);

            float cursorX = 0f;
            float maxHeight = 0f;
            var placed = new System.Collections.Generic.List<(RectTransform rt, float x, float w)>();

            foreach (char ch in text)
            {
                string id = BuyuArtCatalog.GetJackpotGlyphAssetId(ch);
                if (id == null || !catalog.HasAsset(id)) continue;

                var asset = catalog.GetAsset(id);
                float w = asset.width * scale;
                float h = asset.height * scale;
                float adv = (ch == ',' ? 124f : 268f) * scale;

                var img = BuyuUiToolkit.CreateImage(rootRt, $"G_{ch}", BuyuArtLoader.LoadSprite(asset));
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(w, h);
                placed.Add((img.rectTransform, cursorX + adv * 0.5f, w));

                cursorX += adv;
                if (h > maxHeight) maxHeight = h;
            }

            rootRt.sizeDelta = new Vector2(Mathf.Max(1f, cursorX), Mathf.Max(1f, maxHeight));
            foreach (var p in placed)
                p.rt.anchoredPosition = new Vector2(p.x, 0f);

            return rootRt;
        }
    }

    /// <summary>
    /// Timed shoal / Boss arrival banner using banner-shoal-arrival or
    /// banner-boss-arrival with live title positioned strictly inside contentRect.
    /// </summary>
    public sealed class BuyuArrivalBanner : MonoBehaviour
    {
        private CanvasGroup _cg;
        private float _elapsed;
        private float _duration;

        public static void Show(Transform parent, BuyuArtCatalog catalog, bool isBoss, string title, float durationSec = 2.8f)
        {
            string id = isBoss ? BuyuArtCatalog.BannerBossArrival : BuyuArtCatalog.BannerShoalArrival;
            var asset = catalog.GetAsset(id);

            var go = new GameObject(isBoss ? "BossArrivalBanner" : "ShoalArrivalBanner", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = BuyuArtLoader.LoadSprite(asset);
            img.raycastTarget = false;

            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.72f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(asset.displayWidth, asset.displayHeight);

            // Source contentRect: shoal [502,126,1468,244]/1969x326; boss [489,123,1552,245]/2031x324
            float l = isBoss ? 489f / 2031f : 502f / 1969f;
            float r = isBoss ? 1552f / 2031f : 1468f / 1969f;
            float t = isBoss ? 123f / 324f : 126f / 326f;
            float b = isBoss ? 245f / 324f : 244f / 326f;

            var txt = BuyuUiToolkit.CreateText(rt, "BannerTitle", catalog.DisplayFont, title, 34, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 20);
            BuyuUiToolkit.AddTextShadow(txt, 0.85f);
            txt.rectTransform.anchorMin = new Vector2(l, 1f - b);
            txt.rectTransform.anchorMax = new Vector2(r, 1f - t);
            txt.rectTransform.offsetMin = txt.rectTransform.offsetMax = Vector2.zero;

            var comp = go.AddComponent<BuyuArrivalBanner>();
            comp._cg = go.GetComponent<CanvasGroup>();
            comp._duration = durationSec;
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }
            float fadeIn = Mathf.Clamp01(_elapsed / 0.25f);
            float fadeOut = Mathf.Clamp01((_duration - _elapsed) / 0.45f);
            _cg.alpha = Mathf.Min(fadeIn, fadeOut);
        }
    }

    /// <summary>
    /// Spinning jackpot dial ring (jackpot-dial-ring) + art-glyph payout number
    /// shown on high-multiplier catches and Boss co-op kills.
    /// </summary>
    public sealed class BuyuJackpotOverlay : MonoBehaviour
    {
        private RectTransform _ringRt;
        private CanvasGroup _cg;
        private float _elapsed;
        private float _duration;

        public static void Show(Transform parent, BuyuArtCatalog catalog, string headline, long rewardCoins, float durationSec = 2.6f)
        {
            var go = new GameObject("JackpotOverlay", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var rootRt = go.GetComponent<RectTransform>();
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.54f);
            rootRt.sizeDelta = new Vector2(460f, 460f);

            var ringImg = BuyuUiToolkit.CreateImage(rootRt, "JackpotRing", catalog.LoadSprite(BuyuArtCatalog.JackpotDialRing));
            ringImg.rectTransform.anchorMin = ringImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ringImg.rectTransform.sizeDelta = new Vector2(420f, 418f);

            var titleLbl = BuyuUiToolkit.CreateText(rootRt, "Headline", catalog.DisplayFont, headline, 28, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 18);
            BuyuUiToolkit.AddTextOutline(titleLbl, 0.85f);
            titleLbl.rectTransform.anchorMin = titleLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.68f);
            titleLbl.rectTransform.sizeDelta = new Vector2(360f, 44f);

            var numRt = BuyuArtNumberStrip.Create(rootRt, catalog, $"+{rewardCoins:N0}", 0.20f);
            numRt.anchoredPosition = new Vector2(0f, -18f);

            var comp = go.AddComponent<BuyuJackpotOverlay>();
            comp._ringRt = ringImg.rectTransform;
            comp._cg = go.GetComponent<CanvasGroup>();
            comp._duration = durationSec;
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }
            if (_ringRt != null)
                _ringRt.Rotate(0f, 0f, -24f * Time.unscaledDeltaTime);
            float scale = _elapsed < 0.22f ? Mathf.Lerp(0.4f, 1.05f, _elapsed / 0.22f) : 1f;
            transform.localScale = Vector3.one * scale;
            _cg.alpha = Mathf.Clamp01((_duration - _elapsed) / 0.4f);
        }
    }

    /// <summary>
    /// 9-sliced multiplayer chat bubble (chat-bubble, source 9-slice [583,65,115,62])
    /// carrying a tactical emote icon + message above/below a cannon seat.
    /// </summary>
    public sealed class BuyuSeatChatBubble : MonoBehaviour
    {
        private CanvasGroup _cg;
        private float _elapsed;
        private float _duration;

        public static void Show(Transform parent, BuyuArtCatalog catalog, Vector2 stagePos, string emoteIconId, string text, float durationSec = 2.8f)
        {
            var go = new GameObject("SeatChatBubble", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.sprite = catalog.LoadSprite(BuyuArtCatalog.ChatBubble);
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 1f / 0.3f; // Respect Codex's 0.3 corner scale spec
            bg.raycastTarget = false;

            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = stagePos;
            float width = Mathf.Clamp(120f + text.Length * 21f, 250f, 430f);
            rt.sizeDelta = new Vector2(width, 76f);

            var icon = BuyuUiToolkit.CreateImage(rt, "EmoteIcon", catalog.LoadSprite(emoteIconId));
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.56f);
            icon.rectTransform.anchoredPosition = new Vector2(36f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(44f, 44f);

            var lbl = BuyuUiToolkit.CreateText(rt, "BubbleText", catalog.PrimaryFont, text, 18, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft);
            lbl.rectTransform.anchorMin = Vector2.zero;
            lbl.rectTransform.anchorMax = Vector2.one;
            lbl.rectTransform.offsetMin = new Vector2(66f, 16f);
            lbl.rectTransform.offsetMax = new Vector2(-22f, -10f);

            var comp = go.AddComponent<BuyuSeatChatBubble>();
            comp._cg = go.GetComponent<CanvasGroup>();
            comp._duration = durationSec;
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }
            _cg.alpha = Mathf.Clamp01((_duration - _elapsed) / 0.4f);
        }
    }

    /// <summary>
    /// Dedicated multiplayer-v2 Co-op Focus Combo Badge (table-combo-badge,
    /// 2048x379, contentRect [491,128,1643,245]) shown when 2..4 teammates focus
    /// the same Boss or high-multiplier fish.
    /// </summary>
    public sealed class BuyuTableComboBadge : MonoBehaviour
    {
        private CanvasGroup _cg;
        private float _elapsed;
        private float _duration;

        public static void Show(Transform parent, BuyuArtCatalog catalog, Vector2 stagePos, uint focusCount, float durationSec = 1.8f)
        {
            var asset = catalog.GetAsset(BuyuArtCatalog.TableComboBadge);
            var go = new GameObject("TableComboBadge", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = BuyuArtLoader.LoadSprite(asset);
            img.raycastTarget = false;

            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = stagePos;
            rt.sizeDelta = new Vector2(asset.displayWidth, asset.displayHeight);

            float mult = 1f + 0.15f * Math.Max(1u, focusCount - 1u);
            var txt = BuyuUiToolkit.CreateText(rt, "ComboText", catalog.DisplayFont,
                $"同桌 {focusCount} 人合击 ×{mult:0.00}", 24, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 15);
            BuyuUiToolkit.AddTextShadow(txt, 0.85f);
            // Exact contentRect [491, 128, 1643, 245) on 2048x379
            txt.rectTransform.anchorMin = new Vector2(491f / 2048f, 1f - 245f / 379f);
            txt.rectTransform.anchorMax = new Vector2(1643f / 2048f, 1f - 128f / 379f);
            txt.rectTransform.offsetMin = txt.rectTransform.offsetMax = Vector2.zero;

            var comp = go.AddComponent<BuyuTableComboBadge>();
            comp._cg = go.GetComponent<CanvasGroup>();
            comp._duration = durationSec;
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }
            float punch = _elapsed < 0.16f ? Mathf.Lerp(0.65f, 1.08f, _elapsed / 0.16f) : Mathf.Lerp(1.08f, 1f, Mathf.Clamp01((_elapsed - 0.16f) / 0.18f));
            transform.localScale = Vector3.one * punch;
            ((RectTransform)transform).anchoredPosition += new Vector2(0f, 22f * Time.unscaledDeltaTime);
            _cg.alpha = Mathf.Clamp01((_duration - _elapsed) / 0.45f);
        }
    }

    /// <summary>
    /// Dedicated multiplayer-v2 Boss Counter-Attack Warning Plaque
    /// (boss-counter-warning, 2048x343, contentRect [492,115,1720,232]) with
    /// live countdown telling the table to activate SKILL_GUARD for rebound.
    /// </summary>
    public sealed class BuyuBossCounterWarning : MonoBehaviour
    {
        private CanvasGroup _cg;
        private Text _label;
        private string _prefix;
        private float _remaining;
        private float _total;

        public static void Show(Transform parent, BuyuArtCatalog catalog, string prefix, float durationSec = 2.5f)
        {
            var asset = catalog.GetAsset(BuyuArtCatalog.BossCounterWarning);
            var go = new GameObject("BossCounterWarning", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = BuyuArtLoader.LoadSprite(asset);
            img.raycastTarget = false;

            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.78f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(asset.displayWidth, asset.displayHeight);

            var txt = BuyuUiToolkit.CreateText(rt, "WarningText", catalog.DisplayFont, prefix, 28, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 17);
            BuyuUiToolkit.AddTextShadow(txt, 0.85f);
            // Exact contentRect [492, 115, 1720, 232) on 2048x343
            txt.rectTransform.anchorMin = new Vector2(492f / 2048f, 1f - 232f / 343f);
            txt.rectTransform.anchorMax = new Vector2(1720f / 2048f, 1f - 115f / 343f);
            txt.rectTransform.offsetMin = txt.rectTransform.offsetMax = Vector2.zero;

            var comp = go.AddComponent<BuyuBossCounterWarning>();
            comp._cg = go.GetComponent<CanvasGroup>();
            comp._label = txt;
            comp._prefix = prefix;
            comp._remaining = Mathf.Max(0.4f, durationSec);
            comp._total = comp._remaining;
        }

        private void Update()
        {
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            if (_label != null)
                _label.text = $"{_prefix} ({_remaining:0.0}s)";
            float pulse = 0.96f + 0.04f * Mathf.Sin(Time.unscaledTime * 14f);
            transform.localScale = Vector3.one * pulse;
            _cg.alpha = Mathf.Clamp01(_remaining / Mathf.Min(0.35f, _total));
        }
    }

    /// <summary>
    /// Seamless horizontal tiled/stretched purple lightning chain beam
    /// (fx/fx-chain-lightning/beam-segment, 1774x288, left anchor [0,0.5], +X)
    /// connecting a captured Chain Lightning fish to swept nearby fishes.
    /// </summary>
    public sealed class BuyuChainLightningBeam : MonoBehaviour
    {
        private CanvasGroup _cg;
        private float _elapsed;
        private const float Duration = 0.42f;

        public static void Spawn(Transform fxLayer, BuyuArtCatalog catalog, Vector2 fromStage, Vector2 toStage)
        {
            Vector2 delta = toStage - fromStage;
            float dist = delta.magnitude;
            if (dist < 6f) return;

            var asset = catalog.GetAsset(BuyuArtCatalog.ChainLightningBeam);
            var sprite = BuyuArtLoader.LoadSprite(asset);

            var rootGo = new GameObject("FX_ChainLightningBeam", typeof(RectTransform), typeof(CanvasGroup));
            rootGo.transform.SetParent(fxLayer, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0f, 0.5f);
            rootRt.anchoredPosition = fromStage;
            rootRt.sizeDelta = new Vector2(dist, 46f);
            rootRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

            // Repeat full seamless beam segments along +X (keeping Y proportional & endpoints flush)
            int segments = Mathf.Max(1, Mathf.RoundToInt(dist / 220f));
            float segLen = dist / segments;
            for (int i = 0; i < segments; i++)
            {
                var seg = BuyuUiToolkit.CreateImage(rootRt, $"Seg_{i}", sprite);
                var sRt = seg.rectTransform;
                sRt.anchorMin = sRt.anchorMax = new Vector2(0f, 0.5f);
                sRt.pivot = new Vector2(0f, 0.5f);
                sRt.anchoredPosition = new Vector2(i * segLen, 0f);
                sRt.sizeDelta = new Vector2(segLen + 1f, 46f);
            }

            var comp = rootGo.AddComponent<BuyuChainLightningBeam>();
            comp._cg = rootGo.GetComponent<CanvasGroup>();
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= Duration)
            {
                Destroy(gameObject);
                return;
            }
            float flicker = 0.80f + 0.20f * Mathf.Sin(_elapsed * 55f);
            _cg.alpha = Mathf.Clamp01((Duration - _elapsed) / 0.18f) * flicker;
        }
    }

    /// <summary>Gentle breathing/floating motion for full-body Classical Daoist Q-style heroes.</summary>
    public sealed class BuyuHeroIdleBob : MonoBehaviour
    {
        private Vector2 _basePos;
        private RectTransform _rt;
        private bool _captured;

        private void OnEnable()
        {
            _rt = GetComponent<RectTransform>();
            if (_rt != null && !_captured)
            {
                _basePos = _rt.anchoredPosition;
                _captured = true;
            }
        }

        private void Update()
        {
            if (_rt == null) return;
            float t = Time.unscaledTime;
            _rt.anchoredPosition = _basePos + new Vector2(0f, Mathf.Sin(t * 2.1f) * 6f);
            float breath = 1f + 0.014f * Mathf.Sin(t * 2.1f);
            _rt.localScale = new Vector3(1f, breath, 1f);
        }
    }

    /// <summary>
    /// Multiplayer-v3 Item 1: Persistent top HUD Three-Realms Faction Bond badge (42x42)
    /// plus dramatic centered 140x140 activation banner when 2..4 teammates activate
    /// 三国齐心 / 梁山聚义 / 齐天闹海.
    /// </summary>
    public sealed class BuyuFactionBondBadge : MonoBehaviour
    {
        private Image _emblem;
        private Text _titleLabel;
        private Text _descLabel;
        private BuyuArtCatalog _catalog;

        public static BuyuFactionBondBadge Create(Transform parent, BuyuArtCatalog catalog, Vector2 anchor, Vector2 anchoredPos)
        {
            var go = new GameObject("FactionBondBadge", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.sprite = catalog.LoadSprite("ui/hud/resource-capsule");
            BuyuUiToolkit.ApplySlicedHeightScale(bg, 74f);
            bg.raycastTarget = false;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(316f, 74f);

            var emblem = BuyuUiToolkit.CreateImage(rt, "BondEmblem", catalog.LoadSprite(BuyuArtCatalog.BondThreeKingdoms));
            emblem.preserveAspect = true;
            emblem.rectTransform.anchorMin = emblem.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            emblem.rectTransform.anchoredPosition = new Vector2(38f, 0f);
            emblem.rectTransform.sizeDelta = new Vector2(46f, 46f);

            // Light cream resource-capsule surface -> high-contrast InkAmber & DarkInk text (never light-on-cream!)
            var title = BuyuUiToolkit.CreateText(rt, "BondTitle", catalog.DisplayFont, "", 15, BuyuUiToolkit.InkAmber, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            title.rectTransform.pivot = new Vector2(0f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(68f, 14f);
            title.rectTransform.sizeDelta = new Vector2(198f, 22f);

            var desc = BuyuUiToolkit.CreateText(rt, "BondDesc", catalog.PrimaryFont, "", 12, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 9);
            desc.lineSpacing = 0.88f;
            desc.rectTransform.anchorMin = desc.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            desc.rectTransform.pivot = new Vector2(0f, 0.5f);
            desc.rectTransform.anchoredPosition = new Vector2(68f, -12f);
            desc.rectTransform.sizeDelta = new Vector2(198f, 24f);

            var comp = go.AddComponent<BuyuFactionBondBadge>();
            comp._catalog = catalog;
            comp._emblem = emblem;
            comp._titleLabel = title;
            comp._descLabel = desc;
            go.SetActive(false);
            return comp;
        }

        public void ApplyBond(BuyuClient.Proto.Fishing.FactionBondInfo bond)
        {
            if (bond == null || bond.BondType == BuyuClient.Proto.Fishing.FactionBondType.FactionBondNone || bond.MemberCount < 2)
            {
                gameObject.SetActive(false);
                return;
            }
            string iconId = BuyuArtCatalog.GetFactionBondIconId(bond.BondType);
            if (!string.IsNullOrEmpty(iconId))
                _emblem.sprite = _catalog.LoadSprite(iconId);
            _titleLabel.text = $"【{bond.Title}】{bond.MemberCount} 人羁绊";
            _descLabel.text = bond.BonusDesc;
            gameObject.SetActive(true);
        }

        public static void ShowActivationBanner(Transform parent, BuyuArtCatalog catalog, BuyuClient.Proto.Fishing.FactionBondInfo bond)
        {
            if (bond == null || bond.BondType == BuyuClient.Proto.Fishing.FactionBondType.FactionBondNone) return;
            string iconId = BuyuArtCatalog.GetFactionBondIconId(bond.BondType);
            if (string.IsNullOrEmpty(iconId)) return;

            BuyuCelebrationBanner.Show(
                parent, catalog, iconId,
                $"三界羁绊激活 · {bond.Title}（{bond.MemberCount}人）",
                bond.BonusDesc, 2.9f);
        }
    }

    /// <summary>
    /// Dedicated Spring-Festival celebration banner (celebration-banner, 1280x280 -> 640x140)
    /// used for Three-Realms Faction Bond activations and 60s Fishing King Race champion reveals.
    /// </summary>
    public static class BuyuCelebrationBanner
    {
        public static void Show(
            Transform parent,
            BuyuArtCatalog catalog,
            string crestIconId,
            string titleText,
            string subtitleText,
            float durationSec = 3.0f)
        {
            var bannerAsset = catalog.GetAsset(BuyuArtCatalog.CelebrationBanner);
            var go = new GameObject("CelebrationBanner", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var rootRt = go.GetComponent<RectTransform>();
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.66f);
            rootRt.sizeDelta = new Vector2(bannerAsset.displayWidth, bannerAsset.displayHeight + 90f);

            var plaque = BuyuUiToolkit.CreateImage(rootRt, "BannerArt", BuyuArtLoader.LoadSprite(bannerAsset));
            plaque.rectTransform.anchorMin = plaque.rectTransform.anchorMax = new Vector2(0.5f, 0.36f);
            plaque.rectTransform.sizeDelta = new Vector2(bannerAsset.displayWidth, bannerAsset.displayHeight);

            if (!string.IsNullOrEmpty(crestIconId) && catalog.HasAsset(crestIconId))
            {
                var emblem = BuyuUiToolkit.CreateImage(rootRt, "CrestEmblem", catalog.LoadSprite(crestIconId));
                emblem.preserveAspect = true;
                emblem.rectTransform.anchorMin = emblem.rectTransform.anchorMax = new Vector2(0.5f, 0.84f);
                emblem.rectTransform.sizeDelta = new Vector2(106f, 106f);
            }

            var title = BuyuUiToolkit.CreateText(plaque.rectTransform, "Title", catalog.DisplayFont,
                titleText, 22, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 15);
            title.rectTransform.anchorMin = new Vector2(0.22f, 0.44f);
            title.rectTransform.anchorMax = new Vector2(0.78f, 0.68f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

            var sub = BuyuUiToolkit.CreateText(plaque.rectTransform, "Subtitle", catalog.PrimaryFont,
                subtitleText, 16, BuyuUiToolkit.InkAmber, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 12);
            sub.rectTransform.anchorMin = new Vector2(0.22f, 0.22f);
            sub.rectTransform.anchorMax = new Vector2(0.78f, 0.44f);
            sub.rectTransform.offsetMin = sub.rectTransform.offsetMax = Vector2.zero;

            var anim = go.AddComponent<BuyuTimedFadeBanner>();
            anim.Initialize(go.GetComponent<CanvasGroup>(), durationSec);
        }
    }

    internal sealed class BuyuTimedFadeBanner : MonoBehaviour
    {
        private CanvasGroup _cg;
        private float _elapsed;
        private float _duration;

        public void Initialize(CanvasGroup cg, float duration)
        {
            _cg = cg;
            _duration = duration;
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= _duration) { Destroy(gameObject); return; }
            float fadeIn = Mathf.Clamp01(_elapsed / 0.22f);
            float fadeOut = Mathf.Clamp01((_duration - _elapsed) / 0.45f);
            if (_cg != null) _cg.alpha = Mathf.Min(fadeIn, fadeOut);
            float scale = _elapsed < 0.2f ? Mathf.Lerp(0.7f, 1.04f, _elapsed / 0.2f) : 1f;
            transform.localScale = Vector3.one * scale;
        }
    }

    /// <summary>
    /// Multiplayer-v3 Item 3: 3-layer centered 8-slice Spring Festival Fortune Wheel
    /// (spring-fortune-wheel-disc + spring-fortune-wheel-frame + spring-fortune-wheel-button,
    /// all 1024x1024 centered at 512,512, stationary pointer at 0 deg top, 8x45 deg sectors).
    /// </summary>
    public sealed class BuyuSpringFortuneWheelOverlay : MonoBehaviour
    {
        private RectTransform _discRt;
        private Text _buttonLabel;
        private Text _resultLabel;
        private float _elapsed;
        private float _targetZ;
        private bool _revealed;
        private string _resultText;
        private Action _onReveal;
        private const float SpinDuration = 3.2f;
        private const float HoldDuration = 2.4f;

        // Exact sector coordinates from assets/ui/multiplayer-v3/manifest.json (on 1024x1024 top-left px)
        private static readonly Vector2[] SectorLabelPx =
        {
            new(512.00f, 270.00f), new(683.12f, 340.88f), new(754.00f, 512.00f), new(683.12f, 683.12f),
            new(512.00f, 754.00f), new(340.88f, 683.12f), new(270.00f, 512.00f), new(340.88f, 340.88f),
        };
        private static readonly Vector2[] SectorIconPx =
        {
            new(512.00f, 350.00f), new(626.55f, 397.45f), new(674.00f, 512.00f), new(626.55f, 626.55f),
            new(512.00f, 674.00f), new(397.45f, 626.55f), new(350.00f, 512.00f), new(397.45f, 397.45f),
        };

        public static void Show(
            Transform parent,
            BuyuArtCatalog catalog,
            string winnerName,
            uint winSliceIndex,
            string prizeLabel,
            long rewardCoins,
            uint rewardShards,
            Action onReveal = null)
        {
            var go = new GameObject("SpringFortuneWheelOverlay", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var dimmer = go.GetComponent<Image>();
            dimmer.color = new Color(0.02f, 0.05f, 0.08f, 0.56f);
            BuyuUiToolkit.StretchFull(dimmer.rectTransform);

            const float wheelSize = 540f;
            const float pxScale = wheelSize / 1024f;

            var wheelRoot = new GameObject("WheelAssembly", typeof(RectTransform));
            wheelRoot.transform.SetParent(go.transform, false);
            var wRt = wheelRoot.GetComponent<RectTransform>();
            wRt.anchorMin = wRt.anchorMax = new Vector2(0.5f, 0.52f);
            wRt.sizeDelta = new Vector2(wheelSize, wheelSize);

            var header = BuyuUiToolkit.CreateText(go.transform, "WheelHeader", catalog.PrimaryFont,
                $"新春仙缘大转盘 · {winnerName} 鸿运开启！", 30, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter);
            header.rectTransform.anchorMin = header.rectTransform.anchorMax = new Vector2(0.5f, 0.87f);
            header.rectTransform.sizeDelta = new Vector2(780f, 46f);

            // Layer 0 (bottom, rotating): disc + 8 sector labels & icons rotating together
            var discImg = BuyuUiToolkit.CreateImage(wRt, "WheelDisc", catalog.LoadSprite(BuyuArtCatalog.WheelDisc));
            discImg.rectTransform.anchorMin = discImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            discImg.rectTransform.sizeDelta = new Vector2(wheelSize, wheelSize);

            for (int i = 0; i < 8; i++)
            {
                Vector2 lblPos = new Vector2((SectorLabelPx[i].x - 512f) * pxScale, (512f - SectorLabelPx[i].y) * pxScale);
                Vector2 icPos = new Vector2((SectorIconPx[i].x - 512f) * pxScale, (512f - SectorIconPx[i].y) * pxScale);
                Quaternion rot = Quaternion.Euler(0f, 0f, -i * 45f);

                var lbl = BuyuUiToolkit.CreateText(discImg.rectTransform, $"SliceLbl_{i}", catalog.PrimaryFont,
                    BuyuArtCatalog.SpringWheelSliceLabels[i], 15, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                lbl.rectTransform.anchoredPosition = lblPos;
                lbl.rectTransform.sizeDelta = new Vector2(128f * pxScale * 1.45f, 44f * pxScale * 1.3f);
                lbl.rectTransform.localRotation = rot;

                var ic = BuyuUiToolkit.CreateImage(discImg.rectTransform, $"SliceIcon_{i}", catalog.LoadSprite(BuyuArtCatalog.SpringWheelSliceIcons[i]));
                ic.preserveAspect = true;
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                ic.rectTransform.anchoredPosition = icPos;
                ic.rectTransform.sizeDelta = new Vector2(68f * pxScale, 68f * pxScale);
                ic.rectTransform.localRotation = rot;
            }

            // Layer 1 (middle, fixed): outer frame + top stationary pointer at 0 deg
            var frameImg = BuyuUiToolkit.CreateImage(wRt, "WheelFrame", catalog.LoadSprite(BuyuArtCatalog.WheelFrame));
            frameImg.rectTransform.anchorMin = frameImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            frameImg.rectTransform.sizeDelta = new Vector2(wheelSize, wheelSize);

            // Layer 2 (top, fixed): center button with exact contentRect [448, 475, 576, 549] on 1024x1024
            var btnGo = new GameObject("WheelButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(wRt, false);
            var btnImg = btnGo.GetComponent<Image>();
            btnImg.sprite = catalog.LoadSprite(BuyuArtCatalog.WheelButton);
            btnImg.rectTransform.anchorMin = btnImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            btnImg.rectTransform.sizeDelta = new Vector2(wheelSize, wheelSize);

            var btnLbl = BuyuUiToolkit.CreateText(btnImg.rectTransform, "ButtonText", catalog.PrimaryFont, "开转", 20, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
            btnLbl.rectTransform.anchorMin = new Vector2(448f / 1024f, 1f - 549f / 1024f);
            btnLbl.rectTransform.anchorMax = new Vector2(576f / 1024f, 1f - 475f / 1024f);
            btnLbl.rectTransform.offsetMin = btnLbl.rectTransform.offsetMax = Vector2.zero;

            var resLbl = BuyuUiToolkit.CreateText(go.transform, "WheelResult", catalog.PrimaryFont,
                "全桌围观福运降临中...", 24, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
            resLbl.rectTransform.anchorMin = resLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.14f);
            resLbl.rectTransform.sizeDelta = new Vector2(860f, 44f);

            var comp = go.AddComponent<BuyuSpringFortuneWheelOverlay>();
            comp._discRt = discImg.rectTransform;
            comp._buttonLabel = btnLbl;
            comp._resultLabel = resLbl;
            comp._targetZ = -360f * 5f + (winSliceIndex % 8u) * 45f;
            string extraShard = rewardShards > 0 ? $" +{rewardShards} 灵玉碎片" : "";
            comp._resultText = $"恭喜 {winnerName} 抽中【{prizeLabel}】！+{rewardCoins:N0} 灵币{extraShard}";
            comp._onReveal = onReveal;

            btnGo.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (comp._revealed) Destroy(go);
            });
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed < SpinDuration)
            {
                float t = Mathf.Clamp01(_elapsed / SpinDuration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                _discRt.localRotation = Quaternion.Euler(0f, 0f, _targetZ * ease);
                return;
            }
            if (!_revealed)
            {
                _revealed = true;
                _discRt.localRotation = Quaternion.Euler(0f, 0f, _targetZ);
                if (_buttonLabel != null) _buttonLabel.text = "收下";
                if (_resultLabel != null)
                {
                    _resultLabel.text = _resultText;
                    _resultLabel.color = BuyuUiToolkit.WarmGold;
                }
                _onReveal?.Invoke();
            }
            if (_elapsed >= SpinDuration + HoldDuration)
                Destroy(gameObject);
        }
    }

    /// <summary>
    /// Multiplayer-v3 Item 3b: Clickable floating table red packet (table-red-packet, 512x512)
    /// spawned on the sea surface for teammates to share the winner's fortune!
    /// </summary>
    public sealed class BuyuTableRedPacketPopup : MonoBehaviour
    {
        private RectTransform _rt;
        private Text _subLabel;
        private Vector2 _basePos;
        private float _remaining;
        private bool _claimed;

        public static void Show(
            Transform parent,
            BuyuArtCatalog catalog,
            ulong redPacketId,
            string senderName,
            long coins,
            float ttlSec,
            Action<ulong> onClaimClick)
        {
            var go = new GameObject($"TableRedPacket_{redPacketId}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = catalog.LoadSprite(BuyuArtCatalog.IconTableRedPacket);
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            Vector2 pos = new Vector2(UnityEngine.Random.Range(-280f, 280f), UnityEngine.Random.Range(-40f, 130f));
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(92f, 92f);

            var lbl = BuyuUiToolkit.CreateText(rt, "PacketLabel", catalog.PrimaryFont,
                $"{senderName}发红包 +{coins:N0}\n点击沾喜气", 16, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter);
            lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            lbl.rectTransform.anchoredPosition = new Vector2(0f, -26f);
            lbl.rectTransform.sizeDelta = new Vector2(240f, 44f);

            var comp = go.AddComponent<BuyuTableRedPacketPopup>();
            comp._rt = rt;
            comp._subLabel = lbl;
            comp._basePos = pos;
            comp._remaining = Mathf.Clamp(ttlSec, 4f, 25f);

            go.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (comp._claimed) return;
                comp._claimed = true;
                onClaimClick?.Invoke(redPacketId);
                Destroy(go);
            });
        }

        private void Update()
        {
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f) { Destroy(gameObject); return; }
            float bob = Mathf.Sin(Time.unscaledTime * 4.2f) * 9f;
            float scale = 0.96f + 0.06f * Mathf.Sin(Time.unscaledTime * 6.4f);
            if (_rt != null)
            {
                _rt.anchoredPosition = _basePos + new Vector2(0f, bob);
                _rt.localScale = Vector3.one * scale;
            }
        }
    }

    /// <summary>
    /// Multiplayer-v3 Item 4: Top center 60s Fishing King Race mini scorebar
    /// (fishing-race-scorebar, 1536x192, displaySize [640, 80], exact 4 scoreRects + countdownRect).
    /// </summary>
    public sealed class BuyuFishingRaceBar : MonoBehaviour
    {
        private readonly Text[] _seatScoreLabels = new Text[4];
        private Text _countdownLabel;
        private ulong _endsAtMs;
        private bool _active;

        private static readonly Rect[] ScoreRectsPx =
        {
            Rect.MinMaxRect(171f, 76f, 391f, 119f),
            Rect.MinMaxRect(435f, 76f, 653f, 119f),
            Rect.MinMaxRect(884f, 76f, 1104f, 119f),
            Rect.MinMaxRect(1149f, 76f, 1370f, 119f),
        };
        private static readonly Rect CountdownRectPx = Rect.MinMaxRect(717f, 76f, 822f, 119f);

        public static BuyuFishingRaceBar Create(Transform parent, BuyuArtCatalog catalog)
        {
            var asset = catalog.GetAsset(BuyuArtCatalog.RaceScorebar);
            var go = new GameObject("FishingRaceScorebar", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.sprite = BuyuArtLoader.LoadSprite(asset);
            bg.raycastTarget = false;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            // Dock cleanly below the 1:1 Top Header Bar + hanging Room Subtitle Plaque (178px)
            rt.anchoredPosition = new Vector2(0f, -180f);
            rt.sizeDelta = new Vector2(640f, 80f);

            var comp = go.AddComponent<BuyuFishingRaceBar>();
            for (int i = 0; i < 4; i++)
            {
                var r = ScoreRectsPx[i];
                // 4 side score boxes are LIGHT parchment cream -> DarkInk / InkAmber matching ui-review.jpg!
                var txt = BuyuUiToolkit.CreateText(rt, $"SeatScore_{i}", catalog.DisplayFont, $"座{i + 1}: 0", 18, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 12);
                txt.rectTransform.anchorMin = new Vector2(r.xMin / 1536f, 1f - r.yMax / 192f);
                txt.rectTransform.anchorMax = new Vector2(r.xMax / 1536f, 1f - r.yMin / 192f);
                txt.rectTransform.offsetMin = txt.rectTransform.offsetMax = Vector2.zero;
                comp._seatScoreLabels[i] = txt;
            }

            // Center countdown slot is DARK jade green -> luminous WarmGold + dark shadow
            var cd = BuyuUiToolkit.CreateText(rt, "RaceCountdown", catalog.DisplayFont, "0:60", 19, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 13);
            BuyuUiToolkit.AddTextShadow(cd, 0.85f);
            cd.rectTransform.anchorMin = new Vector2(CountdownRectPx.xMin / 1536f, 1f - CountdownRectPx.yMax / 192f);
            cd.rectTransform.anchorMax = new Vector2(CountdownRectPx.xMax / 1536f, 1f - CountdownRectPx.yMin / 192f);
            cd.rectTransform.offsetMin = cd.rectTransform.offsetMax = Vector2.zero;
            comp._countdownLabel = cd;

            go.SetActive(false);
            return comp;
        }

        public void ApplyRaceState(BuyuClient.Proto.Fishing.FishingRaceState race, ulong serverNowMs)
        {
            if (race == null || !race.Active)
            {
                _active = false;
                gameObject.SetActive(false);
                return;
            }
            _active = true;
            _endsAtMs = race.EndsAtMs;
            gameObject.SetActive(true);
            for (int i = 0; i < 4; i++)
            {
                uint score = i < race.Scores.Count ? race.Scores[i] : 0u;
                bool isLeader = race.LeaderSeatIndex == i && score > 0;
                _seatScoreLabels[i].text = isLeader ? $"★{score}" : $"座{i + 1} {score}";
                _seatScoreLabels[i].color = isLeader ? BuyuUiToolkit.InkAmber : BuyuUiToolkit.DarkInk;
            }
            TickCountdown(serverNowMs);
        }

        public void TickCountdown(ulong serverNowMs)
        {
            if (!_active || _countdownLabel == null) return;
            ulong remMs = _endsAtMs > serverNowMs ? (_endsAtMs - serverNowMs) : 0UL;
            int sec = Mathf.CeilToInt(remMs / 1000f);
            int min = sec / 60;
            int remSec = sec % 60;
            _countdownLabel.text = $"{min}:{remSec:00}";
            _countdownLabel.color = sec <= 10 ? new Color(1f, 0.55f, 0.35f) : BuyuUiToolkit.WarmGold;
        }
    }

    /// <summary>
    /// Tournament-v1: Top-center live Fair Multi-Round Elimination Bracket HUD showing
    /// current round (海选 / 半决赛 / 巅峰决赛), countdown timer, 4 live standings,
    /// and a clear qualification cutoff line (前 2 名晋级 vs 淘汰危险区).
    /// </summary>
    public sealed class BuyuTournamentHudBar : MonoBehaviour
    {
        private Text _roundTitleLabel;
        private Text _countdownLabel;
        private Text _statusBadgeLabel;
        private readonly Text[] _standingLabels = new Text[4];
        private ulong _roundEndsMs;
        private bool _active;

        public static BuyuTournamentHudBar Create(Transform parent, BuyuArtCatalog catalog)
        {
            var go = new GameObject("TournamentBracketHud", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.sprite = catalog.LoadSprite("ui/hud/resource-capsule");
            BuyuUiToolkit.ApplySlicedHeightScale(bg, 86f);
            bg.raycastTarget = false;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -180f);
            rt.sizeDelta = new Vector2(820f, 82f);

            var cupIcon = BuyuUiToolkit.CreateImage(rt, "CupEmblem", catalog.LoadSprite(BuyuArtCatalog.IconTournamentCup));
            cupIcon.preserveAspect = true;
            cupIcon.rectTransform.anchorMin = cupIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            cupIcon.rectTransform.anchoredPosition = new Vector2(64f, 0f);
            cupIcon.rectTransform.sizeDelta = new Vector2(56f, 56f);

            // Light cream capsule -> DarkInk / InkAmber / JadeHighlight / CrimsonInk
            var roundLbl = BuyuUiToolkit.CreateText(rt, "RoundTitle", catalog.DisplayFont, "公平晋级赛", 17, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            roundLbl.rectTransform.anchorMin = new Vector2(0f, 0.54f);
            roundLbl.rectTransform.anchorMax = new Vector2(0.56f, 0.92f);
            roundLbl.rectTransform.offsetMin = new Vector2(102f, 0f);
            roundLbl.rectTransform.offsetMax = Vector2.zero;

            var statusLbl = BuyuUiToolkit.CreateText(rt, "QualStatus", catalog.PrimaryFont, "前 2 名晋级", 16, BuyuUiToolkit.JadeHighlight, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
            statusLbl.rectTransform.anchorMin = new Vector2(0.56f, 0.54f);
            statusLbl.rectTransform.anchorMax = new Vector2(0.83f, 0.92f);
            statusLbl.rectTransform.offsetMin = statusLbl.rectTransform.offsetMax = Vector2.zero;

            var cdLbl = BuyuUiToolkit.CreateText(rt, "Countdown", catalog.DisplayFont, "45s", 22, BuyuUiToolkit.InkAmber, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 14);
            cdLbl.rectTransform.anchorMin = new Vector2(0.83f, 0.16f);
            cdLbl.rectTransform.anchorMax = new Vector2(0.95f, 0.86f);
            cdLbl.rectTransform.offsetMin = cdLbl.rectTransform.offsetMax = Vector2.zero;

            var comp = go.AddComponent<BuyuTournamentHudBar>();
            comp._roundTitleLabel = roundLbl;
            comp._statusBadgeLabel = statusLbl;
            comp._countdownLabel = cdLbl;

            for (int i = 0; i < 4; i++)
            {
                var sLbl = BuyuUiToolkit.CreateText(rt, $"Rank_{i + 1}", catalog.PrimaryFont, $"#{i + 1} --", 15, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
                sLbl.rectTransform.anchorMin = new Vector2(0.115f + i * 0.175f, 0.10f);
                sLbl.rectTransform.anchorMax = new Vector2(0.285f + i * 0.175f, 0.50f);
                sLbl.rectTransform.offsetMin = sLbl.rectTransform.offsetMax = Vector2.zero;
                comp._standingLabels[i] = sLbl;
            }

            go.SetActive(false);
            return comp;
        }

        public void ApplyState(BuyuClient.Proto.Fishing.FishingTournamentState st, ulong localPlayerId, ulong serverNowMs)
        {
            if (st == null || st.TournamentId == 0)
            {
                _active = false;
                gameObject.SetActive(false);
                return;
            }
            _active = st.Phase == BuyuClient.Proto.Fishing.TournamentPhase.InRound ||
                      st.Phase == BuyuClient.Proto.Fishing.TournamentPhase.RoundAdvance;
            _roundEndsMs = st.RoundEndsMs;
            gameObject.SetActive(true);

            _roundTitleLabel.text = $"{st.CupTitle} · {st.RoundTitle}";

            uint localRank = 0;
            bool localQual = false;
            for (int i = 0; i < 4; i++)
            {
                if (i < st.Standings.Count)
                {
                    var e = st.Standings[i];
                    bool isMe = e.PlayerId == localPlayerId;
                    if (isMe)
                    {
                        localRank = e.Rank;
                        localQual = e.Qualified;
                    }
                    string shortName = e.DisplayName.Length > 4 ? e.DisplayName.Substring(0, 4) : e.DisplayName;
                    string tag = e.Rank <= st.AdvanceCutoff ? "▲" : "▽";
                    _standingLabels[i].text = $"{tag}{e.Rank}.{(isMe ? "我" : shortName)}:{e.Score}";
                    _standingLabels[i].color = isMe
                        ? BuyuUiToolkit.InkAmber
                        : (e.Rank <= st.AdvanceCutoff ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.CrimsonInk);
                }
                else
                {
                    _standingLabels[i].text = "";
                }
            }

            if (st.RoundIndex >= st.TotalRounds)
            {
                _statusBadgeLabel.text = localRank == 1 ? "★ 决赛领跑夺冠中！" : $"决赛第 {localRank} 名 · 冲刺冠军！";
                _statusBadgeLabel.color = localRank == 1 ? BuyuUiToolkit.InkAmber : BuyuUiToolkit.CrimsonInk;
            }
            else if (localQual)
            {
                _statusBadgeLabel.text = $"第 {localRank} 名 · 安全晋级区 (前{st.AdvanceCutoff})";
                _statusBadgeLabel.color = BuyuUiToolkit.JadeHighlight;
            }
            else
            {
                _statusBadgeLabel.text = $"第 {localRank} 名 · 淘汰危险区！快冲分";
                _statusBadgeLabel.color = BuyuUiToolkit.CrimsonInk;
            }

            TickCountdown(serverNowMs);
        }

        public void TickCountdown(ulong serverNowMs)
        {
            if (!_active || _countdownLabel == null) return;
            ulong remMs = _roundEndsMs > serverNowMs ? (_roundEndsMs - serverNowMs) : 0UL;
            int sec = Mathf.CeilToInt(remMs / 1000f);
            _countdownLabel.text = $"{sec}s";
            _countdownLabel.color = sec <= 10 ? BuyuUiToolkit.CrimsonInk : BuyuUiToolkit.InkAmber;
        }

        public void Hide()
        {
            _active = false;
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Tournament-v1: Podium & Elimination Settlement modal using champion-podium-crest.png
    /// and advance-seal-badge.png.
    /// </summary>
    public static class BuyuTournamentResultOverlay
    {
        public static void ShowRoundAdvance(Transform parent, BuyuArtCatalog catalog, BuyuClient.Proto.Fishing.FishingTournamentState st)
        {
            BuyuCelebrationBanner.Show(
                parent, catalog, BuyuArtCatalog.BadgeTournamentAdvance,
                $"恭喜晋级 {st.RoundTitle}！",
                st.Headline, 3.2f);
        }

        public static void ShowSettlementModal(
            Transform overlayRoot,
            BuyuArtCatalog catalog,
            BuyuClient.Proto.Fishing.FishingTournamentState st,
            ulong localPlayerId,
            Action onPlayAgain,
            Action onBackLobby)
        {
            bool isElim = st.Phase == BuyuClient.Proto.Fishing.TournamentPhase.Eliminated;
            string title = isElim ? $"{st.CupTitle} · 止步第 {st.RoundIndex} 轮" : $"{st.CupTitle} · 巅峰决赛榜单";
            RectTransform modal = null;
            modal = BuyuUiToolkit.CreateModalWindow(overlayRoot, catalog, title, true, () =>
            {
                if (modal != null) UnityEngine.Object.Destroy(modal.gameObject);
                onBackLobby?.Invoke();
            }, out var body);

            // Top crest ornament (champion-podium-crest for final, advance-seal-badge for round stop)
            var crest = BuyuUiToolkit.CreateImage(body, "TournamentCrest",
                catalog.LoadSprite(isElim ? BuyuArtCatalog.BadgeTournamentAdvance : BuyuArtCatalog.CrestChampionPodium));
            crest.preserveAspect = true;
            crest.rectTransform.anchorMin = crest.rectTransform.anchorMax = new Vector2(0.5f, 0.87f);
            crest.rectTransform.sizeDelta = isElim ? new Vector2(118f, 118f) : new Vector2(360f, 130f);

            var headline = BuyuUiToolkit.CreateText(body, "Headline", catalog.PrimaryFont,
                st.Headline, 21, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            headline.rectTransform.anchorMin = new Vector2(0.04f, 0.67f);
            headline.rectTransform.anchorMax = new Vector2(0.96f, 0.76f);
            headline.rectTransform.offsetMin = headline.rectTransform.offsetMax = Vector2.zero;

            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.16f), new Vector2(1f, 0.66f), Vector2.zero, Vector2.zero);
            foreach (var e in st.Standings)
            {
                var row = BuyuUiToolkit.CreateListRow(list, catalog, 86f);
                string medalId = e.Rank == 1 ? "ornaments/medal-gold" : e.Rank == 2 ? "ornaments/medal-silver" : "ornaments/medal-bronze";
                var medal = BuyuUiToolkit.CreateImage(row, "Medal", catalog.LoadSprite(medalId));
                medal.rectTransform.anchorMin = medal.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                medal.rectTransform.anchoredPosition = new Vector2(54f, 0f);
                medal.rectTransform.sizeDelta = new Vector2(54f, 54f);

                bool isMe = e.PlayerId == localPlayerId;
                string rankLabel = e.Rank == 1 ? "冠军" : e.Rank == 2 ? "亚军" : e.Rank == 3 ? "季军" : "第4名";
                string rewardPart = e.RewardCoins > 0
                    ? $"奖励：+{e.RewardCoins:N0}灵币 +{e.RewardShards}碎片 +{e.RewardShells}灵贝 +{e.RewardTierPts}段位分"
                    : (e.Qualified ? "已晋级下一轮" : "");
                var info = BuyuUiToolkit.CreateText(row, "Info", catalog.PrimaryFont,
                    $"【{rankLabel}】{e.DisplayName}{(isMe ? " (我)" : "")}   ·   本轮积分：{e.Score}\n{rewardPart}",
                    19, BuyuUiToolkit.DarkInk);
                info.rectTransform.anchorMin = Vector2.zero;
                info.rectTransform.anchorMax = Vector2.one;
                info.rectTransform.offsetMin = new Vector2(104f, 6f);
                info.rectTransform.offsetMax = new Vector2(-18f, -6f);
            }

            BuyuUiToolkit.CreateRegisteredButton(body, catalog, "primary", "再战一届晋级赛",
                new Vector2(0.35f, 0.07f), Vector2.zero, () =>
                {
                    if (modal != null) UnityEngine.Object.Destroy(modal.gameObject);
                    onPlayAgain?.Invoke();
                }, 0.78f);

            BuyuUiToolkit.CreateRegisteredButton(body, catalog, "secondary", "返回仙港大厅",
                new Vector2(0.65f, 0.07f), Vector2.zero, () =>
                {
                    if (modal != null) UnityEngine.Object.Destroy(modal.gameObject);
                    onBackLobby?.Invoke();
                }, 0.78f);
        }
    }
}
