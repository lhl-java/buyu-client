using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BuyuClient.UI
{
    /// <summary>
    /// Runtime SDF TextMeshPro bridge backed by the bundled commercial CJK Font
    /// (LXGWWenKaiLite). Upgrades high-frequency combat floating popups and numeric
    /// HUD counters to crisp SDF rendering with zero dynamic bestFit re-rasterization.
    /// </summary>
    public static class BuyuTmpFontBridge
    {
        private static readonly Dictionary<Font, TMP_FontAsset> Cache = new();

        public static TMP_FontAsset GetOrCreateSdfFont(Font sourceFont)
        {
            if (sourceFont == null) return null;
            if (Cache.TryGetValue(sourceFont, out var existing) && existing != null)
                return existing;
            try
            {
                var sdf = TMP_FontAsset.CreateFontAsset(sourceFont);
                if (sdf != null)
                {
                    sdf.name = sourceFont.name + "_RuntimeSDF";
                    Cache[sourceFont] = sdf;
                    return sdf;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BuyuTmpFontBridge] Dynamic TMP_FontAsset creation fell back cleanly: {ex.Message}");
            }
            return null;
        }

        public static TextMeshProUGUI CreatePopupLabel(Transform parent, Font sourceFont, string text, int fontSize, Color color, Vector2 pos, Vector2 size)
        {
            var sdf = GetOrCreateSdfFont(sourceFont);
            if (sdf == null) return null;

            var go = new GameObject("PopupTMP", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = sdf;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = false; // Zero dynamic bestFit layout thrash!
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            tmp.color = color;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(18, 28, 30, 225);

            var rt = tmp.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return tmp;
        }
    }
}
