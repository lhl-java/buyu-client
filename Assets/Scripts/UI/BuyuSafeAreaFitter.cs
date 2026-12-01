using BuyuClient.Platform;
using UnityEngine;

namespace BuyuClient.UI
{
    /// <summary>
    /// Fits HUD containers inside Screen.safeArea across all runtime bases:
    ///   - Mobile: iOS notch / Dynamic Island, Android punch-hole & foldable screens
    ///   - Desktop: 16:9 & 16:10 (Steam Deck) widescreen safe margins
    ///   - WebGL / Mini-Games: reserves top-right clearance for WeChat/Douyin/Kuaishou/QQ capsule menu
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class BuyuSafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private float weChatExtraRightNormalized = 0.045f;
        public float WeChatExtraRightNormalized => weChatExtraRightNormalized;

        private RectTransform _rect;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea ||
                Screen.width != _lastScreenSize.x ||
                Screen.height != _lastScreenSize.y)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            _lastSafeArea = Screen.safeArea;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 min = _lastSafeArea.position;
            Vector2 max = _lastSafeArea.position + _lastSafeArea.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            float extraRight = PlatformServiceRegistry.Active.GetSafeAreaRightInsetNormalized();
            if (extraRight > 0f)
                max.x = Mathf.Min(max.x, 1f - Mathf.Max(extraRight, weChatExtraRightNormalized));

            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
