using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Player;
using HeroTower.Shared;
using HeroTower.UI;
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

        public void Initialize(CameraController cameraController, PlayerController player)
        {
            _cameraController = cameraController;
            _player = player;
        }

        public async UniTask LoadWithLoadingScreenAsync(
            int levelId, bool playIntro, CancellationToken flowToken,
            Func<int, CancellationToken, UniTask<bool>> loadLevelConfigAsync,
            Func<bool, CancellationToken, UniTask> finishIntroPhaseAsync,
            Action prepareCameraForReveal)
        {
            PrepareLevelTransition();

            var ui = UIManager.Instance;
            var fadeUI = ui.FadeUI;

            if (fadeUI != null)
                await fadeUI.FadeInAsync(duration: LoadingFadeDuration);

            flowToken.ThrowIfCancellationRequested();

            ShowGameplayForLevelLoad();
            ui.ShowLoadingLevel(levelId);

            if (fadeUI != null)
                await fadeUI.FadeOutAsync(duration: LoadingFadeDuration);

            flowToken.ThrowIfCancellationRequested();

            float loadStartTime = Time.realtimeSinceStartup;
            bool loaded = await loadLevelConfigAsync(levelId, flowToken);
            float loadElapsedTime = Time.realtimeSinceStartup - loadStartTime;

            GameLogger.Log("Await Addressable: " + loadElapsedTime);

            float fadeDelay = Mathf.Max(0f, MinLoadingVisibleTime - loadElapsedTime);
            await DelayRealtimeIfNeeded(fadeDelay, flowToken);

            if (fadeUI != null)
                await fadeUI.FadeInAsync(duration: LoadingFadeDuration);

            flowToken.ThrowIfCancellationRequested();

            ui.HideLoadingLevel();
            await FinishTransitionAsync(loaded, playIntro, fadeUI, LoadingFadeDuration, flowToken, finishIntroPhaseAsync, prepareCameraForReveal);
        }

        public async UniTask LoadWithQuickFadeAsync(
            int levelId, bool playIntro, CancellationToken flowToken,
            Func<int, CancellationToken, UniTask<bool>> loadLevelConfigAsync,
            Func<bool, CancellationToken, UniTask> finishIntroPhaseAsync,
            Action prepareCameraForReveal)
        {
            PrepareLevelTransition();

            var ui = UIManager.Instance;
            var fadeUI = ui.FadeUI;
            ui.HideLoadingLevel();

            if (fadeUI != null)
                await fadeUI.FadeInAsync(duration: QuickFadeDuration);

            flowToken.ThrowIfCancellationRequested();

            ShowGameplayForLevelLoad();

            float loadStartTime = Time.realtimeSinceStartup;
            bool loaded = await loadLevelConfigAsync(levelId, flowToken);
            float loadElapsedTime = Time.realtimeSinceStartup - loadStartTime;

            GameLogger.Log("Reload Level: " + loadElapsedTime);

            float fadeDelay = Mathf.Max(0f, MinQuickFadeVisibleTime - loadElapsedTime);
            await DelayRealtimeIfNeeded(fadeDelay, flowToken);

            await FinishTransitionAsync(loaded, playIntro, fadeUI, QuickFadeDuration, flowToken, finishIntroPhaseAsync, prepareCameraForReveal);
        }

        // Multi-Phase: như LoadWithQuickFadeAsync nhưng load theo config phase kế, luôn chơi intro.
        public async UniTask LoadPhaseWithQuickFadeAsync(
            LevelConfigSO config, CancellationToken flowToken,
            Func<LevelConfigSO, CancellationToken, UniTask<bool>> loadPhaseAsync,
            Func<bool, CancellationToken, UniTask> finishIntroPhaseAsync,
            Action prepareCameraForReveal)
        {
            PrepareLevelTransition();

            var ui = UIManager.Instance;
            var fadeUI = ui.FadeUI;
            ui.HideLoadingLevel();

            if (fadeUI != null)
                await fadeUI.FadeInAsync(duration: QuickFadeDuration);

            flowToken.ThrowIfCancellationRequested();

            ShowGameplayForLevelLoad();

            float loadStartTime = Time.realtimeSinceStartup;
            bool loaded = await loadPhaseAsync(config, flowToken);
            float loadElapsedTime = Time.realtimeSinceStartup - loadStartTime;

            GameLogger.Log("Load Phase: " + loadElapsedTime);

            float fadeDelay = Mathf.Max(0f, MinQuickFadeVisibleTime - loadElapsedTime);
            await DelayRealtimeIfNeeded(fadeDelay, flowToken);

            await FinishTransitionAsync(loaded, true, fadeUI, QuickFadeDuration, flowToken, finishIntroPhaseAsync, prepareCameraForReveal);
        }

        private async UniTask FinishTransitionAsync(
            bool loaded, bool playIntro, FadeUI fadeUI, float fadeDuration,
            CancellationToken flowToken,
            Func<bool, CancellationToken, UniTask> finishIntroPhaseAsync,
            Action prepareCameraForReveal)
        {
            if (!loaded)
            {
                _player?.SetInputEnabled(true);
                _cameraController?.SetInputEnabled(true);
                LevelIntroFlow.SetRelicTabInteractable(true);

                if (fadeUI != null)
                    await fadeUI.FadeOutAsync(duration: fadeDuration);

                return;
            }

            prepareCameraForReveal?.Invoke();

            if (fadeUI != null)
                await fadeUI.FadeOutAsync(duration: fadeDuration);

            flowToken.ThrowIfCancellationRequested();

            await finishIntroPhaseAsync(playIntro, flowToken);
        }

        private void PrepareLevelTransition()
        {
            _player?.SetInputEnabled(false);
            _cameraController?.SetInputEnabled(false);
            LevelIntroFlow.SetRelicTabInteractable(false);
            UIManager.Instance?.InGameUI?.SetIntroFadeMode();
        }

        private static void ShowGameplayForLevelLoad()
        {
            UIManager.Instance?.ShowGameplay(hideLoading: false);
            UIManager.Instance?.InGameUI?.SetIntroFadeMode();
        }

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