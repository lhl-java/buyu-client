using System;
using System.Collections.Generic;
using Buyu;
using BuyuClient.Art;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.UI
{
    /// <summary>
    /// Shared production UI builder backed strictly by buyu-image's accepted
    /// nine-slice panels, registered 8-family controls, icons, and Noto CJK font.
    /// Implements shared dialogs (27-rewards, 29-dialogs, 30-empty-states).
    /// </summary>
    public static class BuyuUiToolkit
    {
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
            var dimImg = dimGo.GetComponent<Image>();
            dimImg.color = new Color(0.02f, 0.06f, 0.08f, 0.72f);
            StretchFull(dimImg.rectTransform);
            dimGo.GetComponent<Button>().onClick.AddListener(() => onClose?.Invoke());

            var winGo = new GameObject("WindowPanel", typeof(RectTransform), typeof(Image));
            winGo.transform.SetParent(dimGo.transform, false);
            var winImg = winGo.GetComponent<Image>();
            // Use the dedicated 9-sliced runtime modal frame (panel-runtime) so corners never stretch or double-stack title plaques
            winImg.sprite = catalog.LoadSprite("ui/runtime-panel/panel-runtime");
            winImg.type = Image.Type.Sliced;
            winImg.pixelsPerUnitMultiplier = large ? 1.15f : 1.45f;
            var winRt = winImg.rectTransform;
            winRt.anchorMin = winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.sizeDelta = large ? new Vector2(1260f, 780f) : new Vector2(780f, 520f);

            // Ornate Daoist jade title plaque at natural 520:150 aspect ratio
            var plaque = CreateImage(winRt, "TitlePlaque", catalog.LoadSprite("ui/panels/title-plaque"));
            plaque.rectTransform.anchorMin = plaque.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            plaque.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            plaque.rectTransform.sizeDelta = large ? new Vector2(520f, 134f) : new Vector2(400f, 110f);

            var titleLbl = CreateText(plaque.rectTransform, "TitleText", catalog.DisplayFont, title, 25, LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 15);
            titleLbl.rectTransform.anchorMin = new Vector2(0.16f, 0.16f);
            titleLbl.rectTransform.anchorMax = new Vector2(0.84f, 0.66f);
            titleLbl.rectTransform.offsetMin = titleLbl.rectTransform.offsetMax = Vector2.zero;
            AddTextShadow(titleLbl, 0.85f);

            // Registered close button
            CreateRegisteredButton(winRt, catalog, "close", string.Empty, new Vector2(1f, 1f), new Vector2(-28f, -28f), onClose);

            var bodyGo = new GameObject("ContentArea", typeof(RectTransform));
            bodyGo.transform.SetParent(winRt, false);
            contentArea = bodyGo.GetComponent<RectTransform>();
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

            CreateRegisteredButton(body, catalog, "primary", "收下奖励", new Vector2(0.5f, 0.14f), Vector2.zero,
                () => { if (modal != null) UnityEngine.Object.Destroy(modal.gameObject); }, 0.85f);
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
            CreateRegisteredButton(body, catalog, "primary", confirmText, new Vector2(0.68f, 0.16f), Vector2.zero, () =>
            {
                close();
                onConfirm?.Invoke();
            }, 0.82f);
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
}
