using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Hero;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.UI
{
    public class HomeHeroView : MonoBehaviour
    {
        private const string LogTag = "HomeHeroView";

        [SerializeField] private SkeletonGraphic graphic;
        [SerializeField] private HeroDatabaseSO database;
        [SerializeField] private float specialAnimInterval = 10f;

        private readonly AddressableHandleCache _cache = new();
        private readonly HashSet<string> _warnedHeroIds = new();

        private SkeletonDataAsset _defaultAsset;
        private bool _defaultPma;
        private bool _defaultTintBlack;
        private Vector2 _defaultScale;
        private bool _captured;

        private HeroDataSO _current;
        private HeroDataSO _visual;
        private CancellationTokenSource _loadCts;
        private CancellationTokenSource _animCts;
        private bool _playing;
        private bool _loopSpecial;
        private bool _loading;

        private void Awake() => CaptureDefaults();

        private void OnEnable()
        {
            EventBus<HeroCollectionChangedEvent>.Subscribe(HandleCollectionChanged);
            var equippedId = DataManager.Instance != null ? DataManager.Instance.HeroCollection.EquippedHeroId : null;
            Apply(equippedId);
        }

        private void OnDisable()
        {
            EventBus<HeroCollectionChangedEvent>.Unsubscribe(HandleCollectionChanged);
            if (_loading) _current = null;
            CancelLoad();
        }

        private void OnDestroy()
        {
            CancelLoad();
            StopAnimLoop();
            _cache.ReleaseAll();
        }

        public void Play(bool loopSpecial)
        {
            _playing = true;
            _loopSpecial = loopSpecial;
            RestartAnimation();
        }

        public void Stop()
        {
            _playing = false;
            StopAnimLoop();
        }

        private void HandleCollectionChanged(HeroCollectionChangedEvent evt) => Apply(evt.EquippedHeroId);

        private void Apply(string heroId)
        {
            if (graphic == null || database == null) return;
            var hero = database.FindOrDefault(heroId);
            if (hero == null || hero == _current) return;
            ApplyAsync(hero).Forget();
        }

        private async UniTaskVoid ApplyAsync(HeroDataSO hero)
        {
            CancelLoad();
            _loadCts = new CancellationTokenSource();
            var token = _loadCts.Token;
            _current = hero;
            _loading = true;

            SkeletonAnimation source = null;
            if (hero != database.Default && hero.modelPrefab != null && hero.modelPrefab.RuntimeKeyIsValid())
            {
                GameObject prefab;
                try
                {
                    prefab = await _cache.LoadAsync(hero.modelPrefab, token, LogTag);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                if (token.IsCancellationRequested) return;
                source = prefab != null ? prefab.GetComponentInChildren<SkeletonAnimation>(true) : null;
                if (source == null || source.skeletonDataAsset == null) WarnOnce(hero, "không lấy được SkeletonAnimation từ modelPrefab → dùng hero gốc");
            }
            else if (hero != database.Default)
            {
                WarnOnce(hero, "modelPrefab trống → dùng hero gốc");
            }

            var visual = hero;

            if (source != null && source.skeletonDataAsset != null)
            {
                SetSkeleton(source.skeletonDataAsset, source.pmaVertexColors, source.tintBlack);
                _cache.ReleaseAllExcept(hero.modelPrefab.RuntimeKey.ToString());
            }
            else
            {
                SetSkeleton(_defaultAsset, _defaultPma, _defaultTintBlack);
                _cache.ReleaseAll();
                visual = database.Default != null ? database.Default : hero;
            }

            _loading = false;
            _visual = visual;
            ApplySkinAndScale(visual);
            RestartAnimation();
        }

        private void CaptureDefaults()
        {
            if (_captured || graphic == null) return;
            _captured = true;
            _defaultAsset = graphic.skeletonDataAsset;
            var settings = graphic.MeshGenerator.settings;
            _defaultPma = settings.pmaVertexColors;
            _defaultTintBlack = settings.tintBlack;
            var skeleton = graphic.Skeleton;
            _defaultScale = skeleton != null ? new Vector2(skeleton.ScaleX, skeleton.ScaleY) : Vector2.one;
        }

        private void SetSkeleton(SkeletonDataAsset asset, bool pma, bool tintBlack)
        {
            if (asset == null) return;
            if (graphic.skeletonDataAsset != asset)
            {
                graphic.skeletonDataAsset = asset;
                // Initialize đọc initialSkinName/startingAnimation của skeleton cũ; tên skin không có trên skeleton mới → Spine ném lỗi.
                graphic.initialSkinName = null;
                graphic.startingAnimation = null;
                graphic.Initialize(true);
            }

            graphic.MeshGenerator.settings.pmaVertexColors = pma;
            graphic.MeshGenerator.settings.tintBlack = tintBlack;
        }

        private void ApplySkinAndScale(HeroDataSO hero)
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
            skeleton.ScaleX = _defaultScale.x * hero.homeScale;
            skeleton.ScaleY = _defaultScale.y * hero.homeScale;
            graphic.AnimationState?.Apply(skeleton);
        }

        private void RestartAnimation()
        {
            StopAnimLoop();
            if (!_playing || _visual == null || graphic == null) return;

            SpineAnimationUtility.TryPlayLoop(graphic, _visual.homeIdleAnimation);
            if (!_loopSpecial || string.IsNullOrEmpty(_visual.homeSpecialAnimation)) return;

            _animCts = new CancellationTokenSource();
            LoopSpecialAsync(_visual, _animCts.Token).Forget();
        }

        private async UniTaskVoid LoopSpecialAsync(HeroDataSO hero, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(specialAnimInterval), cancellationToken: token);
                    await SpineAnimationUtility.PlayOneShotAsync(graphic, hero.homeSpecialAnimation, token, hero.homeIdleAnimation);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void WarnOnce(HeroDataSO hero, string message)
        {
            if (_warnedHeroIds.Add(hero.heroId)) GameLogger.LogWarning($"[{LogTag}] {hero.heroId}: {message}");
        }

        private void CancelLoad()
        {
            if (_loadCts == null) return;
            _loadCts.Cancel();
            _loadCts.Dispose();
            _loadCts = null;
        }

        private void StopAnimLoop()
        {
            if (_animCts == null) return;
            _animCts.Cancel();
            _animCts.Dispose();
            _animCts = null;
        }
    }
}
