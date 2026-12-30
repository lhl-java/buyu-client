using System;
using System.Collections.Generic;
using Buyu;
using BuyuClient.Animation;
using BuyuClient.Art;
using BuyuClient.Theme;
using BuyuClient.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.Fishing
{
    /// <summary>
    /// One of the 4 multiplayer cannon seats around the fishing table wired to
    /// multiplayer-v1 art:
    ///   - seat-empty-pedestal + invite-friend-to-table clickable button
    ///   - seat-self-halo + seat-self-badge for local player
    ///   - host-leader badge (seat 0) & teammate-disconnected badge (offline)
    ///   - fx-muzzle-flash spawned at registered muzzle transform on every shot
    /// </summary>
    public sealed class BuyuCannonRig : MonoBehaviour
    {
        public uint SeatIndex { get; private set; }
        public bool IsTopSeat => SeatIndex >= 2;
        public bool IsOccupied { get; private set; }
        public bool IsLocalSeat { get; private set; }
        public uint CannonId { get; private set; } = 1;
        public uint CannonBet { get; private set; } = 1;
        public ulong PlayerId { get; private set; }
        public RectTransform MuzzleTransform => _muzzle;
        public RectTransform RootRect => _root;

        private BuyuArtCatalog _catalog;
        private RectTransform _root;
        private GameObject _emptyPedestalRoot;
        private GameObject _occupiedGroup;
        private Image _selfHalo;
        private GameObject _selfBadgeRoot;
        private Image _seatBadgeBg;
        private Image _portraitFrameImage;
        private Image _portraitImage;
        private Image _abilityBadge;
        private Image _raceCrownBadge;
        private Image _swordReadyBadge;
        private Image _disconnectedBadge;
        private Image _hostLeaderBadge;
        private Text _nameLabel;
        private Text _coinLabel;
        private Text _betLabel;
        private Image _cannonBase;
        private Image _cannonBarrel;
        private RectTransform _muzzle;
        private Image _guardShieldOverlay;
        private BuyuSkeletalCharacterRig _companionRig;
        private string _companionPetCosmeticId = "cos_pet_default_xuangui";

        private ulong _guardUntilMs;
        private float _aimAngleDeg;
        private float _recoilTimer;
        private const float RecoilDuration = 0.11f;
        private readonly Stack<BuyuClipPlayer> _muzzlePool = new();
        private readonly Stack<BuyuClipPlayer> _reboundPool = new();

        public void Initialize(BuyuArtCatalog catalog, uint seatIndex, Vector2 anchor, Action onInviteFriendClick = null)
        {
            _catalog = catalog;
            SeatIndex = seatIndex;

            _root = GetComponent<RectTransform>();
            _root.anchorMin = _root.anchorMax = anchor;
            _root.pivot = new Vector2(0.5f, 0.5f);
            _root.anchoredPosition = Vector2.zero;
            _root.sizeDelta = new Vector2(360f, 180f);

            // 12. Real seat-empty-pedestal + 15. invite-friend-to-table clickable button
            var pedestalAsset = catalog.GetAsset(BuyuArtCatalog.SeatEmptyPedestal);
            _emptyPedestalRoot = new GameObject("EmptySeatPedestal", typeof(RectTransform), typeof(Image), typeof(Button));
            _emptyPedestalRoot.transform.SetParent(_root, false);
            var pedImg = _emptyPedestalRoot.GetComponent<Image>();
            pedImg.sprite = BuyuArtLoader.LoadSprite(pedestalAsset);
            var pedRt = pedImg.rectTransform;
            pedRt.anchorMin = pedRt.anchorMax = new Vector2(0.5f, 0.5f);
            pedRt.sizeDelta = new Vector2(pedestalAsset.displayWidth * 0.72f, pedestalAsset.displayHeight * 0.72f);
            _emptyPedestalRoot.GetComponent<Button>().onClick.AddListener(() => onInviteFriendClick?.Invoke());

            var inviteIcon = CreateImage(pedRt, "InviteIcon", new Vector2(0.24f, 0.52f));
            inviteIcon.sprite = catalog.LoadSprite(BuyuArtCatalog.IconInviteFriend);
            inviteIcon.preserveAspect = true;
            inviteIcon.rectTransform.sizeDelta = new Vector2(34f, 34f);

            var emptyLbl = BuyuUiToolkit.CreateText(pedRt, "EmptyText", catalog.DisplayFont, $"邀请道友 (座{seatIndex + 1})", 16, BuyuUiToolkit.LightCream, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 11);
            BuyuUiToolkit.AddTextShadow(emptyLbl, 0.85f);
            emptyLbl.rectTransform.anchorMin = new Vector2(0.32f, 0.24f);
            emptyLbl.rectTransform.anchorMax = new Vector2(0.88f, 0.80f);
            emptyLbl.rectTransform.offsetMin = emptyLbl.rectTransform.offsetMax = Vector2.zero;

            // Occupied seat container
            _occupiedGroup = new GameObject("OccupiedSeat", typeof(RectTransform));
            _occupiedGroup.transform.SetParent(_root, false);
            StretchFull(_occupiedGroup.GetComponent<RectTransform>());

            var turretPivot = new GameObject("TurretPivot", typeof(RectTransform));
            turretPivot.transform.SetParent(_occupiedGroup.transform, false);
            var turretRt = turretPivot.GetComponent<RectTransform>();
            turretRt.anchorMin = turretRt.anchorMax = new Vector2(0.5f, IsTopSeat ? 0.58f : 0.42f);
            turretRt.anchoredPosition = Vector2.zero;
            turretRt.sizeDelta = Vector2.zero;

            // 11. Local player seat-self-halo underneath cannon base
            var haloAsset = catalog.GetAsset(BuyuArtCatalog.SeatSelfHalo);
            _selfHalo = CreateImage(turretRt, "SelfSeatHalo", new Vector2(0.5f, 0.5f));
            _selfHalo.sprite = BuyuArtLoader.LoadSprite(haloAsset);
            _selfHalo.rectTransform.sizeDelta = new Vector2(haloAsset.displayWidth * 0.72f, haloAsset.displayHeight * 0.72f);
            _selfHalo.gameObject.SetActive(false);

            _cannonBase = CreateImage(turretRt, "CannonBase", new Vector2(0.5f, 0.5f));
            _cannonBarrel = CreateImage(turretRt, "CannonBarrel", new Vector2(0.5f, 0.5f));

            var muzzleGo = new GameObject("RegisteredMuzzle", typeof(RectTransform));
            _muzzle = muzzleGo.GetComponent<RectTransform>();
            _muzzle.SetParent(_cannonBarrel.transform, false);
            _muzzle.anchoredPosition = Vector2.zero;
            _muzzle.sizeDelta = Vector2.zero;

            // Persistent guard shield overlay (fx-guard peak frame 6)
            _guardShieldOverlay = CreateImage(turretRt, "GuardShieldOverlay", new Vector2(0.5f, 0.5f));
            var shieldFrame = catalog.GetGuardActiveShieldFrame();
            _guardShieldOverlay.sprite = BuyuArtLoader.LoadSprite(shieldFrame);
            _guardShieldOverlay.rectTransform.pivot = new Vector2(shieldFrame.pivotX, 1f - shieldFrame.pivotY);
            _guardShieldOverlay.rectTransform.sizeDelta = new Vector2(shieldFrame.displayWidth, shieldFrame.displayHeight) * 0.72f;
            _guardShieldOverlay.gameObject.SetActive(false);

            // 11. seat-self-badge ("我") sleek v3 jade pill
            var selfBadgeAsset = catalog.HasAsset(BuyuArtCatalog.V3TablePillJade)
                ? catalog.GetAsset(BuyuArtCatalog.V3TablePillJade)
                : catalog.GetAsset(BuyuArtCatalog.SeatSelfBadge);
            _selfBadgeRoot = new GameObject("SelfBadge", typeof(RectTransform), typeof(Image));
            _selfBadgeRoot.transform.SetParent(turretRt, false);
            var sbImg = _selfBadgeRoot.GetComponent<Image>();
            sbImg.sprite = BuyuArtLoader.LoadSprite(selfBadgeAsset);
            BuyuUiToolkit.ApplySlicedHeightScale(sbImg, 26f);
            sbImg.raycastTarget = false;
            var sbRt = sbImg.rectTransform;
            sbRt.anchorMin = sbRt.anchorMax = new Vector2(0.5f, 0.5f);
            sbRt.anchoredPosition = new Vector2(0f, IsTopSeat ? -64f : 70f);
            sbRt.sizeDelta = new Vector2(78f, 26f);
            var sbLbl = BuyuUiToolkit.CreateText(sbRt, "Label", catalog.DisplayFont, "本机", 14, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 10);
            BuyuUiToolkit.AddTextShadow(sbLbl, 0.85f);
            StretchFull(sbLbl.rectTransform);
            _selfBadgeRoot.SetActive(false);

            // Homologous v3 sculpted ivory-gold seat nameplate beside cannon (zero chunky stretched resource-capsule!)
            float sideSign = (seatIndex % 2 == 0) ? -1f : 1f;
            var plateGo = new GameObject("SeatPlate", typeof(RectTransform), typeof(Image));
            plateGo.transform.SetParent(_occupiedGroup.transform, false);
            _seatBadgeBg = plateGo.GetComponent<Image>();
            bool hasV3Plate = catalog.HasAsset(BuyuArtCatalog.V3SeatPlateIvory);
            _seatBadgeBg.sprite = catalog.LoadSprite(hasV3Plate ? BuyuArtCatalog.V3SeatPlateIvory : "ui/hud/resource-capsule");
            if (!hasV3Plate)
                BuyuUiToolkit.ApplySlicedHeightScale(_seatBadgeBg, 72f);
            else
                _seatBadgeBg.type = Image.Type.Simple;
            _seatBadgeBg.raycastTarget = false;
            var plateRt = _seatBadgeBg.rectTransform;
            plateRt.anchorMin = plateRt.anchorMax = new Vector2(0.5f, IsTopSeat ? 0.62f : 0.38f);
            plateRt.anchoredPosition = new Vector2(sideSign * 212f, 0f);
            plateRt.sizeDelta = new Vector2(280f, 72f);

            _portraitFrameImage = CreateImage(plateRt, "PortraitFrame", new Vector2(0f, 0.5f));
            _portraitFrameImage.sprite = catalog.LoadSprite("ui/panels/portrait-frame");
            _portraitFrameImage.preserveAspect = true;
            _portraitFrameImage.rectTransform.anchoredPosition = new Vector2(36f, -5f);
            _portraitFrameImage.rectTransform.sizeDelta = new Vector2(54f, 54f);

            _portraitImage = CreateImage(_portraitFrameImage.rectTransform, "Portrait", new Vector2(0.5f, 0.5f));
            _portraitImage.preserveAspect = true;
            _portraitImage.rectTransform.sizeDelta = new Vector2(46f, 46f);

            // 15. Teammate disconnected & host-leader badges
            _disconnectedBadge = CreateImage(_portraitFrameImage.rectTransform, "DisconnectedBadge", new Vector2(1f, 0f));
            _disconnectedBadge.sprite = catalog.LoadSprite(BuyuArtCatalog.IconDisconnected);
            _disconnectedBadge.rectTransform.sizeDelta = new Vector2(26f, 26f);
            _disconnectedBadge.gameObject.SetActive(false);

            _hostLeaderBadge = CreateImage(_portraitFrameImage.rectTransform, "HostLeaderBadge", new Vector2(0f, 1f));
            _hostLeaderBadge.sprite = catalog.LoadSprite(BuyuArtCatalog.IconHostLeader);
            _hostLeaderBadge.rectTransform.sizeDelta = new Vector2(28f, 28f);
            _hostLeaderBadge.gameObject.SetActive(false);

            // Multiplayer-v3: 60s Fishing Race #1 Leader Crown (256x256, displaySize 56x56, avatarAttachPoint [128, 183])
            _raceCrownBadge = CreateImage(_portraitFrameImage.rectTransform, "FishingRaceCrown", new Vector2(0.5f, 1f));
            _raceCrownBadge.sprite = catalog.LoadSprite(BuyuArtCatalog.RaceCrown);
            _raceCrownBadge.preserveAspect = true;
            _raceCrownBadge.rectTransform.pivot = new Vector2(0.5f, 1f - 183f / 256f);
            _raceCrownBadge.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            _raceCrownBadge.rectTransform.sizeDelta = new Vector2(52f, 52f);
            _raceCrownBadge.gameObject.SetActive(false);

            // Multiplayer-v3: Guanhai Xianjian super-weapon ready indicator beside turret
            _swordReadyBadge = CreateImage(turretRt, "SwordReadyBadge", new Vector2(0.5f, 0.5f));
            _swordReadyBadge.sprite = catalog.LoadSprite(BuyuArtCatalog.ProjectileGuanhaiSword);
            _swordReadyBadge.preserveAspect = true;
            _swordReadyBadge.rectTransform.anchoredPosition = new Vector2(sideSign * -62f, IsTopSeat ? -16f : 16f);
            _swordReadyBadge.rectTransform.sizeDelta = new Vector2(48f, 48f);
            _swordReadyBadge.gameObject.SetActive(false);

            // Guardian-classics-v2: 34x34 Guardian Ability Icon badge nestled on top-right of SeatPlate (never colliding with turret)
            _abilityBadge = CreateImage(plateRt, "GuardianAbilityBadge", new Vector2(1f, 1f));
            _abilityBadge.preserveAspect = true;
            _abilityBadge.rectTransform.anchoredPosition = new Vector2(-14f, -6f);
            _abilityBadge.rectTransform.sizeDelta = new Vector2(34f, 34f);

            // V6 0-Stat Companion Pet 2D Multi-Bone Skeletal Rig (100% free default 玄龟 or equipped pet, canonical foot pivot!)
            _companionRig = BuyuSkeletalCharacterRig.CreateCompanionRig(
                turretRt, catalog,
                new Vector2(sideSign * -92f, IsTopSeat ? -36f : -42f),
                baseScale: 0.88f);

            // High-contrast DarkInk name + coin icon + InkAmber coin value strictly inside cream interior (clear of local jade crown rim!)
            _nameLabel = BuyuUiToolkit.CreateText(plateRt, "Name", catalog.DisplayFont, "", 16, BuyuUiToolkit.DarkInk, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
            _nameLabel.rectTransform.anchorMin = _nameLabel.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _nameLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            _nameLabel.rectTransform.anchoredPosition = new Vector2(74f, 8f);
            _nameLabel.rectTransform.sizeDelta = new Vector2(124f, 22f);

            var coinMiniIcon = CreateImage(plateRt, "CoinMiniIcon", new Vector2(0f, 0.5f));
            coinMiniIcon.sprite = catalog.LoadSprite("icons/coin");
            coinMiniIcon.preserveAspect = true;
            coinMiniIcon.rectTransform.anchoredPosition = new Vector2(83f, -16f);
            coinMiniIcon.rectTransform.sizeDelta = new Vector2(20f, 20f);

            _coinLabel = BuyuUiToolkit.CreateText(plateRt, "Coins", catalog.PrimaryFont, "0", 16, BuyuUiToolkit.InkAmber, TextAnchor.MiddleLeft, bestFit: true, minBestFit: 11);
            _coinLabel.rectTransform.anchorMin = _coinLabel.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _coinLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            _coinLabel.rectTransform.anchoredPosition = new Vector2(96f, -16f);
            _coinLabel.rectTransform.sizeDelta = new Vector2(104f, 22f);

            // Crisp dark-jade pill backing for cannon multiplier tag so it stays sharp over sunlit turquoise ocean
            var betPillGo = new GameObject("BetPill", typeof(RectTransform), typeof(Image));
            betPillGo.transform.SetParent(turretRt, false);
            var betPillImg = betPillGo.GetComponent<Image>();
            betPillImg.sprite = BuyuArtLoader.LoadSprite(selfBadgeAsset);
            BuyuUiToolkit.ApplySlicedHeightScale(betPillImg, 26f);
            betPillImg.raycastTarget = false;
            var betPillRt = betPillImg.rectTransform;
            betPillRt.anchorMin = betPillRt.anchorMax = new Vector2(0.5f, 0.5f);
            betPillRt.anchoredPosition = new Vector2(0f, IsTopSeat ? 58f : -56f);
            betPillRt.sizeDelta = new Vector2(90f, 26f);

            _betLabel = BuyuUiToolkit.CreateText(betPillRt, "BetTag", catalog.DisplayFont, "1 倍", 14, BuyuUiToolkit.WarmGold, TextAnchor.MiddleCenter, bestFit: true, minBestFit: 10);
            BuyuUiToolkit.AddTextShadow(_betLabel, 0.85f);
            StretchFull(_betLabel.rectTransform);

            ApplyCannonArt(1);
            SetVacant();
        }

        public void SetVacant()
        {
            IsOccupied = false;
            IsLocalSeat = false;
            PlayerId = 0;
            if (_raceCrownBadge != null) _raceCrownBadge.gameObject.SetActive(false);
            if (_swordReadyBadge != null) _swordReadyBadge.gameObject.SetActive(false);
            _occupiedGroup.SetActive(false);
            _emptyPedestalRoot.SetActive(true);
        }

        public void SetRaceLeader(bool isLeader)
        {
            if (_raceCrownBadge != null)
                _raceCrownBadge.gameObject.SetActive(IsOccupied && isLeader);
        }

        public void SetSwordReady(bool ready)
        {
            if (_swordReadyBadge != null)
                _swordReadyBadge.gameObject.SetActive(IsOccupied && ready);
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
            ulong guardUntilMs,
            string avatarFrameId = null,
            string titleBadge = null)
        {
            IsOccupied = true;
            IsLocalSeat = isLocal;
            PlayerId = playerId;
            CannonBet = Math.Max(1u, cannonBet);
            _guardUntilMs = guardUntilMs;
            _occupiedGroup.SetActive(true);
            _emptyPedestalRoot.SetActive(false);

            if (CannonId != cannonId || _cannonBarrel.sprite == null)
                ApplyCannonArt(cannonId);

            if (_portraitFrameImage != null)
            {
                string frameAssetId = _catalog.GetPortraitFrameId(avatarFrameId);
                bool hasFortuneFrame = string.Equals(frameAssetId, BuyuArtCatalog.FrameFortuneGold, StringComparison.Ordinal);
                // When using homologous v3 seat plate (which already paints a sculpted gold-jade avatar ring),
                // keep the inner ring subtle unless special fortune-gold frame cosmetic is equipped.
                _portraitFrameImage.sprite = _catalog.LoadSprite(frameAssetId);
                _portraitFrameImage.color = hasFortuneFrame || !_catalog.HasAsset(BuyuArtCatalog.V3SeatPlateIvory)
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0f);
                _portraitFrameImage.rectTransform.sizeDelta = hasFortuneFrame ? new Vector2(64f, 64f) : new Vector2(56f, 56f);
            }
            if (_seatBadgeBg != null && _catalog.HasAsset(BuyuArtCatalog.V3SeatPlateIvory))
            {
                bool useLocal = isLocal && _catalog.HasAsset(BuyuArtCatalog.V3SeatPlateLocal);
                _seatBadgeBg.sprite = _catalog.LoadSprite(useLocal ? BuyuArtCatalog.V3SeatPlateLocal : BuyuArtCatalog.V3SeatPlateIvory);
                _seatBadgeBg.type = Image.Type.Simple;
                _seatBadgeBg.rectTransform.sizeDelta = useLocal ? new Vector2(280f, 82f) : new Vector2(280f, 72f);
                _seatBadgeBg.color = Color.white;
            }
            else if (_seatBadgeBg != null)
            {
                _seatBadgeBg.color = isLocal ? new Color(1f, 0.99f, 0.92f, 1f) : new Color(0.96f, 0.98f, 0.97f, 0.96f);
            }
            _portraitImage.sprite = _catalog.LoadSprite(_catalog.GetPortraitId(portraitIndex));
            if (_abilityBadge != null)
                _abilityBadge.sprite = _catalog.LoadSprite(_catalog.GetAbilityIconId(portraitIndex));
            _selfHalo.gameObject.SetActive(isLocal);
            _selfBadgeRoot.SetActive(isLocal);
            _disconnectedBadge.gameObject.SetActive(!online);
            _hostLeaderBadge.gameObject.SetActive(SeatIndex == 0);

            string baseName = string.IsNullOrEmpty(displayName) ? $"渔仙{playerId % 1000}" : displayName;
            _nameLabel.text = string.IsNullOrEmpty(titleBadge) ? baseName : $"[{titleBadge}] {baseName}";
            // High-contrast ink on cream parchment seat plate!
            _nameLabel.color = isLocal ? BuyuUiToolkit.JadeHighlight : BuyuUiToolkit.DarkInk;
            _coinLabel.text = coins.ToString("N0");
            _coinLabel.color = BuyuUiToolkit.InkAmber;
            _betLabel.text = $"{cannonBet} 倍";

            SetAimAngle(aimAngleDeg);
        }

        public void SetAimAngle(float worldAngleDeg)
        {
            _aimAngleDeg = worldAngleDeg;
            _cannonBarrel.rectTransform.localRotation = Quaternion.Euler(0f, 0f, worldAngleDeg - 90f);
        }

        public void SetGuardUntil(ulong guardUntilMs) => _guardUntilMs = guardUntilMs;

        /// <summary>4-beat firing feel: snappy 14px barrel kickback with spring-back recovery.</summary>
        public void TriggerRecoil() => _recoilTimer = RecoilDuration;

        /// <summary>10. Plays fx-muzzle-flash aligned to the barrel muzzle and angle.</summary>
        public void PlayMuzzleFlash(RectTransform fxLayer, RectTransform stage)
        {
            TriggerRecoil();
            if (!_catalog.TryGetClip(BuyuArtCatalog.ClipMuzzleFlash, out var clip)) return;
            SpawnPooledFx(_muzzlePool, 6, fxLayer, "FX_MuzzleFlash", clip, GetMuzzleStagePosition(stage), _aimAngleDeg - 90f);
        }

        /// <summary>Multiplayer-v2 Item 4: Plays 8-frame 420ms fx-guard-rebound centered on turret shield.</summary>
        public void PlayGuardRebound(RectTransform fxLayer, RectTransform stage)
        {
            if (!_catalog.TryGetClip(BuyuArtCatalog.ClipGuardRebound, out var clip)) return;
            SpawnPooledFx(_reboundPool, 4, fxLayer, "FX_GuardRebound", clip, GetTurretStagePosition(stage), IsTopSeat ? 180f : 0f);
        }

        private void SpawnPooledFx(Stack<BuyuClipPlayer> pool, int maxPoolSize, RectTransform fxLayer, string goName, ArtClip clip, Vector2 stagePos, float rotZ)
        {
            BuyuClipPlayer player = null;
            while (pool.Count > 0 && player == null)
            {
                var candidate = pool.Pop();
                if (candidate != null) player = candidate;
            }
            if (player == null)
            {
                var go = new GameObject(goName, typeof(RectTransform), typeof(Image));
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                player = go.AddComponent<BuyuClipPlayer>();
                player.Target = img;
            }
            if (player.transform.parent != fxLayer)
                player.transform.SetParent(fxLayer, false);
            var pRt = (RectTransform)player.transform;
            pRt.anchoredPosition = stagePos;
            pRt.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            player.gameObject.SetActive(true);
            player.SetClip(clip, autoPlay: true, onComplete: () =>
            {
                if (player == null) return;
                if (this == null || pool.Count >= maxPoolSize)
                {
                    Destroy(player.gameObject);
                    return;
                }
                player.gameObject.SetActive(false);
                pool.Push(player);
            });
        }

        public Vector2 GetTurretStagePosition(RectTransform stage)
            => (Vector2)stage.InverseTransformPoint(_cannonBarrel.rectTransform.position);

        public Vector2 GetMuzzleStagePosition(RectTransform stage)
            => (Vector2)stage.InverseTransformPoint(_muzzle.position);

        public void TickVisual(ulong serverNowMs)
        {
            if (!IsOccupied) return;
            if (_recoilTimer > 0f && _cannonBarrel != null)
            {
                _recoilTimer = Mathf.Max(0f, _recoilTimer - Time.deltaTime);
                float ratio = _recoilTimer / RecoilDuration;
                float kick = -14f * ratio * ratio;
                float rad = _aimAngleDeg * Mathf.Deg2Rad;
                _cannonBarrel.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(rad) * kick, Mathf.Sin(rad) * kick);
            }
            else if (_cannonBarrel != null && _cannonBarrel.rectTransform.anchoredPosition.sqrMagnitude > 0.01f)
            {
                _cannonBarrel.rectTransform.anchoredPosition = Vector2.zero;
            }
            if (IsLocalSeat && _selfHalo != null)
            {
                float haloAlpha = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 3.2f);
                _selfHalo.color = new Color(1f, 1f, 1f, haloAlpha);
            }
            bool guardActive = _guardUntilMs > serverNowMs;
            if (_guardShieldOverlay.gameObject.activeSelf != guardActive)
                _guardShieldOverlay.gameObject.SetActive(guardActive);
            if (guardActive)
            {
                float pulse = 0.9f + 0.1f * Mathf.Sin(Time.unscaledTime * (Mathf.PI * 2f / 1.2f));
                _guardShieldOverlay.color = new Color(1f, 1f, 1f, pulse);
            }
            if (_raceCrownBadge != null && _raceCrownBadge.gameObject.activeSelf)
            {
                float bob = 2f + Mathf.Sin(Time.unscaledTime * 4.5f) * 3f;
                _raceCrownBadge.rectTransform.anchoredPosition = new Vector2(0f, bob);
            }
            if (_swordReadyBadge != null && _swordReadyBadge.gameObject.activeSelf)
            {
                float glow = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 6.5f);
                _swordReadyBadge.rectTransform.localScale = Vector3.one * (0.94f + 0.12f * glow);
            }
        }

        private void OnEnable()
        {
            BuyuThemeManager.Instance.OnThemeOrOrientationChanged += HandleThemeChanged;
        }

        private void OnDisable()
        {
            BuyuThemeManager.Instance.OnThemeOrOrientationChanged -= HandleThemeChanged;
        }

        private void HandleThemeChanged(ThemeId theme, UiOrientation _)
        {
            if (_catalog == null) return;
            ApplyCannonArt(CannonId);
            _companionRig?.ApplySkin(theme, _companionPetCosmeticId);
        }

        public void SetCompanionPetCosmetic(string petCosmeticId)
        {
            _companionPetCosmeticId = string.IsNullOrEmpty(petCosmeticId) ? "cos_pet_default_xuangui" : petCosmeticId;
            _companionRig?.ApplySkin(BuyuThemeManager.Instance.ActiveTheme, _companionPetCosmeticId);
        }

        public void PlayCompanionCheer() => _companionRig?.PlayCheerBurst();

        private void ApplyCannonArt(uint cannonId)
        {
            CannonId = Math.Max(1u, cannonId);
            var cannon = _catalog.GetCannonByIndex(CannonId);
            var baseAsset = _catalog.GetAsset(cannon.baseAssetId);
            var barrelAsset = _catalog.GetAsset(cannon.barrelAssetId);

            const float scale = 0.66f;
            _cannonBase.sprite = _catalog.LoadSprite(cannon.baseAssetId);
            _cannonBase.rectTransform.pivot = new Vector2(baseAsset.pivotX, 1f - baseAsset.pivotY);
            _cannonBase.rectTransform.sizeDelta = new Vector2(baseAsset.displayWidth, baseAsset.displayHeight) * scale;
            _cannonBase.rectTransform.localRotation = IsTopSeat ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;

            _cannonBarrel.sprite = _catalog.LoadSprite(cannon.barrelAssetId);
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
            txt.color = BuyuUiToolkit.DarkInk;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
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
