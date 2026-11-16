using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Player;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Level
{
    public sealed class LevelTransitionFlow
    {
        private const float LoadingFadeDuration = 0.15f;
        private const float QuickFadeDuration = 0.12f;
        private const float MinLoadingVisibleTime = 2.5f;
        private const float MinQuickFadeVisibleTime = 0.15f;

        private CameraController _cameraController;
        private PlayerController _player;
        private GameplayHudGate _hud;
        private IScreenFader _fader;
        private ILevelLoadingPresenter _loading;

        public void Initialize(CameraController cameraController, PlayerController player, GameplayHudGate hud)
        {
            _cameraController = cameraController;
            _player = player;
            _hud = hud;
        }

        public void SetScreenFader(IScreenFader fader) => _fader = fader;

        public void SetLoadingPresenter(ILevelLoadingPresenter loading) => _loading = loading;

        public async UniTask LoadWithLoadingScreenAsync(
            int levelId, bool playIntro, CancellationToken flowToken,
            Func<int, CancellationToken, UniTask<bool>> loadLevelConfigAsync,
            Func<bool, CancellationToken, UniTask> finishIntroPhaseAsync,
            Action prepareCameraForReveal)
        {
            PrepareLevelTransition();

            await FadeInAsync(LoadingFadeDuration);

            flowToken.ThrowIfCancellationRequested();

            ShowGameplayForLevelLoad();
            _loading?.ShowLoading(levelId);

            await FadeOutAsync(LoadingFadeDuration);

            flowToken.ThrowIfCancellationRequested();

            float loadStartTime = Time.realtimeSinceStartup;
            bool loaded = await loadLevelConfigAsync(levelId, flowToken);
            float loadElapsedTime = Time.realtimeSinceStartup - loadStartTime;

            GameLogger.Log("Await Addressable: " + loadElapsedTime);

            float fadeDelay = Mathf.Max(0f, MinLoadingVisibleTime - loadElapsedTime);
            await DelayRealtimeIfNeeded(fadeDelay, flowToken);

            await FadeInAsync(LoadingFadeDuration);

            flowToken.ThrowIfCancellationRequested();

            _loading?.HideLoading();
            await FinishTransitionAsync(loaded, playIntro, LoadingFadeDuration, flowToken, finishIntroPhaseAsync, prepareCameraForReveal);
        }

        public async UniTask LoadWithQuickFadeAsync(
            int levelId, bool playIntro, CancellationToken flowToken,
            Func<int, CancellationToken, UniTask<bool>> loadLevelConfigAsync,
            Func<bool, CancellationToken, UniTask> finishIntroPhaseAsync,
            Action prepareCameraForReveal)
        {
            PrepareLevelTransition();

            _loading?.HideLoading();

            await FadeInAsync(QuickFadeDuration);

            flowToken.ThrowIfCancellationRequested();

            ShowGameplayForLevelLoad();

            float loadStartTime = Time.realtimeSinceStartup;
            bool loaded = await loadLevelConfigAsync(levelId, flowToken);
            float loadElapsedTime = Time.realtimeSinceStartup - loadStartTime;

            GameLogger.Log("Reload Level: " + loadElapsedTime);

            float fadeDelay = Mathf.Max(0f, MinQuickFadeVisibleTime - loadElapsedTime);
            await DelayRealtimeIfNeeded(fadeDelay, flowToken);

            await FinishTransitionAsync(loaded, playIntro, QuickFadeDuration, flowToken, finishIntroPhaseAsync, prepareCameraForReveal);
        }

        // Multi-Phase: như LoadWithQuickFadeAsync nhưng load theo config phase kế, luôn chơi intro.
        public async UniTask LoadPhaseWithQuickFadeAsync(
            LevelConfigSO config, CancellationToken flowToken,
            Func<LevelConfigSO, CancellationToken, UniTask<bool>> loadPhaseAsync,
            Func<bool, CancellationToken, UniTask> finishIntroPhaseAsync,
            Action prepareCameraForReveal)
        {
            PrepareLevelTransition();

            _loading?.HideLoading();

            await FadeInAsync(QuickFadeDuration);

            flowToken.ThrowIfCancellationRequested();

            ShowGameplayForLevelLoad();

            float loadStartTime = Time.realtimeSinceStartup;
            bool loaded = await loadPhaseAsync(config, flowToken);
            float loadElapsedTime = Time.realtimeSinceStartup - loadStartTime;

            GameLogger.Log("Load Phase: " + loadElapsedTime);

            float fadeDelay = Mathf.Max(0f, MinQuickFadeVisibleTime - loadElapsedTime);
            await DelayRealtimeIfNeeded(fadeDelay, flowToken);

            await FinishTransitionAsync(loaded, true, QuickFadeDuration, flowToken, finishIntroPhaseAsync, prepareCameraForReveal);
        }

        private async UniTask FinishTransitionAsync(
            bool loaded, bool playIntro, float fadeDuration,
            CancellationToken flowToken,
            Func<bool, CancellationToken, UniTask> finishIntroPhaseAsync,
            Action prepareCameraForReveal)
        {
            if (!loaded)
            {
                _player?.UnlockInput(PlayerInputLock.LevelFlow);
                _player?.SetInputEnabled(true);
                _cameraController?.SetInputEnabled(true);
                _hud.Unlock(HudLockReason.GameplayNotReady);

                await FadeOutAsync(fadeDuration);

                return;
            }

            prepareCameraForReveal?.Invoke();

            await FadeOutAsync(fadeDuration);

            flowToken.ThrowIfCancellationRequested();

            await finishIntroPhaseAsync(playIntro, flowToken);
        }

        private void PrepareLevelTransition()
        {
            _player?.LockInput(PlayerInputLock.LevelFlow);
            _cameraController?.SetInputEnabled(false);
            _hud.Lock(HudLockReason.LevelLoading | HudLockReason.GameplayNotReady);
            _hud.ShowHiddenLayout();
        }

        private void ShowGameplayForLevelLoad()
        {
            _loading?.ShowGameplayScreen();
            _hud.ShowHiddenLayout();
        }

        private UniTask FadeInAsync(float duration) =>
            _fader != null ? _fader.FadeInAsync(duration, 0f) : UniTask.CompletedTask;

        private UniTask FadeOutAsync(float duration) =>
            _fader != null ? _fader.FadeOutAsync(duration, 0f) : UniTask.CompletedTask;

        private static async UniTask DelayRealtimeIfNeeded(float delay, CancellationToken token)
        {
            if (delay <= 0f) return;

            await UniTask.Delay(
                TimeSpan.FromSeconds(delay),
                ignoreTimeScale: true,
                cancellationToken: token);
        }
    }
}