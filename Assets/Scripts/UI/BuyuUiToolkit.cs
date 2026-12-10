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
            dimImg.color = new Color(0.02f, 0.06f, 0.08f, 0.72f);
            StretchFull(dimImg.rectTransform);
            var dimBtn = dimGo.GetComponent<Button>();
            dimBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            dimBtn.onClick.AddListener(() => onClose?.Invoke());

            var winGo = new GameObject("WindowPanel", typeof(RectTransform), typeof(Image));
            winGo.transform.SetParent(dimGo.transform, false);
            var winImg = winGo.GetComponent<Image>();
            var winRt = winImg.rectTransform;
            winRt.anchorMin = winRt.anchorMax = new Vector2(0.5f, 0.5f);

            if (large && catalog.HasAsset(BuyuArtCatalog.ModalWindowShell1680))
            {
                // 1:1 integer-pixel commercial Daoist Q-style modal shell (scale = 1.000) with integrated close X & jade title plaque
                var ml = BuyuTableHudV2Layout.Load().modalWindowShell;
                winImg.sprite = catalog.LoadSprite(BuyuArtCatalog.ModalWindowShell1680);
                winImg.type = Image.Type.Simple;
                winImg.preserveAspect = false;
                winRt.sizeDelta = new Vector2(ml.size[0], ml.size[1]);

                var titleLbl = CreateText(winRt, "TitleText", catalog.DisplayFont, title, 25, LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 16);
                // Keep title centered inside the 68px emerald plaque; 25px fits up to 16 CJK chars on one crisp line
                PlaceTopLeftRect(titleLbl.rectTransform, new[]
                {
                    ml.titlePlaqueRect[0] + 10,
                    ml.titlePlaqueRect[1] + 8,
                    ml.titlePlaqueRect[2] - 20,
                    ml.titlePlaqueRect[3] - 16,
                });
                AddTextShadow(titleLbl, 0.88f);

                // Invisible transparent hit button directly over the baked crimson-gold X medallion (no duplicate X icon!)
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

        public static RectTransform CreateListRow(Transform listContent, BuyuArtCatalog catalog, float height = 96f)
        {
            var rowGo = new GameObject("ListRow", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            rowGo.transform.SetParent(listContent, false);
            var img = rowGo.GetComponent<Image>();
            img.sprite = catalog.LoadSprite("ui/panels/list-row");
            ApplySlicedHeightScale(img, height);
            img.raycastTarget = false;
            var le = rowGo.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            return img.rectTransform;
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
        public static void ShowConfirmDialog(Transform root, BuyuArtCatalog catalog, string title, string message, Action onConfirm, string confirmText = "确认")
        {
            RectTransform modal = null;
            Action close = () => { if (modal != null) UnityEngine.Object.Destroy(modal.gameObject); };
            modal = CreateModalWindow(root, catalog, title, false, close, out var body);

            var txt = CreateText(body, "Message", catalog.PrimaryFont, message, 24, DarkInk, TextAnchor.MiddleCenter);
            txt.rectTransform.anchorMin = txt.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
            txt.rectTransform.sizeDelta = new Vector2(600f, 160f);

            CreateRegisteredButton(body, catalog, "secondary", "取消", new Vector2(0.32f, 0.16f), Vector2.zero, close, 0.82f);
            var confirmBtn = CreateRegisteredButton(body, catalog, "primary", confirmText, new Vector2(0.68f, 0.16f), Vector2.zero, () =>
            {
                close();
                onConfirm?.Invoke();
            }, 0.82f);
            if (confirmBtn != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(confirmBtn.gameObject);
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
            bg.sprite = catalog.LoadSprite("ui/hud/resource-capsule");
            ApplySlicedHeightScale(bg, size.y);
            bg.color = new Color(0.98f, 0.99f, 0.96f, 0.98f);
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
