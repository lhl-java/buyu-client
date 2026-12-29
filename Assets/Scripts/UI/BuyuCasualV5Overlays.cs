using System;
using System.Collections.Generic;
using BuyuClient.Art;
using BuyuClient.Net;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.UI
{
    /// <summary>
    /// 1:1 commercial overlays & spectacles for Gameplay V5 casual zero-grind mechanics:
    ///   1) BuyuRogueDraftModal  — Free 3-choose-1 in-table perk picker (cleared on leave)
    ///   2) BuyuBonusEggModal    — Free 3-stage Dragon Palace Golden Egg cash-out / double mini-game
    ///   3) BuyuDragonLaserBeamFx — Full-screen sweeping Azure Dragon laser beam
    ///   4) BuyuVortexWhirlpoolFx — Spinning Taiji oceanic vortex suction & burst
    /// </summary>
    public sealed class BuyuRogueDraftModal : MonoBehaviour
    {
        private Action<string> _onPick;
        private Text _countdownLabel;
        private float _remainingSec = 18f;
        private bool _picked;
        private string _firstOptionId;

        public static BuyuRogueDraftModal Show(
            Transform parent,
            BuyuArtCatalog catalog,
            List<RoguePerkDto> options,
            Action<string> onPick)
        {
            if (options == null || options.Count == 0) return null;

            var rootGo = new GameObject("RogueDraftModal", typeof(RectTransform), typeof(Image), typeof(BuyuRogueDraftModal));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;

            var dim = rootGo.GetComponent<Image>();
            dim.color = new Color(0.03f, 0.08f, 0.09f, 0.72f);

            var comp = rootGo.GetComponent<BuyuRogueDraftModal>();
            comp._onPick = onPick;
            comp._firstOptionId = options[0].id;

            // Top celebratory ribbon
            var ribbon = BuyuUiToolkit.CreateSectionRibbon(rootRt, catalog, "★ 仙海机缘 · 局内免费三选一 ★", 520f, 64f);
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 0.84f);
            ribbon.anchoredPosition = Vector2.zero;

            var subLbl = BuyuUiToolkit.CreateText(rootRt, "SubNote", catalog.PrimaryFont,
                "完全免费 · 仅本局生效 · 离桌自动清零（零氪零养成）", 20, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextShadow(subLbl, 0.85f);
            subLbl.rectTransform.anchorMin = subLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.775f);
            subLbl.rectTransform.sizeDelta = new Vector2(760f, 34f);

            // 3 hand-painted jade tablets (v5/card-rogue-jade-tablet)
            int count = Mathf.Min(3, options.Count);
            float cardW = 340f;
            float cardH = 440f;
            float gap = 46f;
            float startX = -((count - 1) * (cardW + gap)) * 0.5f;

            string[] perkIcons = { "icons/thunder", "icons/skill", "icons/pearl" };
            for (int i = 0; i < count; i++)
            {
                var opt = options[i];
                var cardGo = new GameObject($"RogueCard_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                cardGo.transform.SetParent(rootRt, false);
                var img = cardGo.GetComponent<Image>();
                img.sprite = catalog.LoadSprite(BuyuArtCatalog.V5CardRogueJadeTablet);
                img.type = Image.Type.Simple;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.48f);
                rt.anchoredPosition = new Vector2(startX + i * (cardW + gap), 0f);
                rt.sizeDelta = new Vector2(342f, 446f);

                // Tag badge safely below the sculpted top jade cloud crest
                var tagLbl = BuyuUiToolkit.CreateText(rt, "Tag", catalog.DisplayFont, $"【{opt.tag}】", 18, BuyuUiToolkit.JadeHighlight, TextAnchor.MiddleCenter);
                tagLbl.rectTransform.anchorMin = tagLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.775f);
                tagLbl.rectTransform.sizeDelta = new Vector2(240f, 30f);

                // Icon crest
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(rt, false);
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.sprite = catalog.LoadSprite(perkIcons[i % perkIcons.Length]);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                iconImg.rectTransform.anchorMin = iconImg.rectTransform.anchorMax = new Vector2(0.5f, 0.615f);
                iconImg.rectTransform.sizeDelta = new Vector2(88f, 88f);

                // Title
                var titleLbl = BuyuUiToolkit.CreateText(rt, "Title", catalog.DisplayFont, opt.title, 27, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
                titleLbl.rectTransform.anchorMin = titleLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.455f);
                titleLbl.rectTransform.sizeDelta = new Vector2(260f, 40f);

                // Description
                var descLbl = BuyuUiToolkit.CreateText(rt, "Desc", catalog.PrimaryFont, opt.desc, 17, BuyuUiToolkit.MutedInk, TextAnchor.UpperCenter);
                descLbl.horizontalOverflow = HorizontalWrapMode.Wrap;
                descLbl.verticalOverflow = VerticalWrapMode.Overflow;
                descLbl.rectTransform.anchorMin = descLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.305f);
                descLbl.rectTransform.sizeDelta = new Vector2(246f, 96f);

                // Pick CTA pill
                var cta = BuyuUiToolkit.CreateRegisteredButton(rt, catalog, "primary", "选择此词条",
                    new Vector2(0.5f, 0.145f), Vector2.zero, () => comp.CommitPick(opt.id), 0.68f);

                string capturedId = opt.id;
                cardGo.GetComponent<Button>().onClick.AddListener(() => comp.CommitPick(capturedId));
                if (i == 0 && cta != null)
                {
                    var fg = rootGo.AddComponent<BuyuModalFocusGuard>();
                    fg.CapturePreviousSelection();
                }
            }

            comp._countdownLabel = BuyuUiToolkit.CreateText(rootRt, "Countdown", catalog.DisplayFont,
                "18 秒后自动选择第一张（不打断自动捕鱼）", 18, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextShadow(comp._countdownLabel, 0.85f);
            comp._countdownLabel.rectTransform.anchorMin = comp._countdownLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.17f);
            comp._countdownLabel.rectTransform.sizeDelta = new Vector2(560f, 34f);

            return comp;
        }

        private void CommitPick(string perkId)
        {
            if (_picked) return;
            _picked = true;
            _onPick?.Invoke(perkId);
            Destroy(gameObject);
        }

        private void Update()
        {
            if (_picked) return;
            _remainingSec -= Time.unscaledDeltaTime;
            if (_countdownLabel != null)
                _countdownLabel.text = $"{Mathf.CeilToInt(Mathf.Max(0f, _remainingSec))} 秒后自动选择第一张（不打断自动捕鱼）";
            if (_remainingSec <= 0f)
                CommitPick(_firstOptionId);
        }
    }

    /// <summary>
    /// Free 3-stage Dragon Palace Golden Egg mini-game (0 cost, cash-out anytime, 40% consolation floor).
    /// Uses local Codex hand-painted v5/prop-golden-egg-intact & v5/prop-golden-egg-cracked.
    /// </summary>
    public sealed class BuyuBonusEggModal : MonoBehaviour
    {
        private BuyuArtCatalog _catalog;
        private Action<string, int> _onAction;
        private readonly Image[] _eggImages = new Image[3];
        private readonly Button[] _eggButtons = new Button[3];
        private Text _stageLabel;
        private Text _potLabel;
        private Text _hintLabel;
        private GameObject _cashOutBtnGo;
        private GameObject _closeBtnGo;
        private bool _busy;
        private bool _finished;
        private int _stage = 1;

        public static BuyuBonusEggModal Show(
            Transform parent,
            BuyuArtCatalog catalog,
            string sourceName,
            long baseCoins,
            Action<string, int> onAction)
        {
            var rootGo = new GameObject("BonusEggModal", typeof(RectTransform), typeof(Image), typeof(BuyuBonusEggModal));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;
            rootGo.GetComponent<Image>().color = new Color(0.03f, 0.08f, 0.09f, 0.78f);

            var comp = rootGo.GetComponent<BuyuBonusEggModal>();
            comp._catalog = catalog;
            comp._onAction = onAction;

            // Main sculpted v3 compact dialog shell (already has built-in jade title plaque & top-right close orb)
            var shellGo = new GameObject("Shell", typeof(RectTransform), typeof(Image));
            shellGo.transform.SetParent(rootRt, false);
            var shellImg = shellGo.GetComponent<Image>();
            shellImg.sprite = catalog.LoadSprite(BuyuArtCatalog.V3CompactDialogShell);
            shellImg.type = Image.Type.Simple;
            var shellRt = shellImg.rectTransform;
            shellRt.anchorMin = shellRt.anchorMax = new Vector2(0.5f, 0.5f);
            shellRt.sizeDelta = new Vector2(1100f, 700f);

            // Title text mounted dead-center inside V3CompactDialogShell's built-in green jade header plaque
            var titleLbl = BuyuUiToolkit.CreateText(shellRt, "Title", catalog.DisplayFont, "龙宫金蛋", 23, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter);
            BuyuUiToolkit.AddTextShadow(titleLbl, 0.85f);
            titleLbl.rectTransform.anchorMin = titleLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.865f);
            titleLbl.rectTransform.sizeDelta = new Vector2(240f, 38f);

            comp._stageLabel = BuyuUiToolkit.CreateText(shellRt, "Stage", catalog.DisplayFont,
                $"【{sourceName} 赠礼】第 1/3 层 · 首蛋 100% 必中！", 23, BuyuUiToolkit.DarkInk, TextAnchor.MiddleCenter);
            comp._stageLabel.rectTransform.anchorMin = comp._stageLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.785f);
            comp._stageLabel.rectTransform.sizeDelta = new Vector2(860f, 36f);

            comp._potLabel = BuyuUiToolkit.CreateText(shellRt, "Pot", catalog.DisplayFont,
                $"本层起奖金：{baseCoins:N0} 灵币（最高冲刺 ×5 · 搏失保底 40%）", 20, BuyuUiToolkit.InkAmber, TextAnchor.MiddleCenter);
            comp._potLabel.rectTransform.anchorMin = comp._potLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
            comp._potLabel.rectTransform.sizeDelta = new Vector2(880f, 32f);

            // 3 interactive golden eggs raised cleanly above bottom caption & hint line
            var intactSpr = catalog.LoadSprite(BuyuArtCatalog.V5PropGoldenEggIntact);
            float[] xs = { -276f, 0f, 276f };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var eggGo = new GameObject($"GoldenEgg_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                eggGo.transform.SetParent(shellRt, false);
                var eImg = eggGo.GetComponent<Image>();
                eImg.sprite = intactSpr;
                eImg.preserveAspect = true;
                var eRt = eImg.rectTransform;
                eRt.anchorMin = eRt.anchorMax = new Vector2(0.5f, 0.50f);
                eRt.anchoredPosition = new Vector2(xs[i], 0f);
                eRt.sizeDelta = new Vector2(204f, 240f);

                var tag = BuyuUiToolkit.CreateText(eRt, "EggIdx", catalog.DisplayFont, $"点击砸开 #{i + 1}", 17, BuyuUiToolkit.JadeHighlight, TextAnchor.MiddleCenter);
                tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = new Vector2(0.5f, -0.09f);
                tag.rectTransform.sizeDelta = new Vector2(180f, 28f);

                var btn = eggGo.GetComponent<Button>();
                btn.onClick.AddListener(() => comp.TriggerAction("pick_egg", idx));
                comp._eggImages[i] = eImg;
                comp._eggButtons[i] = btn;
            }

            comp._hintLabel = BuyuUiToolkit.CreateText(shellRt, "Hint", catalog.PrimaryFont,
                "完全免费不扣灵币：砸开第 1 枚必中后，可随时「见好就收」或「再搏翻倍」", 18, BuyuUiToolkit.MutedInk, TextAnchor.MiddleCenter);
            comp._hintLabel.rectTransform.anchorMin = comp._hintLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.205f);
            comp._hintLabel.rectTransform.sizeDelta = new Vector2(880f, 34f);

            var cashCtrl = BuyuUiToolkit.CreateRegisteredButton(shellRt, catalog, "primary", "见好就收带走",
                new Vector2(0.5f, 0.105f), Vector2.zero, () => comp.TriggerAction("cash_out", 0), 0.76f);
            comp._cashOutBtnGo = cashCtrl.gameObject;
            comp._cashOutBtnGo.SetActive(false);

            var closeCtrl = BuyuUiToolkit.CreateRegisteredButton(shellRt, catalog, "secondary", "开心返回渔桌",
                new Vector2(0.5f, 0.105f), Vector2.zero, () => Destroy(rootGo), 0.76f);
            comp._closeBtnGo = closeCtrl.gameObject;
            comp._closeBtnGo.SetActive(false);

            var fg = rootGo.AddComponent<BuyuModalFocusGuard>();
            fg.CapturePreviousSelection();
            return comp;
        }

        private void TriggerAction(string action, int eggIndex)
        {
            if (_busy || _finished) return;
            _busy = true;
            _onAction?.Invoke(action, eggIndex);
        }

        public void ApplyServerResult(BonusEggActionResultDto res)
        {
            _busy = false;
            if (res == null) return;
            _stage = res.stage;
            _finished = res.finished;

            var crackedSpr = _catalog.LoadSprite(BuyuArtCatalog.V5PropGoldenEggCracked);
            var intactSpr = _catalog.LoadSprite(BuyuArtCatalog.V5PropGoldenEggIntact);
            if (res.action == "pick_egg" && res.egg_index >= 0 && res.egg_index < 3 && _eggImages[res.egg_index] != null)
            {
                _eggImages[res.egg_index].sprite = crackedSpr;
                _eggImages[res.egg_index].rectTransform.localScale = Vector3.one * 1.12f;
            }
            if (_hintLabel != null) _hintLabel.text = res.message;

            if (res.finished)
            {
                if (_stageLabel != null)
                    _stageLabel.text = res.won ? "★ 龙宫彩蛋满载而归 ★" : "★ 龙宫保底回礼已入账 ★";
                if (_potLabel != null)
                    _potLabel.text = $"实得彩金：+{res.final_payout:N0} 灵币";
                if (_cashOutBtnGo != null) _cashOutBtnGo.SetActive(false);
                if (_closeBtnGo != null) _closeBtnGo.SetActive(true);
                for (int i = 0; i < 3; i++)
                    if (_eggButtons[i] != null) _eggButtons[i].interactable = false;
            }
            else
            {
                if (_stageLabel != null)
                    _stageLabel.text = $"第 {res.stage}/3 层 · 点击任意金蛋继续翻倍，或见好就收！";
                if (_potLabel != null)
                    _potLabel.text = $"当前已锁奖金：{res.accumulated_coins:N0} 灵币（下层冲击 {(res.stage == 2 ? "×2" : "终极 ×5")}）";
                if (_cashOutBtnGo != null) _cashOutBtnGo.SetActive(true);
                // Reset uncracked appearance for next round choice after a brief beat
                for (int i = 0; i < 3; i++)
                {
                    if (_eggImages[i] != null)
                    {
                        _eggImages[i].sprite = intactSpr;
                        _eggImages[i].rectTransform.localScale = Vector3.one;
                    }
                }
            }
        }

        private void Update()
        {
            if (_finished) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < 3; i++)
            {
                if (_eggImages[i] != null)
                {
                    float sway = Mathf.Sin(t * 3.4f + i * 1.4f) * 3.5f;
                    _eggImages[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, sway);
                }
            }
        }
    }

    /// <summary>Sweeping Azure Dragon Laser Beam VFX spawned from turret muzzle along aimAngleDeg.</summary>
    public sealed class BuyuDragonLaserBeamFx : MonoBehaviour
    {
        private Image _img;
        private float _elapsed;
        private const float Duration = 0.85f;

        public static void Spawn(Transform fxLayer, BuyuArtCatalog catalog, Vector2 originStage, float aimAngleDeg)
        {
            var go = new GameObject("FX_DragonLaserBeam", typeof(RectTransform), typeof(Image), typeof(BuyuDragonLaserBeamFx));
            go.transform.SetParent(fxLayer, false);
            var img = go.GetComponent<Image>();
            img.sprite = catalog.LoadSprite(BuyuArtCatalog.V5VfxDragonLaserBeam);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.06f, 0.5f);
            rt.anchoredPosition = originStage;
            rt.sizeDelta = new Vector2(2150f, 235f);
            rt.localRotation = Quaternion.Euler(0f, 0f, aimAngleDeg);

            go.GetComponent<BuyuDragonLaserBeamFx>()._img = img;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= Duration) { Destroy(gameObject); return; }
            float p = _elapsed / Duration;
            float scaleY = p < 0.18f ? Mathf.Lerp(0.25f, 1.18f, p / 0.18f) : Mathf.Lerp(1.18f, 0.35f, (p - 0.18f) / 0.82f);
            transform.localScale = new Vector3(1f, scaleY, 1f);
            if (_img != null)
            {
                float alpha = p < 0.65f ? 1f : Mathf.Clamp01(1f - (p - 0.65f) / 0.35f);
                _img.color = new Color(1f, 1f, 1f, alpha);
            }
        }
    }

    /// <summary>Spinning Taiji Oceanic Vortex Whirlpool VFX spawned at Vortex Crab burst position.</summary>
    public sealed class BuyuVortexWhirlpoolFx : MonoBehaviour
    {
        private Image _img;
        private float _elapsed;
        private const float Duration = 1.15f;

        public static void Spawn(Transform fxLayer, BuyuArtCatalog catalog, Vector2 stagePos)
        {
            var go = new GameObject("FX_VortexWhirlpool", typeof(RectTransform), typeof(Image), typeof(BuyuVortexWhirlpoolFx));
            go.transform.SetParent(fxLayer, false);
            var img = go.GetComponent<Image>();
            img.sprite = catalog.LoadSprite(BuyuArtCatalog.V5VfxVortexWhirlpool);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = stagePos;
            rt.sizeDelta = new Vector2(460f, 460f);

            go.GetComponent<BuyuVortexWhirlpoolFx>()._img = img;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= Duration) { Destroy(gameObject); return; }
            float p = _elapsed / Duration;
            transform.Rotate(0f, 0f, -340f * Time.deltaTime);
            float sc = p < 0.25f ? Mathf.Lerp(0.3f, 1.15f, p / 0.25f) : (p < 0.78f ? 1.15f : Mathf.Lerp(1.15f, 1.45f, (p - 0.78f) / 0.22f));
            transform.localScale = Vector3.one * sc;
            if (_img != null)
            {
                float alpha = p < 0.75f ? 0.92f : Mathf.Lerp(0.92f, 0f, (p - 0.75f) / 0.25f);
                _img.color = new Color(1f, 1f, 1f, alpha);
            }
        }
    }
}
