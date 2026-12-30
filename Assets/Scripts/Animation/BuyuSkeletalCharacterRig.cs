using System;
using BuyuClient.Art;
using BuyuClient.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace BuyuClient.Animation
{
    public enum SkeletalAnimState
    {
        Idle = 0,
        Anticipation = 1,
        BurstCheer = 2,
        Hitstop = 3,
        FollowThrough = 4,
    }

    /// <summary>
    /// 2D Hierarchical Multi-Bone Cutout Character & Companion Pet Rig (Spine2D / SpriteSkin-aligned).
    /// Shares 100% identical root pivot (0.5, 0.0), bone hierarchy, and 4-phase action rhythm
    /// across all 3 themes (dao_q / coc_cartoon / native) and all 0-stat Companion Pet skins.
    /// </summary>
    public sealed class BuyuSkeletalCharacterRig : MonoBehaviour
    {
        private RectTransform _rootPivot;
        private Image _contactShadow;
        private RectTransform _bodyBone;
        private RectTransform _headBone;
        private RectTransform _leftArmBone;
        private RectTransform _rightArmBone;
        private RectTransform _tailBone;

        private Image _bodyImg;
        private Image _headImg;
        private Image _leftArmImg;
        private Image _rightArmImg;
        private Image _tailImg;

        private BuyuArtCatalog _catalog;
        private string _petCosmeticId = "cos_pet_default_xuangui";
        private bool _usingMultiPartBones;

        private SkeletalAnimState _state = SkeletalAnimState.Idle;
        private float _stateTimer;
        private float _idlePhase;

        public string ActivePetCosmeticId => _petCosmeticId;

        public static BuyuSkeletalCharacterRig CreateCompanionRig(
            Transform parent,
            BuyuArtCatalog catalog,
            Vector2 anchoredPos,
            float baseScale = 1f)
        {
            var go = new GameObject("CompanionPetSkeletalRig", typeof(RectTransform), typeof(BuyuSkeletalCharacterRig));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f); // Canonical bottom-center foot/base root pivot across all 3 themes!
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(96f, 96f);
            rt.localScale = Vector3.one * baseScale;

            var rig = go.GetComponent<BuyuSkeletalCharacterRig>();
            rig.BuildHierarchy(catalog);
            return rig;
        }

        private void BuildHierarchy(BuyuArtCatalog catalog)
        {
            _catalog = catalog;
            _rootPivot = GetComponent<RectTransform>();
            _idlePhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            // Grounded warm-brown contact micro-shadow per xuanming-2d-clarity-and-prop-fidelity (never cold cyan-black!)
            _contactShadow = CreateBoneImage(_rootPivot, "WarmContactShadow", new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(68f, 18f));
            if (catalog.HasAsset(BuyuArtCatalog.V6HeroItemGlowHalo))
                _contactShadow.sprite = catalog.LoadSprite(BuyuArtCatalog.V6HeroItemGlowHalo);
            _contactShadow.color = new Color(0.24f, 0.16f, 0.10f, 0.30f);

            _tailImg = CreateBoneImage(_rootPivot, "TailBone", new Vector2(0.2f, 0.5f), new Vector2(-24f, 24f), new Vector2(36f, 32f));
            _tailBone = _tailImg.rectTransform;

            _leftArmImg = CreateBoneImage(_rootPivot, "LeftLimbBone", new Vector2(0.85f, 0.75f), new Vector2(-24f, 32f), new Vector2(32f, 28f));
            _leftArmBone = _leftArmImg.rectTransform;

            _bodyImg = CreateBoneImage(_rootPivot, "BodyTorsoBone", new Vector2(0.5f, 0.15f), new Vector2(0f, 12f), new Vector2(68f, 64f));
            _bodyBone = _bodyImg.rectTransform;

            _rightArmImg = CreateBoneImage(_bodyBone, "RightLimbBone", new Vector2(0.15f, 0.75f), new Vector2(22f, 14f), new Vector2(32f, 28f));
            _rightArmBone = _rightArmImg.rectTransform;

            _headImg = CreateBoneImage(_bodyBone, "HeadBone", new Vector2(0.5f, 0.12f), new Vector2(0f, 38f), new Vector2(54f, 54f));
            _headBone = _headImg.rectTransform;

            ApplySkin(BuyuThemeManager.Instance.ActiveTheme, _petCosmeticId);
        }

        public void ApplySkin(ThemeId theme, string petCosmeticId)
        {
            if (_catalog == null) return;
            if (!string.IsNullOrEmpty(petCosmeticId))
                _petCosmeticId = petCosmeticId;

            string tKey = BuyuThemeManager.ToThemeKey(theme);
            // Use multi-bone segmented rig whenever the default theme companion rig is active and parts exist in catalog!
            string partPrefix = $"themes/{tKey}/characters/rig-pet";
            bool isDefaultThemePet = string.IsNullOrEmpty(_petCosmeticId) || _petCosmeticId == "cos_pet_default_xuangui";

            if (isDefaultThemePet &&
                _catalog.HasAsset(partPrefix + "-body") &&
                _catalog.HasAsset(partPrefix + "-head"))
            {
                _usingMultiPartBones = true;
                _bodyImg.sprite = BuyuThemeManager.Instance.ResolveSprite(_catalog, partPrefix + "-body");
                _headImg.sprite = BuyuThemeManager.Instance.ResolveSprite(_catalog, partPrefix + "-head");
                _leftArmImg.sprite = BuyuThemeManager.Instance.ResolveSprite(_catalog, partPrefix + "-left-arm");
                _rightArmImg.sprite = BuyuThemeManager.Instance.ResolveSprite(_catalog, partPrefix + "-right-arm");
                _tailImg.sprite = BuyuThemeManager.Instance.ResolveSprite(_catalog, partPrefix + "-tail");

                _bodyImg.preserveAspect = _headImg.preserveAspect = true;
                _leftArmImg.gameObject.SetActive(_leftArmImg.sprite != null);
                _rightArmImg.gameObject.SetActive(_rightArmImg.sprite != null);
                _tailImg.gameObject.SetActive(_tailImg.sprite != null);
                _headImg.gameObject.SetActive(true);
                _bodyImg.rectTransform.sizeDelta = new Vector2(64f, 60f);
                return;
            }

            // Full-body cosmetic companion pet skin (锦鲤团团 / 青玉小瑞麟 / 琉璃幻海鲲) driven by the same 4-phase bone squash/stretch!
            _usingMultiPartBones = false;
            string petAssetId = _petCosmeticId switch
            {
                "cos_pet_fortune_koi" => "themes/shared/pet-fortune-koi",
                "cos_pet_jade_qilin"  => "themes/shared/pet-jade-qilin",
                "cos_pet_crystal_kun" => "themes/shared/pet-crystal-kun",
                _                     => "themes/shared/pet-xuangui",
            };
            Sprite spr = BuyuThemeManager.Instance.ResolveSprite(_catalog, petAssetId)
                         ?? (_catalog.HasAsset("characters/dao-child/dao-child") ? _catalog.LoadSprite("characters/dao-child/dao-child") : null);
            _bodyImg.sprite = spr;
            _bodyImg.preserveAspect = true;
            _bodyImg.rectTransform.sizeDelta = new Vector2(84f, 84f);
            _headImg.gameObject.SetActive(false);
            _leftArmImg.gameObject.SetActive(false);
            _rightArmImg.gameObject.SetActive(false);
            _tailImg.gameObject.SetActive(false);
        }

        /// <summary>Triggers the 4-phase celebratory action rhythm (Anticipation -> Burst -> 40ms Hitstop -> Follow-Through).</summary>
        public void PlayCheerBurst()
        {
            _state = SkeletalAnimState.Anticipation;
            _stateTimer = 0f;
        }

        private void Update()
        {
            if (_bodyBone == null) return;
            float dt = Time.unscaledDeltaTime;
            _stateTimer += dt;

            switch (_state)
            {
                case SkeletalAnimState.Idle:
                    float t = Time.unscaledTime * 3.1f + _idlePhase;
                    float breath = Mathf.Sin(t);
                    _bodyBone.anchoredPosition = new Vector2(0f, 12f + Mathf.Max(0f, breath) * 2.5f);
                    _bodyBone.localScale = new Vector3(1f - breath * 0.035f, 1f + breath * 0.045f, 1f);
                    _bodyBone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * 2.5f);
                    if (_usingMultiPartBones)
                    {
                        _headBone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t + 0.6f) * 6.5f);
                        _leftArmBone.localRotation = Quaternion.Euler(0f, 0f, -14f + Mathf.Sin(t * 1.2f) * 16f);
                        _rightArmBone.localRotation = Quaternion.Euler(0f, 0f, 14f - Mathf.Sin(t * 1.2f) * 16f);
                        _tailBone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.6f) * 18f);
                    }
                    break;

                case SkeletalAnimState.Anticipation: // Phase 1: 0.10s crouch squash wind-up
                    float p1 = Mathf.Clamp01(_stateTimer / 0.10f);
                    _bodyBone.anchoredPosition = new Vector2(0f, Mathf.Lerp(12f, 6f, p1));
                    _bodyBone.localScale = new Vector3(Mathf.Lerp(1f, 1.16f, p1), Mathf.Lerp(1f, 0.84f, p1), 1f);
                    if (_usingMultiPartBones)
                    {
                        _leftArmBone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -38f, p1));
                        _rightArmBone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 38f, p1));
                    }
                    if (_stateTimer >= 0.10f) { _state = SkeletalAnimState.BurstCheer; _stateTimer = 0f; }
                    break;

                case SkeletalAnimState.BurstCheer: // Phase 2: 0.16s upward stretch leap
                    float p2 = Mathf.Clamp01(_stateTimer / 0.16f);
                    _bodyBone.anchoredPosition = new Vector2(0f, Mathf.Lerp(6f, 34f, Mathf.Sin(p2 * Mathf.PI * 0.5f)));
                    _bodyBone.localScale = new Vector3(Mathf.Lerp(1.16f, 0.88f, p2), Mathf.Lerp(0.84f, 1.18f, p2), 1f);
                    if (_usingMultiPartBones)
                    {
                        _headBone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(p2 * Mathf.PI) * 12f);
                        _leftArmBone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-38f, 46f, p2));
                        _rightArmBone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(38f, -46f, p2));
                    }
                    if (_stateTimer >= 0.16f) { _state = SkeletalAnimState.Hitstop; _stateTimer = 0f; }
                    break;

                case SkeletalAnimState.Hitstop: // Phase 3: 45ms peak airborne hitstop hold
                    if (_stateTimer >= 0.045f) { _state = SkeletalAnimState.FollowThrough; _stateTimer = 0f; }
                    break;

                case SkeletalAnimState.FollowThrough: // Phase 4: 0.22s damped elastic landing recovery
                    float p4 = Mathf.Clamp01(_stateTimer / 0.22f);
                    _bodyBone.anchoredPosition = new Vector2(0f, Mathf.Lerp(34f, 12f, p4));
                    float bounce = Mathf.Sin(p4 * Mathf.PI) * 0.08f;
                    _bodyBone.localScale = new Vector3(1f + bounce, 1f - bounce, 1f);
                    if (_stateTimer >= 0.22f) { _state = SkeletalAnimState.Idle; _stateTimer = 0f; }
                    break;
            }
        }

        private static Image CreateBoneImage(Transform parent, string name, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return img;
        }
    }

    /// <summary>
    /// Pragmatic 3D Model Theme Material/Texture Swapper (§四.2):
    /// Reuses 100% of original 3D mesh, skeleton, animations, and colliders when UV/structure supports direct
    /// texture swap; leaves incompatible 3D meshes untouched so they never distort or clip.
    /// </summary>
    public sealed class Buyu3DThemeMaterialSwapper : MonoBehaviour
    {
        public Renderer TargetRenderer;
        public bool SupportsDirectTextureSwap = true;
        public Material DaoQMaterial;
        public Material CocCartoonMaterial;
        public Material NativeOceanMaterial;

        private void OnEnable()
        {
            BuyuThemeManager.Instance.OnThemeOrOrientationChanged += HandleThemeChanged;
            Apply(BuyuThemeManager.Instance.ActiveTheme);
        }

        private void OnDisable()
        {
            BuyuThemeManager.Instance.OnThemeOrOrientationChanged -= HandleThemeChanged;
        }

        private void HandleThemeChanged(ThemeId theme, UiOrientation _) => Apply(theme);

        public void Apply(ThemeId theme)
        {
            if (!SupportsDirectTextureSwap || TargetRenderer == null)
                return;
            Material target = theme switch
            {
                ThemeId.CocCartoon => CocCartoonMaterial,
                ThemeId.Native     => NativeOceanMaterial,
                _                  => DaoQMaterial,
            };
            if (target != null)
                TargetRenderer.sharedMaterial = target;
        }
    }
}
