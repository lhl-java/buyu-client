using System;
using System.Collections.Generic;
using Buyu;
using BuyuClient.Art;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BuyuClient.UI
{
    [Serializable]
    public sealed class BuyuTableHudV2Layout
    {
        public TopHeaderBarLayout topHeaderBar;
        public BottomControlDockLayout bottomControlDock;
        public ModalWindowShellLayout modalWindowShell;
        public LobbySeaCardShellLayout lobbySeaCardShell;

        [Serializable]
        public sealed class TopHeaderBarLayout
        {
            public int[] size = { 1548, 178 };
            public int[] backSocket = { 48, 38, 85, 86 };
            public int[] avatarSocket = { 166, 36, 89, 89 };
            public int[] playerNameRect = { 271, 44, 216, 30 };
            public int[] playerSubtitleRect = { 271, 74, 216, 23 };
            public int[] progressTrackRect = { 279, 101, 189, 12 };
            public int[] seaTitleRect = { 626, 44, 294, 59 };
            public int[] roomSubtitleRect = { 669, 130, 208, 31 };
            public int[] coinCapsuleRect = { 1015, 54, 116, 48 };
            public int[] coinPlusRect = { 1131, 54, 49, 49 };
            public int[] jadeCapsuleRect = { 1209, 54, 113, 48 };
            public int[] jadePlusRect = { 1322, 54, 49, 49 };
            public int[] settingsSocket = { 1415, 38, 85, 86 };
        }

        [Serializable]
        public sealed class BottomControlDockLayout
        {
            public int[] size = { 980, 170 };
            public int[] skillTrayRect = { 80, 62, 353, 61 };
            public int[] betMinusSocket = { 467, 70, 50, 50 };
            public int[] betReadoutRect = { 523, 66, 106, 58 };
            public int[] betPlusSocket = { 637, 70, 50, 50 };
            public int[] actionTrayRect = { 715, 62, 184, 61 };
        }

        [Serializable]
        public sealed class ModalWindowShellLayout
        {
            public int[] size = { 1680, 944 };
            public int[] titlePlaqueRect = { 616, 60, 452, 68 };
            public int[] closeHitboxRect = { 1510, 50, 104, 104 };
            public int[] contentAreaRect = { 240, 246, 1228, 628 };
        }

        [Serializable]
        public sealed class LobbySeaCardShellLayout
        {
            public int[] size = { 332, 464 };
            public int[] titlePlaqueRect = { 42, 33, 248, 46 };
            public int[] portalRect = { 23, 92, 285, 230 };
            public int[] footerApronRect = { 21, 327, 289, 113 };
            public int[] subtitleRect = { 26, 333, 279, 32 };
            public int[] ctaCenter = { 166, 402 };
        }

        private static BuyuTableHudV2Layout _cached;

        public static BuyuTableHudV2Layout Load()
        {
            if (_cached != null) return _cached;
            var ta = Resources.Load<TextAsset>("Buyu/table-hud-v2-layout");
            if (ta != null && !string.IsNullOrWhiteSpace(ta.text))
                _cached = JsonUtility.FromJson<BuyuTableHudV2Layout>(ta.text);
            _cached ??= new BuyuTableHudV2Layout();
            _cached.topHeaderBar ??= new TopHeaderBarLayout();
            _cached.bottomControlDock ??= new BottomControlDockLayout();
            _cached.modalWindowShell ??= new ModalWindowShellLayout();
            _cached.lobbySeaCardShell ??= new LobbySeaCardShellLayout();
            return _cached;
        }
    }

    [Serializable]
    public sealed class BuyuUiFidelityV3Layout
    {
        public ModalShellV3Layout modalWindowShellV3;
        public ModalShellV3Layout compactDialogShellV3;
        public LobbyProfileScrollLayout lobbyProfileScroll;
        public LobbyCurrencyPillLayout lobbyCurrencyPill;
        public LobbySeaCardFrameLayout lobbySeaCardFrame;
        public LobbyBottomDockLayout lobbyBottomDock;
        public SeatPlateIvoryLayout seatPlateIvory;

        [Serializable]
        public sealed class ModalShellV3Layout
        {
            public int[] size = { 1680, 944 };
            public int[] titlePlaqueRect = { 572, 44, 536, 72 };
            public int[] closeHitboxRect = { 1512, 44, 116, 116 };
            public int[] contentAreaRect = { 134, 148, 1412, 712 };
        }

        [Serializable]
        public sealed class LobbyProfileScrollLayout
        {
            public int[] size = { 486, 120 };
            public int[] avatarSocket = { 35, 16, 88, 88 };
            public int[] nameRect = { 136, 26, 298, 34 };
            public int[] coinsRect = { 136, 62, 298, 26 };
            public int[] progressTrackRect = { 136, 92, 280, 12 };
        }

        [Serializable]
        public sealed class LobbyCurrencyPillLayout
        {
            public int[] size = { 228, 60 };
            public int[] iconSocket = { 16, 12, 36, 36 };
            public int[] valueRect = { 56, 10, 120, 40 };
            public int[] plusHitRect = { 176, 7, 46, 46 };
        }

        [Serializable]
        public sealed class LobbySeaCardFrameLayout
        {
            public int[] size = { 380, 588 };
            public int[] titlePlaqueRect = { 68, 30, 244, 56 };
            public int[] portalRect = { 18, 86, 344, 486 };
            public int[] subtitleRect = { 32, 450, 316, 30 };
            public int[] ctaCenter = { 190, 524 };
        }

        [Serializable]
        public sealed class LobbyBottomDockLayout
        {
            public int[] size = { 1660, 154 };
            public int[] pedestalSize = { 76, 76 };
            public int pedestalYFromTop = 10;
            public int labelYFromTop = 98;
        }

        [Serializable]
        public sealed class SeatPlateIvoryLayout
        {
            public int[] size = { 280, 72 };
            public int[] localSize = { 280, 82 };
            public int[] portraitSocket = { 6, 6, 58, 58 };
            public int[] nameRect = { 72, 12, 174, 24 };
            public int[] coinsRect = { 72, 38, 174, 22 };
        }

        private static BuyuUiFidelityV3Layout _cached;

        public static BuyuUiFidelityV3Layout Load()
        {
            if (_cached != null) return _cached;
            var ta = Resources.Load<TextAsset>("Buyu/ui-fidelity-v3-layout");
            if (ta != null && !string.IsNullOrWhiteSpace(ta.text))
                _cached = JsonUtility.FromJson<BuyuUiFidelityV3Layout>(ta.text);
            _cached ??= new BuyuUiFidelityV3Layout();
            _cached.modalWindowShellV3 ??= new ModalShellV3Layout();
            _cached.compactDialogShellV3 ??= new ModalShellV3Layout
            {
                size = new[] { 960, 608 },
                titlePlaqueRect = new[] { 336, 42, 288, 66 },
                closeHitboxRect = new[] { 832, 42, 96, 96 },
                contentAreaRect = new[] { 98, 134, 764, 412 },
            };
            _cached.lobbyProfileScroll ??= new LobbyProfileScrollLayout();
            _cached.lobbyCurrencyPill ??= new LobbyCurrencyPillLayout();
            _cached.lobbySeaCardFrame ??= new LobbySeaCardFrameLayout();
            _cached.lobbyBottomDock ??= new LobbyBottomDockLayout();
            _cached.seatPlateIvory ??= new SeatPlateIvoryLayout();
            return _cached;
        }
    }

    [Serializable]
    public sealed class BuyuUiFidelityV4Layout
    {
        public LoadingScreenV4Layout loadingScreenV4;
        public RankingChampionPodiumLayout rankingChampionPodium;

        [Serializable]
        public sealed class LoadingScreenV4Layout
        {
            public int[] size = { 1920, 1080 };
            public int[] titlePlaqueRect = { 668, 712, 584, 86 };
            public int[] progressTrackRect = { 496, 826, 928, 48 };
            public int[] percentRect = { 880, 826, 160, 48 };
            public int[] tipRect = { 650, 910, 620, 46 };
        }

        [Serializable]
        public sealed class RankingChampionPodiumLayout
        {
            public int[] size = { 518, 471 };
            public int[] avatarSocketRect = { 156, 92, 208, 194 };
            public int[] nameRect = { 144, 290, 230, 40 };
            public int[] scoreTitleRect = { 126, 348, 266, 30 };
            public int[] scoreValueRect = { 116, 378, 286, 56 };
        }

        private static BuyuUiFidelityV4Layout _cached;

        public static BuyuUiFidelityV4Layout Load()
        {
            if (_cached != null) return _cached;
            var ta = Resources.Load<TextAsset>("Buyu/ui-fidelity-v4-layout");
            if (ta != null && !string.IsNullOrWhiteSpace(ta.text))
                _cached = JsonUtility.FromJson<BuyuUiFidelityV4Layout>(ta.text);
            _cached ??= new BuyuUiFidelityV4Layout();
            _cached.loadingScreenV4 ??= new LoadingScreenV4Layout();
            _cached.rankingChampionPodium ??= new RankingChampionPodiumLayout();
            return _cached;
        }
    }

    /// <summary>
    /// Shared production UI builder backed strictly by buyu-image's accepted
    /// 1:1 commercial shells, nine-slice panels, registered 8-family controls, icons,
    /// and Daoist calligraphic + Noto CJK fonts.
    /// Implements shared dialogs (27-rewards, 29-dialogs, 30-empty-states).
    /// </summary>
    public static class BuyuUiToolkit
    {
        public static void PlaceTopLeftRect(RectTransform rt, int[] rectPx)
        {
            if (rt == null || rectPx == null || rectPx.Length < 4) return;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(rectPx[0], -rectPx[1]);
            rt.sizeDelta = new Vector2(rectPx[2], rectPx[3]);
        }
        // High-contrast ink palette for LIGHT cream / parchment surfaces (resource-capsule, bottom-rail, panels, list-row, bounty, race score cells)
        public static readonly Color DarkInk = new(0.11f, 0.24f, 0.20f, 1f);
        public static readonly Color InkAmber = new(0.62f, 0.34f, 0.04f, 1f);
        public static readonly Color MutedInk = new(0.28f, 0.38f, 0.34f, 1f);
        public static readonly Color JadeHighlight = new(0.06f, 0.44f, 0.32f, 1f);
        public static readonly Color CrimsonInk = new(0.68f, 0.16f, 0.12f, 1f);

        // Luminous cream/gold palette strictly for DARK jade, crimson, or shadowed ocean surfaces
        public static readonly Color WarmGold = new(1f, 0.90f, 0.48f, 1f);
        public static readonly Color LightCream = new(0.99f, 0.96f, 0.87f, 1f);

        public static void ApplySlicedHeightScale(Image img, float targetHeight)
        {
            if (img == null || img.sprite == null) return;
            img.type = Image.Type.Sliced;
            float sprH = img.sprite.rect.height;
            if (sprH > 1f && targetHeight > 1f)
                img.pixelsPerUnitMultiplier = Mathf.Clamp(sprH / targetHeight, 0.4f, 12f);
        }

        public static Shadow AddTextShadow(Text t, float alpha = 0.72f)
        {
            if (t == null) return null;
            var s = t.gameObject.GetComponent<Shadow>() ?? t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0.03f, 0.08f, 0.07f, alpha);
            s.effectDistance = new Vector2(1.2f, -1.5f);
            return s;
        }

        public static Outline AddTextOutline(Text t, float alpha = 0.82f)
        {
            if (t == null) return null;
            var o = t.gameObject.GetComponent<Outline>() ?? t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.03f, 0.09f, 0.08f, alpha);
            o.effectDistance = new Vector2(1.25f, -1.25f);
            return o;
        }

        public static void ConfigureBestFit(Text t, int minSize, int maxSize)
        {
            if (t == null) return;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(8, minSize);
            t.resizeTextMaxSize = Mathf.Max(minSize, maxSize);
        }

        public static RectTransform CreateModalWindow(
            Transform overlayParent,
            BuyuArtCatalog catalog,
            string title,
            bool large,
            Action onClose,
            out RectTransform contentArea)
        {
            var dimGo = new GameObject($"Modal_{title}", typeof(RectTransform), typeof(Image), typeof(Button));
            dimGo.transform.SetParent(overlayParent, false);
            var focusGuard = dimGo.AddComponent<BuyuModalFocusGuard>();
            focusGuard.CapturePreviousSelection();
            var dimImg = dimGo.GetComponent<Image>();
            dimImg.color = new Color(0.02f, 0.06f, 0.08f, 0.78f);
            StretchFull(dimImg.rectTransform);
            var dimBtn = dimGo.GetComponent<Button>();
            dimBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            dimBtn.onClick.AddListener(() => onClose?.Invoke());

            var winGo = new GameObject("WindowPanel", typeof(RectTransform), typeof(Image));
            winGo.transform.SetParent(dimGo.transform, false);
            var winImg = winGo.GetComponent<Image>();
            var winRt = winImg.rectTransform;
            winRt.anchorMin = winRt.anchorMax = new Vector2(0.5f, 0.5f);

            var tm = BuyuClient.Theme.BuyuThemeManager.Instance;
            bool isPortrait = tm.ActiveOrientation == BuyuClient.Theme.UiOrientation.Portrait;
            var layoutManifest = tm.GetLayoutManifest(tm.ActiveOrientation);
            var v3 = BuyuUiFidelityV3Layout.Load();

            // Independent Portrait Modal Shell (960x1056) OR Themed Landscape Modal Shell (1680x944) with explicit Per-UI Anchor Contract!
            if ((large || isPortrait) && catalog.HasAsset(BuyuArtCatalog.V3ModalWindowShell1680))
            {
                winImg.sprite = catalog.LoadSprite(BuyuArtCatalog.V3ModalWindowShell1680);
                winImg.type = Image.Type.Simple;
                winImg.preserveAspect = false;
                BuyuClient.Theme.BuyuThemeManager.ApplyExplicitNodeAnchor(winRt, layoutManifest, "ModalShell");
                winRt.sizeDelta = new Vector2(layoutManifest.modalShellSize[0], layoutManifest.modalShellSize[1]);

                var titleLbl = CreateText(winRt, "TitleText", catalog.DisplayFont, title, isPortrait ? 27 : 25, LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 14);
                titleLbl.verticalOverflow = VerticalWrapMode.Truncate;
                int insetX = (!isPortrait && tm.ActiveTheme == BuyuClient.Theme.ThemeId.DaoQ) ? 68 : 16;
                int insetY = (!isPortrait && tm.ActiveTheme == BuyuClient.Theme.ThemeId.DaoQ) ? 14 : 8;
                PlaceTopLeftRect(titleLbl.rectTransform, new[]
                {
                    layoutManifest.modalTitleRect[0] + insetX,
                    layoutManifest.modalTitleRect[1] + insetY,
                    Math.Max(120, layoutManifest.modalTitleRect[2] - insetX * 2),
                    Math.Max(36, layoutManifest.modalTitleRect[3] - insetY * 2),
                });
                AddTextOutline(titleLbl, 0.88f);

                var closeHitGo = new GameObject("ModalCloseHitbox", typeof(RectTransform), typeof(Image), typeof(Button));
                closeHitGo.transform.SetParent(winRt, false);
                var closeHitImg = closeHitGo.GetComponent<Image>();
                closeHitImg.color = Color.clear;
                closeHitImg.raycastTarget = true;
                PlaceTopLeftRect(closeHitImg.rectTransform, layoutManifest.modalCloseRect);
                if (isPortrait && tm.ActiveTheme == BuyuClient.Theme.ThemeId.Native)
                {
                    var xGlyph = CreateText(closeHitImg.rectTransform, "CloseGlyph", catalog.DisplayFont, "×", 36, LightCream, TextAnchor.MiddleCenter);
                    AddTextOutline(xGlyph, 0.85f);
                    StretchFull(xGlyph.rectTransform);
                }
                closeHitGo.GetComponent<Button>().onClick.AddListener(() => onClose?.Invoke());

                var bodyGo = new GameObject("ContentArea", typeof(RectTransform));
                bodyGo.transform.SetParent(winRt, false);
                contentArea = bodyGo.GetComponent<RectTransform>();
                PlaceTopLeftRect(contentArea, layoutManifest.modalContentRect);
                return dimImg.rectTransform;
            }

            if (!large && catalog.HasAsset(BuyuArtCatalog.V3CompactDialogShell))
            {
                // Xuanming V2 1:1 compact floating dialog shell (960x608, scale = 1.000)
                var cl = v3.compactDialogShellV3;
                winImg.sprite = catalog.LoadSprite(BuyuArtCatalog.V3CompactDialogShell);
                winImg.type = Image.Type.Simple;
                winImg.preserveAspect = false;
                winRt.sizeDelta = new Vector2(cl.size[0], cl.size[1]);

                var titleLbl = CreateText(winRt, "TitleText", catalog.DisplayFont, title, 25, LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 15);
                PlaceTopLeftRect(titleLbl.rectTransform, new[]
                {
                    cl.titlePlaqueRect[0] + 8,
                    cl.titlePlaqueRect[1] + 4,
                    cl.titlePlaqueRect[2] - 16,
                    cl.titlePlaqueRect[3] - 8,
                });
                AddTextShadow(titleLbl, 0.88f);

                var closeHitGo = new GameObject("ModalCloseHitbox", typeof(RectTransform), typeof(Image), typeof(Button));
                closeHitGo.transform.SetParent(winRt, false);
                var closeHitImg = closeHitGo.GetComponent<Image>();
                closeHitImg.color = Color.clear;
                closeHitImg.raycastTarget = true;
                PlaceTopLeftRect(closeHitImg.rectTransform, cl.closeHitboxRect);
                closeHitGo.GetComponent<Button>().onClick.AddListener(() => onClose?.Invoke());

                var bodyGo = new GameObject("ContentArea", typeof(RectTransform));
                bodyGo.transform.SetParent(winRt, false);
                contentArea = bodyGo.GetComponent<RectTransform>();
                PlaceTopLeftRect(contentArea, cl.contentAreaRect);
                return dimImg.rectTransform;
            }

            if (large && catalog.HasAsset(BuyuArtCatalog.ModalWindowShell1680))
            {
                // Legacy v2 fallback
                var ml = BuyuTableHudV2Layout.Load().modalWindowShell;
                winImg.sprite = catalog.LoadSprite(BuyuArtCatalog.ModalWindowShell1680);
                winImg.type = Image.Type.Simple;
                winImg.preserveAspect = false;
                winRt.sizeDelta = new Vector2(ml.size[0], ml.size[1]);

                var titleLbl = CreateText(winRt, "TitleText", catalog.DisplayFont, title, 25, LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 16);
                PlaceTopLeftRect(titleLbl.rectTransform, new[]
                {
                    ml.titlePlaqueRect[0] + 10,
                    ml.titlePlaqueRect[1] + 8,
                    ml.titlePlaqueRect[2] - 20,
                    ml.titlePlaqueRect[3] - 16,
                });
                AddTextShadow(titleLbl, 0.88f);

                var closeHitGo = new GameObject("ModalCloseHitbox", typeof(RectTransform), typeof(Image), typeof(Button));
                closeHitGo.transform.SetParent(winRt, false);
                var closeHitImg = closeHitGo.GetComponent<Image>();
                closeHitImg.color = Color.clear;
                closeHitImg.raycastTarget = true;
                PlaceTopLeftRect(closeHitImg.rectTransform, ml.closeHitboxRect);
                closeHitGo.GetComponent<Button>().onClick.AddListener(() => onClose?.Invoke());

                var bodyGo = new GameObject("ContentArea", typeof(RectTransform));
                bodyGo.transform.SetParent(winRt, false);
                contentArea = bodyGo.GetComponent<RectTransform>();
                PlaceTopLeftRect(contentArea, ml.contentAreaRect);
                return dimImg.rectTransform;
            }

            // Compact dialogs use the dedicated 9-sliced runtime modal frame (panel-runtime)
            winImg.sprite = catalog.LoadSprite("ui/runtime-panel/panel-runtime");
            winImg.type = Image.Type.Sliced;
            winImg.pixelsPerUnitMultiplier = large ? 1.15f : 1.45f;
            winRt.sizeDelta = large ? new Vector2(1260f, 780f) : new Vector2(780f, 520f);

            // Ornate Daoist jade title plaque at natural 520:150 aspect ratio
            var plaque = CreateImage(winRt, "TitlePlaque", catalog.LoadSprite("ui/panels/title-plaque"));
            plaque.rectTransform.anchorMin = plaque.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            plaque.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            plaque.rectTransform.sizeDelta = large ? new Vector2(520f, 134f) : new Vector2(400f, 110f);

            var compactTitle = CreateText(plaque.rectTransform, "TitleText", catalog.DisplayFont, title, 25, LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 15);
            compactTitle.rectTransform.anchorMin = new Vector2(0.16f, 0.16f);
            compactTitle.rectTransform.anchorMax = new Vector2(0.84f, 0.66f);
            compactTitle.rectTransform.offsetMin = compactTitle.rectTransform.offsetMax = Vector2.zero;
            AddTextShadow(compactTitle, 0.85f);

            // Registered close button
            CreateRegisteredButton(winRt, catalog, "close", string.Empty, new Vector2(1f, 1f), new Vector2(-28f, -28f), onClose);

            var compactBodyGo = new GameObject("ContentArea", typeof(RectTransform));
            compactBodyGo.transform.SetParent(winRt, false);
            contentArea = compactBodyGo.GetComponent<RectTransform>();
            contentArea.anchorMin = Vector2.zero;
            contentArea.anchorMax = Vector2.one;
            contentArea.offsetMin = new Vector2(54f, 44f);
            contentArea.offsetMax = new Vector2(-54f, -86f);

            return dimImg.rectTransform;
        }

        public static BuyuRegisteredControl CreateRegisteredButton(
            Transform parent,
            BuyuArtCatalog catalog,
            string familyId,
            string label,
            Vector2 anchor,
            Vector2 anchoredPos,
            Action onClick,
            float extraScale = 1f)
        {
            var go = new GameObject($"Btn_{familyId}_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.localScale = Vector3.one * extraScale;

            var ctrl = go.AddComponent<BuyuRegisteredControl>();
            var dict = new Dictionary<string, ArtAsset>(catalog.Assets, StringComparer.Ordinal);
            ctrl.Init(catalog.GetUiFamily(familyId), dict, catalog.DisplayFont, label, onClick);
            return ctrl;
        }

        public static RectTransform CreateScrollContainer(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, float spacing = 12f)
        {
            var scrollGo = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(parent, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = anchorMin;
            scrollRt.anchorMax = anchorMax;
            scrollRt.offsetMin = offsetMin;
            scrollRt.offsetMax = offsetMax;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollRt, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(6, 6, 6, 6);

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = contentRt;
            sr.viewport = scrollRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            return contentRt;
        }

        public static RectTransform CreateListRow(Transform listContent, BuyuArtCatalog catalog, float height = 96f, bool selected = false)
        {
            var rowGo = new GameObject("ListRow", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            rowGo.transform.SetParent(listContent, false);
            var img = rowGo.GetComponent<Image>();
            string rowId = selected && catalog.HasAsset(BuyuArtCatalog.V3RowCleanSelected)
                ? BuyuArtCatalog.V3RowCleanSelected
                : (catalog.HasAsset(BuyuArtCatalog.V3RowCleanIvory) ? BuyuArtCatalog.V3RowCleanIvory : "ui/panels/list-row");
            img.sprite = catalog.LoadSprite(rowId);
            ApplySlicedHeightScale(img, height);
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = new Vector2(0f, height);
            var le = rowGo.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            return img.rectTransform;
        }

        public static RectTransform CreateScrollGridContainer(
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 cellSize,
            Vector2 spacing,
            int columns,
            RectOffset padding = null)
        {
            var scrollGo = new GameObject("GridScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(parent, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = anchorMin;
            scrollRt.anchorMax = anchorMax;
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = Vector2.zero;

            var contentGo = new GameObject("GridContent", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollRt, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var glg = contentGo.GetComponent<GridLayoutGroup>();
            glg.cellSize = cellSize;
            glg.spacing = spacing;
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = Math.Max(1, columns);
            glg.childAlignment = TextAnchor.UpperCenter;
            glg.padding = padding ?? new RectOffset(8, 8, 8, 12);

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = contentRt;
            sr.viewport = scrollRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            return contentRt;
        }

        public static RectTransform CreateGridCard(Transform parent, BuyuArtCatalog catalog, bool selected = false, Action onClick = null)
        {
            var go = new GameObject(selected ? "GridCard_Selected" : "GridCard", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            string assetId = selected && catalog.HasAsset(BuyuArtCatalog.V3CardIvorySelected)
                ? BuyuArtCatalog.V3CardIvorySelected
                : (catalog.HasAsset(BuyuArtCatalog.V3CardIvoryNormal) ? BuyuArtCatalog.V3CardIvoryNormal : "ui/hud/slot-normal");
            img.sprite = catalog.LoadSprite(assetId);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.25f;
            img.raycastTarget = onClick != null;
            if (onClick != null)
            {
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => onClick());
            }
            return img.rectTransform;
        }

        public static RectTransform CreateGrandCard(Transform parent, BuyuArtCatalog catalog, Action onClick = null)
        {
            var go = new GameObject("GrandGoldCard", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = catalog.LoadSprite(catalog.HasAsset(BuyuArtCatalog.V4CardGrandGold) ? BuyuArtCatalog.V4CardGrandGold : BuyuArtCatalog.V3CardIvorySelected);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.15f;
            img.raycastTarget = onClick != null;
            if (onClick != null)
            {
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => onClick());
            }
            return img.rectTransform;
        }

        public static RectTransform CreateSectionRibbon(Transform parent, BuyuArtCatalog catalog, string title, float width = 340f, float height = 52f)
        {
            var img = CreateImage(parent, $"Ribbon_{title}", catalog.LoadSprite(catalog.HasAsset(BuyuArtCatalog.V4RibbonSectionHeader) ? BuyuArtCatalog.V4RibbonSectionHeader : BuyuArtCatalog.V3TablePillJade));
            ApplySlicedHeightScale(img, height);
            img.rectTransform.sizeDelta = new Vector2(width, height);
            var lbl = CreateText(img.rectTransform, "Title", catalog.DisplayFont, title, 19, LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 12);
            lbl.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextShadow(lbl, 0.88f);
            lbl.rectTransform.anchorMin = new Vector2(0.16f, 0.14f);
            lbl.rectTransform.anchorMax = new Vector2(0.84f, 0.86f);
            lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;
            return img.rectTransform;
        }

        public static RectTransform CreateDetailPanel(Transform parent, BuyuArtCatalog catalog, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject("DetailPanel", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = catalog.LoadSprite(catalog.HasAsset(BuyuArtCatalog.V3DetailPanelIvory) ? BuyuArtCatalog.V3DetailPanelIvory : "ui/panels/panel-compact");
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.15f;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static RectTransform CreateSidebarTab(Transform parent, BuyuArtCatalog catalog, string iconId, string label, bool selected, Action onClick, float width = 236f, float height = 80f)
        {
            var go = new GameObject($"SidebarTab_{label}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            string assetId = selected && catalog.HasAsset(BuyuArtCatalog.V3SidebarTabSelected)
                ? BuyuArtCatalog.V3SidebarTabSelected
                : (catalog.HasAsset(BuyuArtCatalog.V3SidebarTabNormal) ? BuyuArtCatalog.V3SidebarTabNormal : (selected ? "ui/buttons/tab-selected" : "ui/buttons/tab-normal"));
            img.sprite = catalog.LoadSprite(assetId);
            ApplySlicedHeightScale(img, height);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.minWidth = width;
            le.preferredWidth = width;

            if (!string.IsNullOrEmpty(iconId) && catalog.HasAsset(iconId))
            {
                var ic = CreateImage(img.rectTransform, "TabIcon", catalog.LoadSprite(iconId));
                ic.preserveAspect = true;
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                ic.rectTransform.anchoredPosition = new Vector2(selected ? 52f : 44f, 0f);
                ic.rectTransform.sizeDelta = new Vector2(40f, 40f);
            }

            var lbl = CreateText(img.rectTransform, "TabLabel", catalog.DisplayFont, label, 22, selected ? LightCream : DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 15);
            if (selected) AddTextShadow(lbl, 0.85f);
            lbl.rectTransform.anchorMin = Vector2.zero;
            lbl.rectTransform.anchorMax = Vector2.one;
            lbl.rectTransform.offsetMin = new Vector2(string.IsNullOrEmpty(iconId) ? 26f : (selected ? 84f : 76f), 6f);
            lbl.rectTransform.offsetMax = new Vector2(-18f, -6f);

            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
            return img.rectTransform;
        }

        public static RectTransform CreateItemMedallion(Transform parent, BuyuArtCatalog catalog, string iconId, float size = 124f)
        {
            var ring = CreateImage(parent, "ItemMedallion", catalog.LoadSprite(catalog.HasAsset(BuyuArtCatalog.V3ItemMedallionGold) ? BuyuArtCatalog.V3ItemMedallionGold : "ui/panels/portrait-frame"));
            ring.preserveAspect = true;
            ring.rectTransform.sizeDelta = new Vector2(size, size);
            if (!string.IsNullOrEmpty(iconId) && catalog.HasAsset(iconId))
            {
                var ic = CreateImage(ring.rectTransform, "Icon", catalog.LoadSprite(iconId));
                ic.preserveAspect = true;
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                ic.rectTransform.anchoredPosition = Vector2.zero;
                ic.rectTransform.sizeDelta = new Vector2(size * 0.72f, size * 0.72f);
            }
            return ring.rectTransform;
        }

        public static RectTransform CreateHeroShowcaseBackdrop(Transform parent, BuyuArtCatalog catalog, string iconId, float haloSize, float itemSize)
        {
            var halo = CreateImage(parent, "HeroGlowHalo",
                catalog.LoadSprite(catalog.HasAsset(BuyuArtCatalog.V6HeroItemGlowHalo) ? BuyuArtCatalog.V6HeroItemGlowHalo : BuyuArtCatalog.V3ItemMedallionGold));
            halo.preserveAspect = true;
            halo.rectTransform.sizeDelta = new Vector2(haloSize, haloSize);

            if (!string.IsNullOrEmpty(iconId) && catalog.HasAsset(iconId))
            {
                var ic = CreateImage(halo.rectTransform, "HeroArt", catalog.LoadSprite(iconId));
                ic.preserveAspect = true;
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.54f);
                ic.rectTransform.anchoredPosition = Vector2.zero;
                ic.rectTransform.sizeDelta = new Vector2(itemSize, itemSize);
            }
            return halo.rectTransform;
        }

        public static Slider CreateJadeSlider(Transform parent, BuyuArtCatalog catalog, float initial01, Action<float> onChanged, out Text readoutLabel)
        {
            var rootGo = new GameObject("JadeSlider", typeof(RectTransform), typeof(Slider));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();

            // Thick emerald-gold slider track matching 24-settings.png (no razor-thin height squashing!)
            var bg = CreateImage(rootRt, "Track", catalog.LoadSprite("ui/hud/progress-track"));
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 2.0f;
            bg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            bg.rectTransform.anchorMax = new Vector2(0.84f, 0.5f);
            bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bg.rectTransform.sizeDelta = new Vector2(0f, 40f);

            var fillAreaGo = new GameObject("FillArea", typeof(RectTransform));
            fillAreaGo.transform.SetParent(bg.rectTransform, false);
            var fillAreaRt = fillAreaGo.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = new Vector2(12f, 9f);
            fillAreaRt.offsetMax = new Vector2(-12f, -9f);

            var fillImg = CreateImage(fillAreaRt, "Fill", catalog.LoadSprite("ui/hud/progress-fill"));
            fillImg.type = Image.Type.Sliced;
            StretchFull(fillImg.rectTransform);

            var handleAreaGo = new GameObject("HandleSlideArea", typeof(RectTransform));
            handleAreaGo.transform.SetParent(bg.rectTransform, false);
            var handleAreaRt = handleAreaGo.GetComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(20f, 0f);
            handleAreaRt.offsetMax = new Vector2(-20f, 0f);

            var handleImg = CreateImage(handleAreaRt, "TaijiHandle", catalog.LoadSprite("ui/additions/slider-thumb-normal"));
            handleImg.preserveAspect = true;
            handleImg.raycastTarget = true;
            handleImg.rectTransform.sizeDelta = new Vector2(46f, 46f);

            readoutLabel = CreateText(rootRt, "ValueReadout", catalog.DisplayFont, $"{Mathf.RoundToInt(initial01 * 100f)}", 24, DarkInk, TextAnchor.MiddleCenter);
            readoutLabel.rectTransform.anchorMin = new Vector2(0.86f, 0f);
            readoutLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            readoutLabel.rectTransform.offsetMin = readoutLabel.rectTransform.offsetMax = Vector2.zero;

            var slider = rootGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(initial01);
            slider.fillRect = fillImg.rectTransform;
            slider.handleRect = handleImg.rectTransform;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            var capReadout = readoutLabel;
            slider.onValueChanged.AddListener(v =>
            {
                if (capReadout != null) capReadout.text = $"{Mathf.RoundToInt(v * 100f)}";
                onChanged?.Invoke(v);
            });
            return slider;
        }

        public static void CreateEmptyState(Transform parent, BuyuArtCatalog catalog, string iconAssetId, string message)
        {
            var box = new GameObject("EmptyState", typeof(RectTransform));
            box.transform.SetParent(parent, false);
            var rt = box.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(520f, 220f);

            var icon = CreateImage(rt, "Icon", catalog.LoadSprite(iconAssetId));
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
            icon.rectTransform.sizeDelta = new Vector2(96f, 96f);

            var txt = CreateText(rt, "Msg", catalog.PrimaryFont, message, 24, DarkInk, TextAnchor.MiddleCenter);
            txt.rectTransform.anchorMin = txt.rectTransform.anchorMax = new Vector2(0.5f, 0.25f);
            txt.rectTransform.sizeDelta = new Vector2(480f, 64f);
        }

        /// <summary>27-rewards popup.</summary>
        public static void ShowRewardPopup(Transform root, BuyuArtCatalog catalog, string title, string rewardSummary)
        {
            RectTransform modal = null;
            modal = CreateModalWindow(root, catalog, title, false, () => { if (modal != null) UnityEngine.Object.Destroy(modal.gameObject); }, out var body);
            var icon = CreateImage(body, "Chest", catalog.LoadSprite("icons/chest"));
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.68f);
            icon.rectTransform.sizeDelta = new Vector2(128f, 128f);

            var txt = CreateText(body, "Summary", catalog.PrimaryFont, rewardSummary, 25, DarkInk, TextAnchor.MiddleCenter);
            txt.rectTransform.anchorMin = txt.rectTransform.anchorMax = new Vector2(0.5f, 0.36f);
            txt.rectTransform.sizeDelta = new Vector2(600f, 90f);

            var okBtn = CreateRegisteredButton(body, catalog, "primary", "收下奖励", new Vector2(0.5f, 0.14f), Vector2.zero,
                () => { if (modal != null) UnityEngine.Object.Destroy(modal.gameObject); }, 0.85f);
            if (okBtn != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(okBtn.gameObject);
        }

        /// <summary>29-dialogs confirmation / alert modal.</summary>
        public static RectTransform ShowConfirmDialog(Transform root, BuyuArtCatalog catalog, string title, string message,
            Action onConfirm, string confirmText = "确认", Action onCancel = null, string cancelText = "取消")
        {
            RectTransform modal = null;
            bool closed = false;
            void Finish(Action callback)
            {
                if (closed) return;
                closed = true;
                if (modal != null) UnityEngine.Object.Destroy(modal.gameObject);
                callback?.Invoke();
            }
            Action close = () => Finish(onCancel);
            modal = CreateModalWindow(root, catalog, title, false, close, out var body);

            var txt = CreateText(body, "Message", catalog.PrimaryFont, message, 24, DarkInk, TextAnchor.MiddleCenter);
            txt.rectTransform.anchorMin = txt.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
            txt.rectTransform.sizeDelta = new Vector2(600f, 160f);

            var cancelButton = CreateRegisteredButton(body, catalog, "secondary", cancelText,
                new Vector2(onConfirm == null ? 0.5f : 0.32f, 0.16f), Vector2.zero, close, 0.82f);
            var confirmBtn = onConfirm == null ? cancelButton : CreateRegisteredButton(body, catalog, "primary",
                confirmText, new Vector2(0.68f, 0.16f), Vector2.zero, () => Finish(onConfirm), 0.82f);
            if (confirmBtn != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(confirmBtn.gameObject);
            return modal;
        }

        public static Image CreateImage(Transform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        public static Text CreateText(
            Transform parent,
            string name,
            Font font,
            string text,
            int fontSize,
            Color color,
            TextAnchor align = TextAnchor.MiddleLeft,
            bool bestFit = false,
            int minBestFit = 11)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            // Commercial calligraphy weight: bold stroke on titles, buttons, headers & crisp high-contrast labels (R4 fix)
            if (fontSize >= 18 || color == LightCream || color == WarmGold)
                t.fontStyle = FontStyle.Bold;
            t.text = text;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Noto CJK fonts have ~1.45x vertical line-height metrics; VerticalWrapMode.Overflow prevents
            // Unity UGUI from silently truncating entire lines to empty strings inside compact HUD containers.
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (bestFit)
                ConfigureBestFit(t, minBestFit, fontSize);
            return t;
        }

        public static InputField CreateInputField(
            Transform parent,
            BuyuArtCatalog catalog,
            string placeholder,
            string initialValue,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            InputField.ContentType contentType = InputField.ContentType.Standard)
        {
            var go = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.sprite = catalog.LoadSprite(catalog.HasAsset(BuyuArtCatalog.V3RowCleanIvory) ? BuyuArtCatalog.V3RowCleanIvory : "ui/hud/resource-capsule");
            ApplySlicedHeightScale(bg, size.y);
            bg.color = Color.white;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var ph = CreateText(rt, "Placeholder", catalog.PrimaryFont, placeholder, 19, new Color(0.32f, 0.44f, 0.42f, 0.72f), TextAnchor.MiddleLeft);
            ph.rectTransform.anchorMin = Vector2.zero;
            ph.rectTransform.anchorMax = Vector2.one;
            ph.rectTransform.offsetMin = new Vector2(36f, 4f);
            ph.rectTransform.offsetMax = new Vector2(-36f, -4f);

            var txt = CreateText(rt, "Text", catalog.PrimaryFont, initialValue ?? string.Empty, 20, DarkInk, TextAnchor.MiddleLeft);
            txt.supportRichText = false;
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(36f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-36f, -4f);

            var input = go.GetComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = txt;
            input.placeholder = ph;
            input.contentType = contentType;
            input.text = initialValue ?? string.Empty;
            return input;
        }

        public static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Captures previous EventSystem selection when a modal opens and restores it on close.</summary>
    public sealed class BuyuModalFocusGuard : MonoBehaviour
    {
        private GameObject _previousSelected;

        public void CapturePreviousSelection()
        {
            if (EventSystem.current != null)
                _previousSelected = EventSystem.current.currentSelectedGameObject;
        }

        private void OnDestroy()
        {
            if (_previousSelected != null && _previousSelected.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_previousSelected);
        }
    }
}
