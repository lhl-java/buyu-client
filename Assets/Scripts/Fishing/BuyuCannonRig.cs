using System;
using Buyu;
using BuyuClient.Art;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.Fishing
{
    /// <summary>
    /// One of the 4 multiplayer cannon seats around the fishing table:
    ///   Seat 0: bottom-left   (faces up)
    ///   Seat 1: bottom-right  (faces up)
    ///   Seat 2: top-left      (faces down)
    ///   Seat 3: top-right     (faces down)
    /// Uses buyu-image's exact barrel pivot and registered muzzle child transform.
    /// </summary>
    public sealed class BuyuCannonRig : MonoBehaviour
    {
        public uint SeatIndex { get; private set; }
        public bool IsTopSeat => SeatIndex >= 2;
        public bool IsOccupied { get; private set; }
        public bool IsLocalSeat { get; private set; }
        public uint CannonId { get; private set; } = 1;
        public ulong PlayerId { get; private set; }
        public RectTransform MuzzleTransform => _muzzle;
        public RectTransform RootRect => _root;

        private BuyuArtCatalog _catalog;
        private RectTransform _root;
        private Image _seatBadgeBg;
        private Image _portraitImage;
        private Text _nameLabel;
        private Text _coinLabel;
        private Text _betLabel;
        private Text _emptyHintLabel;
        private Image _cannonBase;
        private Image _cannonBarrel;
        private RectTransform _muzzle;
        private Image _guardShieldOverlay;
        private GameObject _occupiedGroup;

        private ulong _guardUntilMs;
        private float _aimAngleDeg;

        public void Initialize(BuyuArtCatalog catalog, uint seatIndex, Vector2 anchor)
        {
            _catalog = catalog;
            SeatIndex = seatIndex;

            _root = GetComponent<RectTransform>();
            _root.anchorMin = _root.anchorMax = anchor;
            _root.pivot = new Vector2(0.5f, 0.5f);
            _root.anchoredPosition = Vector2.zero;
            _root.sizeDelta = new Vector2(360f, 180f);

            // Empty slot hint (temporary programmatic text until Codex delivers seat-empty-pad art)
            var emptyGo = new GameObject("EmptySeatHint", typeof(RectTransform), typeof(Image));
            emptyGo.transform.SetParent(_root, false);
            var emptyBg = emptyGo.GetComponent<Image>();
            emptyBg.sprite = catalog.LoadSprite("ui/panels/tooltip-panel");
            emptyBg.type = Image.Type.Sliced;
            emptyBg.color = new Color(1f, 1f, 1f, 0.65f);
            emptyBg.raycastTarget = false;
            var emptyRt = emptyBg.rectTransform;
            emptyRt.anchorMin = emptyRt.anchorMax = new Vector2(0.5f, 0.5f);
            emptyRt.sizeDelta = new Vector2(220f, 70f);

            var emptyTextGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            emptyTextGo.transform.SetParent(emptyRt, false);
            _emptyHintLabel = emptyTextGo.GetComponent<Text>();
            _emptyHintLabel.font = catalog.PrimaryFont;
            _emptyHintLabel.fontSize = 20;
            _emptyHintLabel.alignment = TextAnchor.MiddleCenter;
            _emptyHintLabel.color = new Color(0.95f, 0.90f, 0.72f, 0.9f);
            _emptyHintLabel.raycastTarget = false;
            _emptyHintLabel.text = $"座位 {seatIndex + 1} · 虚位以待";
            StretchFull(_emptyHintLabel.rectTransform);

            // Occupied seat container
            _occupiedGroup = new GameObject("OccupiedSeat", typeof(RectTransform));
            _occupiedGroup.transform.SetParent(_root, false);
            StretchFull(_occupiedGroup.GetComponent<RectTransform>());

            // Cannon base + rotating barrel (rotated 180 for top seats)
            var turretPivot = new GameObject("TurretPivot", typeof(RectTransform));
            turretPivot.transform.SetParent(_occupiedGroup.transform, false);
            var turretRt = turretPivot.GetComponent<RectTransform>();
            turretRt.anchorMin = turretRt.anchorMax = new Vector2(0.5f, IsTopSeat ? 0.62f : 0.38f);
            turretRt.anchoredPosition = Vector2.zero;
            turretRt.sizeDelta = Vector2.zero;

            _cannonBase = CreateImage(turretRt, "CannonBase", new Vector2(0.5f, 0.5f));
            _cannonBarrel = CreateImage(turretRt, "CannonBarrel", new Vector2(0.5f, 0.5f));

            var muzzleGo = new GameObject("RegisteredMuzzle", typeof(RectTransform));
            _muzzle = muzzleGo.GetComponent<RectTransform>();
            _muzzle.SetParent(_cannonBarrel.transform, false);
            _muzzle.anchoredPosition = Vector2.zero;
            _muzzle.sizeDelta = Vector2.zero;

            // Persistent guard shield overlay (fx-guard peak frame 6 per skill-art-bindings.json)
            _guardShieldOverlay = CreateImage(turretRt, "GuardShieldOverlay", new Vector2(0.5f, 0.5f));
            var shieldFrame = catalog.GetGuardActiveShieldFrame();
            _guardShieldOverlay.sprite = BuyuArtLoader.LoadSprite(shieldFrame);
            _guardShieldOverlay.rectTransform.pivot = new Vector2(shieldFrame.pivotX, 1f - shieldFrame.pivotY);
            _guardShieldOverlay.rectTransform.sizeDelta = new Vector2(shieldFrame.displayWidth, shieldFrame.displayHeight) * 0.75f;
            _guardShieldOverlay.gameObject.SetActive(false);

            // Player nameplate & coin capsule beside the cannon
            float sideSign = (seatIndex % 2 == 0) ? -1f : 1f;
            var plateGo = new GameObject("SeatPlate", typeof(RectTransform), typeof(Image));
            plateGo.transform.SetParent(_occupiedGroup.transform, false);
            _seatBadgeBg = plateGo.GetComponent<Image>();
            _seatBadgeBg.sprite = catalog.LoadSprite("ui/hud/resource-capsule");
            _seatBadgeBg.type = Image.Type.Sliced;
            _seatBadgeBg.raycastTarget = false;
            var plateRt = _seatBadgeBg.rectTransform;
            plateRt.anchorMin = plateRt.anchorMax = new Vector2(0.5f, IsTopSeat ? 0.72f : 0.28f);
            plateRt.anchoredPosition = new Vector2(sideSign * 170f, 0f);
            plateRt.sizeDelta = new Vector2(215f, 76f);

            var portraitFrame = CreateImage(plateRt, "PortraitFrame", new Vector2(0f, 0.5f));
            portraitFrame.sprite = catalog.LoadSprite("ui/panels/portrait-frame");
            portraitFrame.rectTransform.anchoredPosition = new Vector2(34f, 0f);
            portraitFrame.rectTransform.sizeDelta = new Vector2(60f, 60f);

            _portraitImage = CreateImage(portraitFrame.rectTransform, "Portrait", new Vector2(0.5f, 0.5f));
            _portraitImage.rectTransform.sizeDelta = new Vector2(46f, 46f);

            _nameLabel = CreateText(plateRt, "Name", catalog.PrimaryFont, 17, new Vector2(68f, 16f), new Vector2(140f, 24f));
            _coinLabel = CreateText(plateRt, "Coins", catalog.PrimaryFont, 18, new Vector2(68f, -14f), new Vector2(140f, 24f));
            _coinLabel.color = new Color(1f, 0.89f, 0.45f);

            // Bet tag below/above cannon base
            _betLabel = CreateText(turretRt, "BetTag", catalog.PrimaryFont, 19, new Vector2(0f, IsTopSeat ? 54f : -54f), new Vector2(120f, 28f));
            _betLabel.alignment = TextAnchor.MiddleCenter;
            _betLabel.color = new Color(1f, 0.94f, 0.65f);

            ApplyCannonArt(1);
            SetVacant();
        }

        public void SetVacant()
        {
            IsOccupied = false;
            IsLocalSeat = false;
            PlayerId = 0;
            _occupiedGroup.SetActive(false);
            _emptyHintLabel.transform.parent.gameObject.SetActive(true);
        }

        public void ApplySeatState(
            ulong playerId,
            string displayName,
            uint portraitIndex,
            uint cannonId,
            uint cannonBet,
            long coins,
            float aimAngleDeg,
            bool isLocal,
            bool online,
            ulong guardUntilMs)
        {
            IsOccupied = true;
            IsLocalSeat = isLocal;
            PlayerId = playerId;
            _guardUntilMs = guardUntilMs;
            _occupiedGroup.SetActive(true);
            _emptyHintLabel.transform.parent.gameObject.SetActive(false);

            if (CannonId != cannonId || _cannonBarrel.sprite == null)
                ApplyCannonArt(cannonId);

            _portraitImage.sprite = _catalog.LoadSprite(_catalog.GetPortraitId(portraitIndex));
            string tag = isLocal ? "[我] " : (!online ? "[断线] " : string.Empty);
            _nameLabel.text = tag + (string.IsNullOrEmpty(displayName) ? $"渔仙{playerId % 1000}" : displayName);
            _nameLabel.color = isLocal ? new Color(0.55f, 1f, 0.82f) : Color.white;
            _coinLabel.text = coins.ToString("N0");
            _betLabel.text = $"{cannonBet} 倍";
            _seatBadgeBg.color = isLocal ? new Color(1f, 0.97f, 0.85f, 1f) : new Color(0.88f, 0.94f, 0.96f, 0.92f);

            SetAimAngle(aimAngleDeg);
        }

        public void SetAimAngle(float worldAngleDeg)
        {
            _aimAngleDeg = worldAngleDeg;
            // Registered cannon barrel artwork points straight UP (90 deg).
            _cannonBarrel.rectTransform.localRotation = Quaternion.Euler(0f, 0f, worldAngleDeg - 90f);
        }

        public Vector2 GetTurretStagePosition(RectTransform stage)
        {
            return (Vector2)stage.InverseTransformPoint(_cannonBarrel.rectTransform.position);
        }

        public Vector2 GetMuzzleStagePosition(RectTransform stage)
        {
            return (Vector2)stage.InverseTransformPoint(_muzzle.position);
        }

        public void TickVisual(ulong serverNowMs)
        {
            if (!IsOccupied) return;
            bool guardActive = _guardUntilMs > serverNowMs;
            if (_guardShieldOverlay.gameObject.activeSelf != guardActive)
                _guardShieldOverlay.gameObject.SetActive(guardActive);
            if (guardActive)
            {
                // Pulse between 0.8 and 1.0 over 1200ms per skill-art-bindings.json
                float pulse = 0.9f + 0.1f * Mathf.Sin(Time.unscaledTime * (Mathf.PI * 2f / 1.2f));
                _guardShieldOverlay.color = new Color(1f, 1f, 1f, pulse);
            }
        }

        private void ApplyCannonArt(uint cannonId)
        {
            CannonId = Math.Max(1u, cannonId);
            var cannon = _catalog.GetCannonByIndex(CannonId);
            var baseAsset = _catalog.GetAsset(cannon.baseAssetId);
            var barrelAsset = _catalog.GetAsset(cannon.barrelAssetId);

            const float scale = 0.72f;
            _cannonBase.sprite = BuyuArtLoader.LoadSprite(baseAsset);
            _cannonBase.rectTransform.pivot = new Vector2(baseAsset.pivotX, 1f - baseAsset.pivotY);
            _cannonBase.rectTransform.sizeDelta = new Vector2(baseAsset.displayWidth, baseAsset.displayHeight) * scale;
            _cannonBase.rectTransform.localRotation = IsTopSeat ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;

            _cannonBarrel.sprite = BuyuArtLoader.LoadSprite(barrelAsset);
            _cannonBarrel.rectTransform.pivot = new Vector2(barrelAsset.pivotX, 1f - barrelAsset.pivotY);
            _cannonBarrel.rectTransform.sizeDelta = new Vector2(barrelAsset.displayWidth, barrelAsset.displayHeight) * scale;

            if (cannon.muzzle != null && cannon.muzzle.Length == 2)
                _muzzle.anchorMin = _muzzle.anchorMax = new Vector2(cannon.muzzle[0], 1f - cannon.muzzle[1]);
        }

        private static Image CreateImage(Transform parent, string name, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.useSpriteMesh = false;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = anchor;
            img.rectTransform.anchoredPosition = Vector2.zero;
            return img;
        }

        private static Text CreateText(Transform parent, string name, Font font, int size, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.color = Color.white;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = txt.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            return txt;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
