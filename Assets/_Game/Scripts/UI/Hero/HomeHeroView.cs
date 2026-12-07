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
        [SerializeField] private HeroSkeletonGraphicLoader loader;
        [SerializeField] private HeroDatabaseSO database;
        [SerializeField] private float specialAnimInterval = 10f;

        private HeroDataSO _current;
        private HeroDataSO _visual;
        private CancellationTokenSource _loadCts;
        private CancellationTokenSource _animCts;
        private bool _playing;
        private bool _loopSpecial;
        private bool _loading;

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
            if (graphic == null || loader == null || database == null) return;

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

            var visual = hero;
            var shown = false;
            if (hero != database.Default)
            {
                try
                {
                    shown = await loader.ShowAsync(hero, hero.homeScale, token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }

            if (!shown)
            {
                visual = database.Default != null ? database.Default : hero;
                loader.ShowDefault(visual, visual.homeScale);
            }

            _loading = false;
            _visual = visual;
            RestartAnimation();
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
