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
}
