using System;
using BuyuClient.Art;
using BuyuClient.Platform;
using BuyuClient.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.UI
{
    /// <summary>
    /// Zero-preach, 100% non-blocking, always-skippable 45-second interactive onboarding (§六.3).
    /// NEVER gray-locks the screen or stacks wall-of-text dialogs: guides the 4 core gameplay loops
    /// live in-table via a compact floating speech bubble + bobbing gold highlight arrow + persistent "老玩家跳过引导" button.
    /// </summary>
    public sealed class BuyuInteractiveTutorialOverlay : MonoBehaviour
    {
        private const string LocalSaveKey = "buyu_tutorial_v6_done";

        private BuyuArtCatalog _catalog;
        private RectTransform _bubbleRt;
        private RectTransform _arrowRt;
        private Text _stepBadgeLabel;
        private Text _guideTextLabel;
        private Action<string, uint> _onPersistAction; // ("step"|"skip"|"complete", stepIdx)

        private int _currentStep = 1; // 1..4
        private float _stepTimer;
        private bool _finished;

        public int CurrentStep => _currentStep;
        public bool IsFinished => _finished;

        public static bool IsAlreadyCompleted(bool profileCompleted)
        {
            if (profileCompleted) return true;
            try
            {
                if (PlayerPrefs.GetInt(LocalSaveKey, 0) == 1) return true;
                string cloud = PlatformServiceRegistry.Active.LoadCloudPayload(LocalSaveKey);
                return cloud == "1";
            }
            catch { return false; }
        }

        public static void MarkLocalAndCloudState(bool completed)
        {
            try
            {
                PlayerPrefs.SetInt(LocalSaveKey, completed ? 1 : 0);
                PlatformServiceRegistry.Active.SaveCloudPayload(LocalSaveKey, completed ? "1" : "0");
            }
            catch { }
        }

        public static BuyuInteractiveTutorialOverlay AttachIfNeeded(
            Transform safeHudParent,
            BuyuArtCatalog catalog,
            bool profileTutorialCompleted,
            bool forceReplay,
            Action<string, uint> onPersistAction)
        {
            if (!forceReplay && IsAlreadyCompleted(profileTutorialCompleted))
                return null;

            var existing = safeHudParent.GetComponentInChildren<BuyuInteractiveTutorialOverlay>(true);
            if (existing != null)
                Destroy(existing.gameObject);

            var rootGo = new GameObject("Interactive45sTutorialOverlay", typeof(RectTransform), typeof(BuyuInteractiveTutorialOverlay));
            rootGo.transform.SetParent(safeHudParent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;

            var comp = rootGo.GetComponent<BuyuInteractiveTutorialOverlay>();
            comp.BuildUI(catalog, onPersistAction);
            return comp;
        }

        private void BuildUI(BuyuArtCatalog catalog, Action<string, uint> onPersistAction)
        {
            _catalog = catalog;
            _onPersistAction = onPersistAction;

            // Non-blocking compact floating bubble (raycastTarget = false on container so sea clicks pass straight through!)
            var bubbleGo = new GameObject("NonBlockingGuideBubble", typeof(RectTransform), typeof(Image));
            bubbleGo.transform.SetParent(transform, false);
            var bubbleImg = bubbleGo.GetComponent<Image>();
            bubbleImg.sprite = BuyuThemeManager.Instance.ResolveSprite(catalog, BuyuArtCatalog.V3CardIvorySelected)
                               ?? catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade);
            bubbleImg.raycastTarget = false;
            _bubbleRt = bubbleImg.rectTransform;
            _bubbleRt.anchorMin = _bubbleRt.anchorMax = new Vector2(0.5f, 0.23f);
            _bubbleRt.pivot = new Vector2(0.5f, 0.5f);
            _bubbleRt.sizeDelta = new Vector2(760f, 94f);

            // Step badge pill on left
            var stepPill = BuyuUiToolkit.CreateImage(_bubbleRt, "StepPill", catalog.LoadSprite(BuyuArtCatalog.V3TablePillJade));
            stepPill.raycastTarget = false;
            stepPill.rectTransform.anchorMin = stepPill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            stepPill.rectTransform.pivot = new Vector2(0f, 0.5f);
            stepPill.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            stepPill.rectTransform.sizeDelta = new Vector2(106f, 38f);

            _stepBadgeLabel = BuyuUiToolkit.CreateText(stepPill.rectTransform, "StepText", catalog.DisplayFont,
                "实操 1/4", 17, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter);
            _stepBadgeLabel.rectTransform.anchorMin = Vector2.zero;
            _stepBadgeLabel.rectTransform.anchorMax = Vector2.one;
            _stepBadgeLabel.rectTransform.offsetMin = _stepBadgeLabel.rectTransform.offsetMax = Vector2.zero;

            // Concise 1-sentence actionable prompt
            _guideTextLabel = BuyuUiToolkit.CreateText(_bubbleRt, "GuideCopy", catalog.PrimaryFont, "",
                18, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 13);
            _guideTextLabel.rectTransform.anchorMin = new Vector2(0f, 0.10f);
            _guideTextLabel.rectTransform.anchorMax = new Vector2(1f, 0.90f);
            _guideTextLabel.rectTransform.offsetMin = new Vector2(136f, 0f);
            _guideTextLabel.rectTransform.offsetMax = new Vector2(-172f, 0f);

            // Always-available 1-click "老玩家跳过引导" button
            var skipCtrl = BuyuUiToolkit.CreateRegisteredButton(_bubbleRt, catalog, "secondary", "老玩家跳过引导",
                new Vector2(1f, 0.5f), new Vector2(-88f, 0f), SkipImmediately, 0.54f);
            skipCtrl.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            // Animated non-blocking target highlight pointer arrow
            var arrowGo = new GameObject("TargetHighlightArrow", typeof(RectTransform), typeof(Image));
            arrowGo.transform.SetParent(transform, false);
            var arrowImg = arrowGo.GetComponent<Image>();
            arrowImg.sprite = catalog.LoadSprite(catalog.HasAsset("ornaments/aim-gold") ? "ornaments/aim-gold" : BuyuArtCatalog.RaceCrown);
            arrowImg.preserveAspect = true;
            arrowImg.raycastTarget = false;
            _arrowRt = arrowImg.rectTransform;
            _arrowRt.sizeDelta = new Vector2(68f, 68f);

            ApplyStepVisual(1);
        }

        public void NotifyPlayerFiredOrCaught()
        {
            if (!_finished && _currentStep == 1)
                AdvanceToStep(2);
        }

        public void NotifyPlayerCastSkillOrGuard()
        {
            if (!_finished && _currentStep == 2)
                AdvanceToStep(3);
        }

        public void NotifyPlayerPickedPerkOrAdjustedBet()
        {
            if (!_finished && _currentStep == 3)
                AdvanceToStep(4);
        }

        public void NotifyPlayerTriggeredUltimateOrSword()
        {
            if (!_finished && _currentStep == 4)
                CompleteTutorial();
        }

        public void SkipImmediately()
        {
            if (_finished) return;
            _finished = true;
            MarkLocalAndCloudState(true);
            _onPersistAction?.Invoke("skip", 4);
            Destroy(gameObject);
        }

        private void CompleteTutorial()
        {
            if (_finished) return;
            _finished = true;
            MarkLocalAndCloudState(true);
            _onPersistAction?.Invoke("complete", 4);
            Destroy(gameObject);
        }

        private void AdvanceToStep(int nextStep)
        {
            if (_finished) return;
            if (nextStep > 4)
            {
                CompleteTutorial();
                return;
            }
            _currentStep = nextStep;
            _stepTimer = 0f;
            _onPersistAction?.Invoke("step", (uint)_currentStep);
            ApplyStepVisual(_currentStep);
        }

        private void ApplyStepVisual(int step)
        {
            bool portrait = BuyuThemeManager.Instance.ActiveOrientation == UiOrientation.Portrait;
            _bubbleRt.anchorMin = _bubbleRt.anchorMax = new Vector2(0.5f, portrait ? 0.20f : 0.22f);
            _bubbleRt.sizeDelta = portrait ? new Vector2(920f, 102f) : new Vector2(780f, 92f);

            _stepBadgeLabel.text = $"实操 {step}/4";
            switch (step)
            {
                case 1:
                    _guideTextLabel.text = "① 点海面灵鱼直接开炮爆金！（底部可一键开自动开火）";
                    SetArrowTarget(new Vector2(0.52f, 0.56f));
                    break;
                case 2:
                    _guideTextLabel.text = "② 妖王红圈预警时点下方【护持】弹反震波，反赚双倍彩金并破甲 35%！";
                    SetArrowTarget(new Vector2(0.38f, 0.11f));
                    break;
                case 3:
                    _guideTextLabel.text = "③ 捕获满数享【免费三选一仙缘】；灵币低于 500 享每周 21 次免费灵泉托底！";
                    SetArrowTarget(new Vector2(0.55f, 0.11f));
                    break;
                default:
                    _guideTextLabel.text = "④ 蓄满共鸣点右侧【四海龙魂合击】（单人由免费伴宠小玄龟协同）满屏清场！";
                    SetArrowTarget(new Vector2(0.92f, 0.48f));
                    break;
            }
        }

        private void SetArrowTarget(Vector2 normalizedAnchor)
        {
            if (_arrowRt == null) return;
            _arrowRt.anchorMin = _arrowRt.anchorMax = normalizedAnchor;
            _arrowRt.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            if (_finished) return;
            _stepTimer += Time.unscaledDeltaTime;
            if (_arrowRt != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 6.2f) * 10f;
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6.2f) * 0.10f;
                _arrowRt.anchoredPosition = new Vector2(0f, bob);
                _arrowRt.localScale = Vector3.one * pulse;
            }
            // Auto-pace within 45 seconds total (~11s per step max) so hands-free auto-fire players breeze right through!
            if (_stepTimer >= 11.2f)
                AdvanceToStep(_currentStep + 1);
        }
    }
}
