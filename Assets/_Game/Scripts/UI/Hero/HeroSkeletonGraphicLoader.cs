using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Hero;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.UI
{
    // Gắn skeleton của hero (load modelPrefab qua Addressable) vào SkeletonGraphic. Mỗi loader giữ handle riêng.
    public class HeroSkeletonGraphicLoader : MonoBehaviour
    {
        private const string LogTag = "HeroSkeletonGraphicLoader";

        [SerializeField] private SkeletonGraphic graphic;

        private readonly AddressableHandleCache _cache = new();
        private readonly HashSet<string> _warnedHeroIds = new();

        private SkeletonDataAsset _defaultAsset;
        private bool _defaultPma;
        private bool _defaultTintBlack;
        private bool _defaultMultipleRenderers;
        private Vector2 _defaultScale = Vector2.one;
        private bool _captured;

        public SkeletonGraphic Graphic => graphic;

        private void Awake() => CaptureDefaults();

        private void OnDestroy() => Release();

        public async UniTask<bool> ShowAsync(HeroDataSO hero, float scale, CancellationToken ct)
        {
            CaptureDefaults();
            if (graphic == null || hero == null) return false;

            if (hero.modelPrefab == null || !hero.modelPrefab.RuntimeKeyIsValid())
            {
                WarnOnce(hero, "modelPrefab trống");
                return false;
            }

            var prefab = await _cache.LoadAsync(hero.modelPrefab, ct, LogTag);
            ct.ThrowIfCancellationRequested();

            var source = prefab != null ? prefab.GetComponentInChildren<SkeletonAnimation>(true) : null;
            if (source == null || source.skeletonDataAsset == null)
            {
                WarnOnce(hero, "không lấy được SkeletonAnimation từ modelPrefab");
                _cache.ReleaseAll();
                return false;
            }

            SetSkeleton(source.skeletonDataAsset, source.pmaVertexColors, source.tintBlack);
            _cache.ReleaseAllExcept(hero.modelPrefab.RuntimeKey.ToString());
            ApplySkinAndScale(hero, scale);
            return true;
        }

        public void ShowDefault(HeroDataSO hero, float scale)
        {
            CaptureDefaults();
            if (graphic == null) return;

            SetSkeleton(_defaultAsset, _defaultPma, _defaultTintBlack);
            _cache.ReleaseAll();
            if (hero != null) ApplySkinAndScale(hero, scale);
        }

        public void Release() => _cache.ReleaseAll();

        // Unity UI: 1 CanvasRenderer = 1 texture. Atlas nhiều trang mà để 1 renderer → attachment trang 2 lấy nhầm texture trang 1.
        public static bool NeedsMultipleCanvasRenderers(SkeletonDataAsset asset)
        {
            if (asset == null || asset.atlasAssets == null) return false;
            if (asset.atlasAssets.Length > 1) return true;
            return asset.atlasAssets.Length == 1 && asset.atlasAssets[0] != null && asset.atlasAssets[0].MaterialCount > 1;
        }

        private void CaptureDefaults()
        {
            if (_captured || graphic == null) return;
            _captured = true;
            _defaultAsset = graphic.skeletonDataAsset;
            var settings = graphic.MeshGenerator.settings;
            _defaultPma = settings.pmaVertexColors;
            _defaultTintBlack = settings.tintBlack;
            _defaultMultipleRenderers = graphic.allowMultipleCanvasRenderers;
            var skeleton = graphic.Skeleton;
            if (skeleton != null) _defaultScale = new Vector2(skeleton.ScaleX, skeleton.ScaleY);
        }

        private void SetSkeleton(SkeletonDataAsset asset, bool pma, bool tintBlack)
        {
            if (asset == null) return;
            if (graphic.skeletonDataAsset != asset || graphic.Skeleton == null)
            {
                graphic.skeletonDataAsset = asset;
                // Initialize đọc initialSkinName/startingAnimation của skeleton cũ; tên skin không có trên skeleton mới → Spine ném lỗi.
                graphic.initialSkinName = null;
                graphic.startingAnimation = null;
                graphic.Initialize(true);
            }

            graphic.allowMultipleCanvasRenderers = _defaultMultipleRenderers || NeedsMultipleCanvasRenderers(asset);
            graphic.MeshGenerator.settings.pmaVertexColors = pma;
            graphic.MeshGenerator.settings.tintBlack = tintBlack;
        }

        private void ApplySkinAndScale(HeroDataSO hero, float scale)
        {
            var skeleton = graphic.Skeleton;
            if (skeleton == null) return;

            if (hero.homeSkins != null && hero.homeSkins.Count > 0)
            {
                var combined = new Skin("runtime");
                foreach (var skinName in hero.homeSkins)
                {
                    var skin = skeleton.Data.FindSkin(skinName);
                    if (skin == null)
                    {
                        GameLogger.LogWarning($"[{LogTag}] {hero.heroId}: không có skin '{skinName}'");
                        continue;
                    }
                    combined.AddSkin(skin);
                }

                skeleton.SetSkin(combined);
            }
            else
            {
                skeleton.SetSkin(skeleton.Data.DefaultSkin);
            }

            skeleton.SetSlotsToSetupPose();
            skeleton.ScaleX = _defaultScale.x * scale;
            skeleton.ScaleY = _defaultScale.y * scale;
            graphic.AnimationState?.Apply(skeleton);
        }

        private void WarnOnce(HeroDataSO hero, string message)
        {
            if (_warnedHeroIds.Add(hero.heroId)) GameLogger.LogWarning($"[{LogTag}] {hero.heroId}: {message}");
        }
    }
}
