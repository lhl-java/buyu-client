using UnityEngine;

namespace BuyuClient.UI
{
    /// <summary>
    /// Fits HUD containers inside Screen.safeArea for iOS notch / Dynamic Island,
    /// Android punch-hole cutouts, and reserves extra top-right clearance on
    /// WeChat Mini-Game / WebGL for the floating mini-game capsule button.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class BuyuSafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private float weChatExtraRightNormalized = 0.04f;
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

#if UNITY_WEBGL && !UNITY_EDITOR
            // Reserve space on the right edge for WeChat Mini-Game capsule menu in landscape mode.
            max.x = Mathf.Min(max.x, 1f - weChatExtraRightNormalized);
#endif
            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
