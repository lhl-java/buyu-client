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
                bar._label = BuyuUiToolkit.CreateText(rootRt, "BarLabel", catalog.PrimaryFont, "", labelFontSize, Color.white, TextAnchor.MiddleCenter);
                var lblRt = bar._label.rectTransform;
                float topNorm = 1f - (fillRectSourcePx.yMin / sourceCanvasPx.y);
                float botNorm = 1f - (fillRectSourcePx.yMax / sourceCanvasPx.y);
                lblRt.anchorMin = new Vector2(bar._fillLeftNorm, Mathf.Clamp01(botNorm - 0.10f));
                lblRt.anchorMax = new Vector2(bar._fillLeftNorm + bar._fillSpanNorm, Mathf.Clamp01(topNorm + 0.10f));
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

            var txt = BuyuUiToolkit.CreateText(rt, "BannerTitle", catalog.PrimaryFont, title, 34, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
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

            var titleLbl = BuyuUiToolkit.CreateText(rootRt, "Headline", catalog.PrimaryFont, headline, 28, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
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
            var txt = BuyuUiToolkit.CreateText(rt, "ComboText", catalog.PrimaryFont,
                $"同桌 {focusCount} 人合击 ×{mult:0.00}", 24, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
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

            var txt = BuyuUiToolkit.CreateText(rt, "WarningText", catalog.PrimaryFont, prefix, 28, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter);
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
}
