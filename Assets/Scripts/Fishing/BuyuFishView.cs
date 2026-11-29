using System;
using Buyu;
using BuyuClient.Art;
using BuyuClient.Proto.Fishing;
using BuyuClient.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.Fishing
{
    /// <summary>
    /// Live networked fish entity driven by server-authoritative Bezier curve
    /// parameters and rendered with BuyuClipPlayer:
    ///   - Item 3: Dedicated Boss HP bar (boss-health-frame + boss-health-fill)
    ///   - Item 16: Automatic switch to {ActorId}/enrage-coop loop at <= 50% Boss HP
    /// </summary>
    public sealed class BuyuFishView : MonoBehaviour
    {
        public ulong FishId { get; private set; }
        public uint SpeciesIndex { get; private set; }
        public string ActorId { get; private set; }
        public bool IsBoss { get; private set; }
        public FishSpecialTag SpecialTag { get; private set; }
        public bool Capturing { get; private set; }
        public bool Expired { get; private set; }
        public Vector2 StagePosition => _rect.anchoredPosition;

        private BuyuArtCatalog _catalog;
        private RectTransform _rect;
        private Image _image;
        private BuyuClipPlayer _player;
        private Image _lockReticle;
        private Image _specialHalo;
        private RectTransform _specialBadgeRt;
        private BuyuClippedBar _bossHpBar;

        private Vector2 _start;
        private Vector2 _ctrl;
        private Vector2 _end;
        private ulong _spawnTimeMs;
        private uint _durationMs;
        private ulong _frozenAccumMs;
        private uint _maxHp;
        private uint _curHp;
        private bool _enraged;
        private bool _locked;
        private float _hitFlashTimer;

        public void Initialize(
            BuyuArtCatalog catalog,
            ulong fishId,
            uint speciesIndex,
            string actorId,
            bool isBoss,
            uint maxHp,
            uint curHp,
            Vector2 start,
            Vector2 ctrl,
            Vector2 end,
            ulong spawnTimeMs,
            uint durationMs,
            FishSpecialTag specialTag = FishSpecialTag.FishSpecialNone)
        {
            _catalog = catalog;
            FishId = fishId;
            SpeciesIndex = speciesIndex;
            ActorId = catalog.ResolveFishActorId(speciesIndex, actorId);
            IsBoss = isBoss;
            SpecialTag = specialTag;
            _maxHp = Math.Max(1u, maxHp);
            _curHp = Math.Min(_maxHp, curHp == 0 ? _maxHp : curHp);
            _start = start;
            _ctrl = ctrl;
            _end = end;
            _spawnTimeMs = spawnTimeMs;
            _durationMs = Math.Max(1000u, durationMs);

            _rect = GetComponent<RectTransform>();
            _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 0.5f);
            _rect.anchoredPosition = start;

            _image = gameObject.AddComponent<Image>();
            _image.raycastTarget = false;

            _player = gameObject.AddComponent<BuyuClipPlayer>();
            _player.Target = _image;
            _player.SetClip(catalog.GetClip(ActorId + "/swim"), autoPlay: true);

            if (SpecialTag != FishSpecialTag.FishSpecialNone)
                BuildSpecialFishVisuals(catalog);

            // Track-skill target lock overlay (ornaments/aim-gold)
            var lockGo = new GameObject("TrackLockOverlay", typeof(RectTransform), typeof(Image));
            lockGo.transform.SetParent(_rect, false);
            _lockReticle = lockGo.GetComponent<Image>();
            var aimAsset = catalog.GetAsset("ornaments/aim-gold");
            _lockReticle.sprite = BuyuArtLoader.LoadSprite(aimAsset);
            _lockReticle.raycastTarget = false;
            _lockReticle.rectTransform.anchorMin = _lockReticle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _lockReticle.rectTransform.sizeDelta = new Vector2(aimAsset.displayWidth, aimAsset.displayHeight) * 0.9f;
            _lockReticle.gameObject.SetActive(false);

            if (IsBoss)
                BuildBossHpBar(catalog);
        }

        private void BuildSpecialFishVisuals(BuyuArtCatalog catalog)
        {
            // Distinct rotating aura ring + badge so players immediately spot Chain Lightning / Bomb / Golden Lucky fish
            string haloId = SpecialTag == FishSpecialTag.FishSpecialGoldenLucky ? "ornaments/aim-gold" : "ornaments/aim-jade";
            string iconId = SpecialTag switch
            {
                FishSpecialTag.FishSpecialChainLightning => "icons/thunder",
                FishSpecialTag.FishSpecialShockwaveBomb  => "ornaments/stage-marker",
                _                                        => "icons/coin",
            };
            Color haloTint = SpecialTag switch
            {
                FishSpecialTag.FishSpecialChainLightning => new Color(0.58f, 0.88f, 1f, 0.88f),
                FishSpecialTag.FishSpecialShockwaveBomb  => new Color(1f, 0.45f, 0.28f, 0.90f),
                _                                        => new Color(1f, 0.92f, 0.40f, 0.92f),
            };

            var haloGo = new GameObject("SpecialFishHalo", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(_rect, false);
            haloGo.transform.SetAsFirstSibling();
            _specialHalo = haloGo.GetComponent<Image>();
            _specialHalo.sprite = catalog.LoadSprite(haloId);
            _specialHalo.color = haloTint;
            _specialHalo.raycastTarget = false;
            _specialHalo.rectTransform.anchorMin = _specialHalo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _specialHalo.rectTransform.sizeDelta = new Vector2(150f, 150f);

            var badgeGo = new GameObject("SpecialFishBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(_rect, false);
            var badgeImg = badgeGo.GetComponent<Image>();
            badgeImg.sprite = catalog.LoadSprite(iconId);
            badgeImg.raycastTarget = false;
            _specialBadgeRt = badgeImg.rectTransform;
            _specialBadgeRt.anchorMin = _specialBadgeRt.anchorMax = new Vector2(0.5f, 0.88f);
            _specialBadgeRt.anchoredPosition = new Vector2(0f, 10f);
            _specialBadgeRt.sizeDelta = new Vector2(44f, 44f);
        }

        private void BuildBossHpBar(BuyuArtCatalog catalog)
        {
            // Item 3: Dedicated multiplayer-v1 boss-health-frame + boss-health-fill (1248x240, fillRect [214,134,1035,170])
            _bossHpBar = BuyuClippedBar.Create(
                _rect, catalog,
                BuyuArtCatalog.BossHealthFrame,
                BuyuArtCatalog.BossHealthFill,
                null,
                new Vector2(300f, 58f),
                Rect.MinMaxRect(214f, 134f, 1035f, 170f),
                new Vector2(1248f, 240f),
                14);
            var barRt = _bossHpBar.GetComponent<RectTransform>();
            barRt.anchorMin = barRt.anchorMax = new Vector2(0.5f, 1f);
            barRt.anchoredPosition = new Vector2(0f, 22f);
            UpdateBossHp(_curHp, _maxHp);
        }

        public void UpdateBossHp(uint curHp, uint maxHp)
        {
            _curHp = curHp;
            _maxHp = Math.Max(1u, maxHp);
            float ratio = Mathf.Clamp01((float)_curHp / _maxHp);
            if (_bossHpBar != null)
                _bossHpBar.SetProgress(ratio, $"BOSS {_curHp}/{_maxHp}");

            // Item 16: Switch Boss to dedicated enrage-coop loop at <= 50% HP (shared fixed eye root 680,420)
            if (IsBoss && !Capturing && !_enraged && _curHp > 0 && ratio <= 0.5f)
            {
                if (_catalog.TryGetClip(ActorId + "/enrage-coop", out var enrageClip))
                {
                    _enraged = true;
                    _player.SetClip(enrageClip, autoPlay: true);
                }
            }
        }

        public void TriggerHitFlash() => _hitFlashTimer = 0.14f;

        /// <summary>Plays Boss dedicated 8-frame attack animation during tidal counter-attack, then returns to enrage-coop/swim.</summary>
        public void PlayBossAttack()
        {
            if (!IsBoss || Capturing || Expired) return;
            if (_catalog.TryGetClip(ActorId + "/attack", out var atkClip))
            {
                _player.SetClip(atkClip, autoPlay: true, onComplete: () =>
                {
                    if (this == null || Capturing || Expired) return;
                    string resumeKey = _enraged && _catalog.TryGetClip(ActorId + "/enrage-coop", out _)
                        ? ActorId + "/enrage-coop"
                        : ActorId + "/swim";
                    _player.SetClip(_catalog.GetClip(resumeKey), autoPlay: true);
                });
            }
        }

        public void SetLocked(bool locked)
        {
            _locked = locked;
            if (_lockReticle != null)
                _lockReticle.gameObject.SetActive(locked && !Capturing);
        }

        public void PlayCapture(Action onFinished)
        {
            if (Capturing) return;
            Capturing = true;
            SetLocked(false);
            if (_bossHpBar != null) _bossHpBar.gameObject.SetActive(false);
            if (_specialHalo != null) _specialHalo.gameObject.SetActive(false);
            if (_specialBadgeRt != null) _specialBadgeRt.gameObject.SetActive(false);

            if (_catalog.TryGetClip(ActorId + "/capture", out var captureClip))
                _player.SetClip(captureClip, autoPlay: true, onComplete: () => onFinished?.Invoke());
            else
                onFinished?.Invoke();
        }

        public void TickMotion(ulong serverNowMs, ulong frozenUntilMs, float deltaTime)
        {
            if (Capturing || Expired) return;

            bool frozen = frozenUntilMs > serverNowMs;
            if (frozen)
            {
                _frozenAccumMs += (ulong)(deltaTime * 1000f);
                if (_player.Playing) _player.Pause();
            }
            else if (!_player.Playing)
            {
                _player.Play();
            }

            float t = FishingCurveEvaluator.ComputeProgress(_spawnTimeMs, _durationMs, serverNowMs, _frozenAccumMs, 0);
            if (t >= 1.05f)
            {
                Expired = true;
                return;
            }

            Vector2 pos = FishingCurveEvaluator.EvaluatePosition(_start, _ctrl, _end, Mathf.Clamp01(t));
            Vector2 dir = FishingCurveEvaluator.EvaluateTangent(_start, _ctrl, _end, Mathf.Clamp01(t));
            _rect.anchoredPosition = pos;

            if (Mathf.Abs(dir.x) > 0.01f)
            {
                float sx = dir.x < 0f ? -1f : 1f;
                _rect.localScale = new Vector3(sx, 1f, 1f);
                if (_bossHpBar != null)
                    _bossHpBar.transform.localScale = new Vector3(sx, 1f, 1f);
                if (_specialBadgeRt != null)
                    _specialBadgeRt.localScale = new Vector3(sx, 1f, 1f);
            }

            if (_specialHalo != null)
                _specialHalo.rectTransform.Rotate(0f, 0f, 45f * deltaTime);

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= deltaTime;
                _image.color = new Color(1f, 0.72f, 0.72f, 1f);
            }
            else if (frozen)
            {
                _image.color = new Color(0.72f, 0.90f, 1f, 1f);
            }
            else if (SpecialTag == FishSpecialTag.FishSpecialGoldenLucky)
            {
                float pulse = 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * 6f);
                _image.color = new Color(1f, 0.94f * pulse + 0.06f, 0.58f, 1f);
            }
            else
            {
                _image.color = Color.white;
            }

            if (_locked && _lockReticle != null)
            {
                float alpha = 0.875f + 0.125f * Mathf.Sin(Time.unscaledTime * (Mathf.PI * 2f / 0.9f));
                _lockReticle.color = new Color(1f, 1f, 1f, alpha);
            }
        }

        public Vector2 GetBodyCenterStagePosition()
        {
            if (_player == null || _player.Clip == null || _player.FrameIndex < 0)
                return _rect.anchoredPosition;
            var frame = _player.Clip.frames[_player.FrameIndex];
            var box = frame.alphaBounds;
            if (box == null || box.Length != 4) return _rect.anchoredPosition;

            float sx = frame.displayWidth / frame.width * _rect.localScale.x;
            float sy = frame.displayHeight / frame.height;
            return _rect.anchoredPosition + new Vector2(
                ((box[0] + box[2]) * 0.5f - frame.pivotX * frame.width) * sx,
                (frame.pivotY * frame.height - (box[1] + box[3]) * 0.5f) * sy);
        }

        public bool ContainsStagePoint(Vector2 stagePoint)
        {
            if (Capturing || Expired || _player == null || _player.Clip == null || _player.FrameIndex < 0)
                return false;
            var frame = _player.Clip.frames[_player.FrameIndex];
            var box = frame.alphaBounds;
            if (box == null || box.Length != 4)
                return Vector2.Distance(stagePoint, _rect.anchoredPosition) <= 55f;

            float sx = frame.displayWidth / frame.width;
            float sy = frame.displayHeight / frame.height;
            bool flipped = _rect.localScale.x < 0f;
            float left = flipped
                ? (frame.pivotX * frame.width - box[2]) * sx
                : (box[0] - frame.pivotX * frame.width) * sx;
            float width = (box[2] - box[0]) * sx;
            float bottom = (frame.pivotY * frame.height - box[3]) * sy;
            float height = (box[3] - box[1]) * sy;
            var hitRect = new Rect(_rect.anchoredPosition.x + left, _rect.anchoredPosition.y + bottom, width, height);
            return hitRect.Contains(stagePoint);
        }
    }
}
