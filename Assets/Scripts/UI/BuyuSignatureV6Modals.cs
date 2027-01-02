using System;
using System.Collections.Generic;
using BuyuClient.Art;
using BuyuClient.Net;
using BuyuClient.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.UI
{
    /// <summary>
    /// Live HUD widget for Signature Feature #1: "四海龙魂合击阵" (Four-Seas Dragon Soul Co-op Resonance).
    /// Mounted via explicit Per-UI MiddleRight anchor; in solo play highlights parity synergy with the player's free Companion Pet.
    /// </summary>
    public sealed class BuyuCoopResonanceHudWidget : MonoBehaviour
    {
        private Image _bgImg;
        private Image _fillBar;
        private Text _pctLabel;
        private Text _subLabel;
        private Button _triggerBtn;
        private uint _pct;
        private bool _ready;
        private Action _onTrigger;

        public static BuyuCoopResonanceHudWidget Create(
            Transform safeHudParent,
            BuyuArtCatalog catalog,
            Action onTriggerClicked)
        {
            var go = new GameObject("CoopDragonSoulResonanceHud", typeof(RectTransform), typeof(Image), typeof(Button), typeof(BuyuCoopResonanceHudWidget));
            go.transform.SetParent(safeHudParent, false);
            var w = go.GetComponent<BuyuCoopResonanceHudWidget>();
            w.Build(catalog, onTriggerClicked);
            return w;
        }

        private void Build(BuyuArtCatalog catalog, Action onTriggerClicked)
        {
            _onTrigger = onTriggerClicked;
            _bgImg = GetComponent<Image>();
            _bgImg.sprite = BuyuThemeManager.Instance.ResolveSprite(catalog, BuyuArtCatalog.V3CardIvorySelected)
                            ?? catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade);
            var rt = _bgImg.rectTransform;
            ApplyOrientationAnchor(rt, BuyuThemeManager.Instance.ActiveOrientation);

            _triggerBtn = GetComponent<Button>();
            _triggerBtn.onClick.AddListener(() => _onTrigger?.Invoke());

            var icon = BuyuUiToolkit.CreateImage(rt, "DragonIcon", catalog.LoadSprite(BuyuArtCatalog.AbilityQingLongZhanWang));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(30f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(42f, 42f);

            _pctLabel = BuyuUiToolkit.CreateText(rt, "TitlePct", catalog.DisplayFont,
                "龙魂合击 0%", 16, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            _pctLabel.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            _pctLabel.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            _pctLabel.rectTransform.offsetMin = new Vector2(56f, 0f);
            _pctLabel.rectTransform.offsetMax = new Vector2(-12f, 0f);

            var track = BuyuUiToolkit.CreateImage(rt, "Track", catalog.LoadSprite("ui/hud/progress-track"));
            track.raycastTarget = false;
            track.rectTransform.anchorMin = new Vector2(0f, 0.28f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.44f);
            track.rectTransform.offsetMin = new Vector2(56f, 0f);
            track.rectTransform.offsetMax = new Vector2(-14f, 0f);

            _fillBar = BuyuUiToolkit.CreateImage(track.rectTransform, "Fill", catalog.LoadSprite("ui/hud/progress-fill"));
            _fillBar.raycastTarget = false;
            _fillBar.type = Image.Type.Filled;
            _fillBar.fillMethod = Image.FillMethod.Horizontal;
            _fillBar.fillAmount = 0f;
            _fillBar.rectTransform.anchorMin = Vector2.zero;
            _fillBar.rectTransform.anchorMax = Vector2.one;
            _fillBar.rectTransform.offsetMin = _fillBar.rectTransform.offsetMax = Vector2.zero;

            _subLabel = BuyuUiToolkit.CreateText(rt, "PartnerNote", catalog.PrimaryFont,
                "队友/伴宠连携充能", 12, BuyuUiToolkit.MutedInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 10);
            _subLabel.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            _subLabel.rectTransform.anchorMax = new Vector2(1f, 0.28f);
            _subLabel.rectTransform.offsetMin = new Vector2(56f, 0f);
            _subLabel.rectTransform.offsetMax = new Vector2(-10f, 0f);
        }

        public void ApplyOrientationAnchor(RectTransform rt, UiOrientation orientation)
        {
            if (rt == null) rt = GetComponent<RectTransform>();
            // Explicit Per-UI MiddleRight anchor contract so it never collides with top capsule or bottom cannon dock
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = orientation == UiOrientation.Portrait
                ? new Vector2(-16f, -110f)
                : new Vector2(-18f, -135f);
            rt.sizeDelta = new Vector2(224f, 76f);
        }

        public void SetProgress(uint pct, bool blitzMode)
        {
            _pct = (uint)Mathf.Clamp((int)pct, 0, 100);
            _ready = _pct >= 100;
            if (_fillBar != null)
                _fillBar.fillAmount = _pct / 100f;
            if (_pctLabel != null)
            {
                _pctLabel.text = _ready ? "★ 点击释放龙魂合击！" : $"龙魂共鸣 {_pct}%";
                _pctLabel.color = _ready ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.DarkInk;
            }
            if (_subLabel != null)
                _subLabel.text = _ready ? "1+1>3 满屏清场就绪" : (blitzMode ? "90秒极速高潮蓄势中" : "队友/灵汐伴宠协同");
        }

        private void Update()
        {
            if (_ready && _bgImg != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 7.2f) * 0.055f;
                _bgImg.rectTransform.localScale = Vector3.one * s;
            }
            else if (_bgImg != null && _bgImg.rectTransform.localScale != Vector3.one)
            {
                _bgImg.rectTransform.localScale = Vector3.one;
            }
        }
    }

    /// <summary>
    /// Full-screen 1+1>3 "四海龙魂合击阵" spectacle suitable for 15-second short-video highlights.
    /// </summary>
    public sealed class BuyuDragonSoulUltimateFx : MonoBehaviour
    {
        private float _elapsed;
        private const float Duration = 2.4f;
        private RectTransform _ringRt;
        private readonly RectTransform[] _beams = new RectTransform[4];
        private CanvasGroup _cg;

        public static void Play(Transform fxParent, BuyuArtCatalog catalog, string partnerSummary, long bonusCoins)
        {
            var go = new GameObject("DragonSoulCoopUltimateFx", typeof(RectTransform), typeof(CanvasGroup), typeof(BuyuDragonSoulUltimateFx));
            go.transform.SetParent(fxParent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var fx = go.GetComponent<BuyuDragonSoulUltimateFx>();
            fx._cg = go.GetComponent<CanvasGroup>();
            fx._cg.blocksRaycasts = false;

            var ringImg = BuyuUiToolkit.CreateImage(rt, "ResonanceDial", catalog.LoadSprite(BuyuArtCatalog.JackpotDialRing));
            ringImg.raycastTarget = false;
            fx._ringRt = ringImg.rectTransform;
            fx._ringRt.anchorMin = fx._ringRt.anchorMax = new Vector2(0.5f, 0.52f);
            fx._ringRt.sizeDelta = new Vector2(460f, 460f);

            var beamSpr = catalog.LoadSprite(catalog.HasAsset(BuyuArtCatalog.V5VfxDragonLaserBeam)
                ? BuyuArtCatalog.V5VfxDragonLaserBeam
                : BuyuArtCatalog.ChainLightningBeam);
            float[] angles = { 28f, 152f, -28f, -152f };
            for (int i = 0; i < 4; i++)
            {
                var bImg = BuyuUiToolkit.CreateImage(rt, $"DragonWave_{i}", beamSpr);
                bImg.raycastTarget = false;
                var bRt = bImg.rectTransform;
                bRt.anchorMin = bRt.anchorMax = new Vector2(0.5f, 0.52f);
                bRt.sizeDelta = new Vector2(1180f, 128f);
                bRt.localRotation = Quaternion.Euler(0f, 0f, angles[i]);
                fx._beams[i] = bRt;
            }

            var banner = BuyuUiToolkit.CreateImage(rt, "CoopBanner", catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade));
            BuyuUiToolkit.ApplySlicedHeightScale(banner, 108f);
            banner.raycastTarget = false;
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 0.56f);
            banner.rectTransform.sizeDelta = new Vector2(760f, 108f);
            banner.transform.SetAsLastSibling();

            var title = BuyuUiToolkit.CreateText(banner.rectTransform, "Headline", catalog.DisplayFont,
                $"【四海龙魂合击阵】 +{bonusCoins:N0} 灵币", 32, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextOutline(title, 0.9f);
            title.rectTransform.anchorMin = new Vector2(0.06f, 0.36f);
            title.rectTransform.anchorMax = new Vector2(0.94f, 0.94f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

            var sub = BuyuUiToolkit.CreateText(banner.rectTransform, "Sub", catalog.PrimaryFont,
                partnerSummary, 18, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextShadow(sub, 0.85f);
            sub.rectTransform.anchorMin = new Vector2(0.06f, 0.04f);
            sub.rectTransform.anchorMax = new Vector2(0.94f, 0.40f);
            sub.rectTransform.offsetMin = sub.rectTransform.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / Duration);
            if (_ringRt != null)
            {
                _ringRt.localRotation = Quaternion.Euler(0f, 0f, _elapsed * 140f);
                _ringRt.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.32f, Mathf.Sin(t * Mathf.PI * 0.5f));
            }
            for (int i = 0; i < _beams.Length; i++)
            {
                if (_beams[i] != null)
                    _beams[i].localScale = new Vector3(1f, Mathf.Lerp(1.25f, 0.35f, t), 1f);
            }
            if (_cg != null && t > 0.72f)
                _cg.alpha = Mathf.InverseLerp(1f, 0.72f, t);
            if (_elapsed >= Duration)
                Destroy(gameObject);
        }
    }

    /// <summary>
    /// Unified modal for Signature Features #2 & #3:
    ///   - Universal 6-Char Code Quick-Join (RMxxxx friend rooms / WKxxxx PVE Workshop / PKxxxx Seed Duel)
    ///   - Custom PVE Tactical Templates Workshop (AI personality, tide/Boss/super-weapon sliders, Free-LLM advisor toggle -> 6-char WKxxxx code)
    ///   - 90-Second Blitz Climax instant launch & live Free-LLM Slow-Brain status bar.
    /// </summary>
    public static class BuyuSignatureV6Modals
    {
        public static RectTransform OpenWorkshopAndBlitzHub(
            Transform overlayRoot,
            BuyuArtCatalog catalog,
            List<PveWorkshopTemplateDto> templates,
            List<FreeLlmProviderStatusDto> llmProviders,
            Action<string> onJoinSixCharCode,
            Action<uint, string> onStartBlitz90s,
            Action<PveWorkshopTemplateDto> onSaveAndLaunchTemplate,
            Action onClose)
        {
            var modal = BuyuUiToolkit.CreateModalWindow(overlayRoot, catalog, "仙海创意工坊 · 6位码秒开黑 & 90秒爽局", true, onClose, out var body);

            // Top Universal 6-Char Code Bar + 90s Blitz Climax Hero Launch CTA
            var topCard = BuyuUiToolkit.CreateDetailPanel(body, catalog, new Vector2(0f, 0.80f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero);
            var codeInput = BuyuUiToolkit.CreateInputField(topCard, catalog, "输入 6 位码（RM开黑房 / WK工坊码 / PK同图挑衅码）", "",
                new Vector2(0.24f, 0.50f), Vector2.zero, new Vector2(560f, 54f));

            BuyuUiToolkit.CreateRegisteredButton(topCard, catalog, "primary", "6位码直达 >",
                new Vector2(0.56f, 0.50f), Vector2.zero, () =>
                {
                    string code = codeInput != null ? codeInput.text?.Trim().ToUpperInvariant() : "";
                    onJoinSixCharCode?.Invoke(code);
                }, 0.64f);

            BuyuUiToolkit.CreateRegisteredButton(topCard, catalog, "secondary", "⚡ 90秒极速爆金高潮局",
                new Vector2(0.82f, 0.50f), Vector2.zero, () => onStartBlitz90s?.Invoke(2, ""), 0.72f);

            // Left Column (0..0.52): Curated & Player-Shared 6-Char PVE Workshop Templates
            var list = BuyuUiToolkit.CreateScrollContainer(body, new Vector2(0f, 0.04f), new Vector2(0.52f, 0.77f), Vector2.zero, Vector2.zero, 10f);
            if (templates == null || templates.Count == 0)
                templates = PveWorkshopTemplateDto.CreateBuiltInDefaults();

            for (int i = 0; i < templates.Count; i++)
            {
                var tpl = templates[i];
                var row = BuyuUiToolkit.CreateListRow(list, catalog, 102f, selected: i == 0);
                var info = BuyuUiToolkit.CreateText(row, "TplInfo", catalog.PrimaryFont,
                    $"【{tpl.code}】{tpl.title}  （作者：{tpl.creator_name}）\nAI性格：{FormatPersonality(tpl.bot_personality)} · 鱼潮 {tpl.tide_pace_mult:0.00}x · 超武 {tpl.super_weapon_mult:0.00}x · 免费大模型军师：{(tpl.enable_free_llm_advisor ? "开启" : "本地")}",
                    16, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
                info.rectTransform.anchorMin = Vector2.zero;
                info.rectTransform.anchorMax = new Vector2(0.74f, 1f);
                info.rectTransform.offsetMin = new Vector2(20f, 8f);
                info.rectTransform.offsetMax = new Vector2(-6f, -8f);

                string codeCopy = tpl.code;
                BuyuUiToolkit.CreateRegisteredButton(row, catalog, "primary", "一键挑战",
                    new Vector2(0.87f, 0.50f), Vector2.zero, () => onJoinSixCharCode?.Invoke(codeCopy), 0.54f);
            }

            // Right Column (0.54..1.00): Create Custom PVE Tactical Template + Free LLM Slow-Brain Status
            var right = BuyuUiToolkit.CreateDetailPanel(body, catalog, new Vector2(0.54f, 0.04f), new Vector2(1f, 0.77f), Vector2.zero, Vector2.zero);

            var hdr = BuyuUiToolkit.CreateText(right, "CreateTitle", catalog.DisplayFont,
                "自创整活 PVE 规则模板（自动生成 6 位分享码）", 21, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 15);
            hdr.rectTransform.anchorMin = new Vector2(0.05f, 0.88f);
            hdr.rectTransform.anchorMax = new Vector2(0.95f, 0.97f);
            hdr.rectTransform.offsetMin = hdr.rectTransform.offsetMax = Vector2.zero;

            var titleIn = BuyuUiToolkit.CreateInputField(right, catalog, "输入自创工坊标题（如：大圣满屏激光爽局）", "卧龙双脑智斗挑战",
                new Vector2(0.50f, 0.80f), Vector2.zero, new Vector2(450f, 50f));

            string[] personalities = { "tactical_coop", "aggressive_boss", "trickster_feint", "balanced" };
            int pIdx = 0;
            float tideMult = 1.25f;
            float bossMult = 1.15f;
            float superMult = 1.40f;
            bool enableLlm = true;

            Text summaryLbl = BuyuUiToolkit.CreateText(right, "ParamSummary", catalog.PrimaryFont, "",
                16, BuyuUiToolkit.InkAmber, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 12);
            summaryLbl.rectTransform.anchorMin = new Vector2(0.05f, 0.58f);
            summaryLbl.rectTransform.anchorMax = new Vector2(0.95f, 0.73f);
            summaryLbl.rectTransform.offsetMin = summaryLbl.rectTransform.offsetMax = Vector2.zero;

            void RefreshSummary()
            {
                summaryLbl.text = $"当前配置：AI【{FormatPersonality(personalities[pIdx])}】 | 鱼潮节奏 {tideMult:0.00}x | Boss怒气 {bossMult:0.00}x | 超武倍率 {superMult:0.00}x | 慢脑军师 {(enableLlm ? "自动追踪最新免费大模型" : "0ms本地启发式")}";
            }
            RefreshSummary();

            BuyuUiToolkit.CreateRegisteredButton(right, catalog, "secondary", "切 AI 性格",
                new Vector2(0.20f, 0.48f), Vector2.zero, () => { pIdx = (pIdx + 1) % personalities.Length; RefreshSummary(); }, 0.54f);
            BuyuUiToolkit.CreateRegisteredButton(right, catalog, "secondary", "切鱼潮节奏",
                new Vector2(0.50f, 0.48f), Vector2.zero, () => { tideMult = tideMult >= 1.50f ? 0.90f : tideMult + 0.20f; RefreshSummary(); }, 0.54f);
            BuyuUiToolkit.CreateRegisteredButton(right, catalog, "secondary", "切超武倍率",
                new Vector2(0.80f, 0.48f), Vector2.zero, () => { superMult = superMult >= 1.70f ? 1.00f : superMult + 0.25f; RefreshSummary(); }, 0.54f);

            string llmSummary = "异步慢脑级联：Groq / Cerebras / Gemini Flash / OpenRouter(:free) / 硅基流动 / 智谱GLM-Flash / Ollama（含 mtime 免重启热换 & 实时快照防过时突变拦截器）";
            if (llmProviders != null && llmProviders.Count > 0)
                llmSummary = $"已就绪 {llmProviders.Count} 组免费大模型源（首选：{llmProviders[0].id} -> {llmProviders[0].resolved_model}，支持 mtime 热换 & 突变拦截）";

            var llmNote = BuyuUiToolkit.CreateText(right, "LlmNote", catalog.PrimaryFont, llmSummary,
                14, BuyuUiToolkit.MutedInk, TextAnchor.UpperLeft, bestFit: true, minBestFit: 11);
            llmNote.rectTransform.anchorMin = new Vector2(0.05f, 0.23f);
            llmNote.rectTransform.anchorMax = new Vector2(0.95f, 0.40f);
            llmNote.rectTransform.offsetMin = llmNote.rectTransform.offsetMax = Vector2.zero;

            BuyuUiToolkit.CreateRegisteredButton(right, catalog, "primary", "生成6位码开战 >",
                new Vector2(0.50f, 0.11f), Vector2.zero, () =>
                {
                    onSaveAndLaunchTemplate?.Invoke(new PveWorkshopTemplateDto
                    {
                        title = string.IsNullOrWhiteSpace(titleIn?.text) ? "仙海自创整活局" : titleIn.text.Trim(),
                        sea_zone = 2,
                        bot_personality = personalities[pIdx],
                        tide_pace_mult = tideMult,
                        boss_rage_mult = bossMult,
                        super_weapon_mult = superMult,
                        enable_free_llm_advisor = enableLlm,
                        fun_mutator = "giant_golden_koi",
                    });
                }, 0.72f);

            return modal;
        }

        private static string FormatPersonality(string key) => key switch
        {
            "aggressive_boss" => "莽夫斩王型",
            "tactical_coop"   => "卧龙合击型",
            "trickster_feint" => "诡道骗招型",
            _                 => "均衡名将型",
        };
    }
}
