using System;
using Buyu;
using BuyuClient.Art;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.Fishing
{
    /// <summary>
    /// Live networked fish entity driven by server-authoritative Bezier curve
    /// parameters and rendered with BuyuClipPlayer (native fixed-canvas frames).
    /// </summary>
    public sealed class BuyuFishView : MonoBehaviour
    {
        public ulong FishId { get; private set; }
        public uint SpeciesIndex { get; private set; }
        public string ActorId { get; private set; }
        public bool IsBoss { get; private set; }
        public bool Capturing { get; private set; }
        public bool Expired { get; private set; }
        public Vector2 StagePosition => _rect.anchoredPosition;

        private BuyuArtCatalog _catalog;
        private RectTransform _rect;
        private Image _image;
        private BuyuClipPlayer _player;
        private Image _lockReticle;
        private GameObject _bossBarRoot;
        private Image _bossBarFill;
        private Text _bossHpText;

        private Vector2 _start;
        private Vector2 _ctrl;
        private Vector2 _end;
        private ulong _spawnTimeMs;
        private uint _durationMs;
        private ulong _frozenAccumMs;
        private uint _maxHp;
        private uint _curHp;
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
            uint durationMs)
        {
            _catalog = catalog;
            FishId = fishId;
            SpeciesIndex = speciesIndex;
            ActorId = catalog.ResolveFishActorId(speciesIndex, actorId);
            IsBoss = isBoss;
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

            // Track-skill target lock overlay (ornaments/aim-gold per skill-art-bindings.json)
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

        private void BuildBossHpBar(BuyuArtCatalog catalog)
        {
            _bossBarRoot = new GameObject("BossHpBar", typeof(RectTransform), typeof(Image));
            _bossBarRoot.transform.SetParent(_rect, false);
            var track = _bossBarRoot.GetComponent<Image>();
            track.sprite = catalog.LoadSprite("ui/hud/progress-track");
            track.type = Image.Type.Sliced;
            track.raycastTarget = false;
            var rt = track.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, 18f);
            rt.sizeDelta = new Vector2(220f, 24f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(rt, false);
            _bossBarFill = fillGo.GetComponent<Image>();
            _bossBarFill.sprite = catalog.LoadSprite("ui/hud/progress-fill");
            _bossBarFill.type = Image.Type.Filled;
            _bossBarFill.fillMethod = Image.FillMethod.Horizontal;
            _bossBarFill.raycastTarget = false;
            var fillRt = _bossBarFill.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);

            var textGo = new GameObject("HpLabel", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(rt, false);
            _bossHpText = textGo.GetComponent<Text>();
            _bossHpText.font = catalog.PrimaryFont;
            _bossHpText.fontSize = 15;
            _bossHpText.alignment = TextAnchor.MiddleCenter;
            _bossHpText.color = Color.white;
            _bossHpText.raycastTarget = false;
            var tRt = _bossHpText.rectTransform;
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = tRt.offsetMax = Vector2.zero;

            UpdateBossHp(_curHp, _maxHp);
        }

        public void UpdateBossHp(uint curHp, uint maxHp)
        {
            _curHp = curHp;
            _maxHp = Math.Max(1u, maxHp);
            if (_bossBarFill != null)
                _bossBarFill.fillAmount = Mathf.Clamp01((float)_curHp / _maxHp);
            if (_bossHpText != null)
                _bossHpText.text = $"BOSS {_curHp}/{_maxHp}";
        }

        public void TriggerHitFlash()
        {
            _hitFlashTimer = 0.14f;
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
            if (_bossBarRoot != null) _bossBarRoot.SetActive(false);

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

            // Fish artwork faces right (+X); flip horizontally when swimming left.
            if (Mathf.Abs(dir.x) > 0.01f)
            {
                float sx = dir.x < 0f ? -1f : 1f;
                _rect.localScale = new Vector3(sx, 1f, 1f);
                if (_bossBarRoot != null)
                    _bossBarRoot.transform.localScale = new Vector3(sx, 1f, 1f);
            }

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= deltaTime;
                _image.color = new Color(1f, 0.72f, 0.72f, 1f);
            }
            else
            {
                _image.color = frozen ? new Color(0.72f, 0.90f, 1f, 1f) : Color.white;
            }

            if (_locked && _lockReticle != null)
            {
                // Pulse opacity 0.75..1.0 over 900ms without scaling geometry per skill-art-bindings.json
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
            {
                return Vector2.Distance(stagePoint, _rect.anchoredPosition) <= 55f;
            }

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
