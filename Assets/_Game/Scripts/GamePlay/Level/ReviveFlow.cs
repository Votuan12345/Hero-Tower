using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Pet;
using HeroTower.Player;

namespace HeroTower.Level
{
    public sealed class ReviveFlow
    {
        private const float FadeDuration = 0.3f;
        private const float FadeDelay = 0.18f;
        private const float PostFadeDelay = 0.25f;

        private CameraController _cameraController;
        private PlayerController _player;
        private GameplayHudGate _hud;
        private LevelTimeUpCutsceneController _timeUpCutscene;

        public bool IsRunning { get; private set; }

        public void Initialize(
            CameraController cameraController,
            PlayerController player,
            GameplayHudGate hud,
            LevelTimeUpCutsceneController timeUpCutscene)
        {
            _cameraController = cameraController;
            _player = player;
            _hud = hud;
            _timeUpCutscene = timeUpCutscene;
        }

        public async UniTask RunAsync(
            LevelLoseReason reason,
            bool resumeMovementAfterTimeout,
            IScreenFader fader,
            CancellationToken token)
        {
            IsRunning = true;

            try
            {
                if (reason == LevelLoseReason.Timeout)
                    await ReviveFromTimeoutAsync(resumeMovementAfterTimeout, fader);
                else
                    await ReviveFromDeathAsync(fader, token);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                IsRunning = false;
            }
        }

        private async UniTask ReviveFromDeathAsync(IScreenFader fader, CancellationToken token)
        {
            int revivePower = _player.StateMachine.DeadState.RevivePower;
            var hasPendingMovement = _player.PendingMoveDestination != null;

            _player.Revive(revivePower);
            _player.SetInputEnabled(false);
            _player.ShowRevivePowerVFX();

            _hud.Unlock(HudLockReason.LevelEnd);

            if (fader != null)
                await fader.FadeOutAsync(FadeDuration, FadeDelay);

            await UniTask.Delay(TimeSpan.FromSeconds(PostFadeDelay), cancellationToken: token);

            _player.ReleaseRangeAttackHold();

            if (hasPendingMovement)
                _player.ResumePendingMovement();
            else
                _player.ResolveCurrentNode();
        }

        public async UniTask RunPetReviveAsync(PetController pet, CancellationToken token)
        {
            IsRunning = true;

            try
            {
                int revivePower = _player.StateMachine.DeadState.RevivePower;
                var hasPendingMovement = _player.PendingMoveDestination != null;

                var revived = false;
                _player.SetPetRevivePowerHidden(true);
                await pet.PlayReviveAsync(_cameraController, token, () =>
                {
                    revived = true;
                    _player.Revive(revivePower);
                    _player.SetInputEnabled(false);
                    _hud.Unlock(HudLockReason.LevelEnd);
                });

                token.ThrowIfCancellationRequested();
                if (!revived) return;

                _player.SetPetRevivePowerHidden(false, animateOnReveal: true);
                _player.ShowRevivePowerVFX();
                pet.ShowPlayerGain(revivePower);

                await UniTask.Delay(TimeSpan.FromSeconds(PostFadeDelay), cancellationToken: token);

                _player.ReleaseRangeAttackHold();

                if (hasPendingMovement)
                    _player.ResumePendingMovement();
                else
                    _player.ResolveCurrentNode();
            }
            finally
            {
                _player.SetPetRevivePowerHidden(false);
                IsRunning = false;
            }
        }

        private async UniTask ReviveFromTimeoutAsync(bool resumeMovement, IScreenFader fader)
        {
            _timeUpCutscene.Cleanup();
            _cameraController?.SnapToFollowTarget();
            _cameraController?.SetInputEnabled(true);

            _player?.SetTimeUpLock(false);
            _hud.Unlock(HudLockReason.TimeUp | HudLockReason.LevelEnd);

            if (fader != null)
                await fader.FadeOutAsync(FadeDuration, FadeDelay);

            if (resumeMovement)
            {
                _player?.PlayMoveVisualOnly();
                _player?.ResumeMovementInPlace();
            }
        }
    }
}
