using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Player;

namespace HeroTower.Level
{
    public sealed class LevelTimeUpFlow
    {
        private const float IdleFailsafeSeconds = 10f;
        private const float PostCutsceneDelay = 0.8f;

        private CameraController _cameraController;
        private PlayerController _player;
        private GameplayHudGate _hud;
        private LevelRunState _run;
        private LevelTimeUpCutsceneController _cutscene;

        public void Initialize(
            CameraController cameraController,
            PlayerController player,
            GameplayHudGate hud,
            LevelRunState run,
            LevelTimeUpCutsceneController cutscene)
        {
            _cameraController = cameraController;
            _player = player;
            _hud = hud;
            _run = run;
            _cutscene = cutscene;
        }

        // true = cutscene hết giờ chạy xong → caller xử lý thua. false = bỏ qua (level đã kết thúc / player chết / bị huỷ), khoá đã được mở lại.
        public async UniTask<bool> RunAsync(LevelConfigSO config, CancellationToken token)
        {
            try
            {
                _player?.SetTimeUpLock(true);
                _cameraController?.SetInputEnabled(false);
                _hud.Lock(HudLockReason.TimeUp);

                _run.SetMovementPausedForTimeout(_player != null && _player.IsMovingAlongPath);

                if (_run.MovementPausedForTimeout)
                {
                    _player?.PauseMovementInPlace();
                }
                else
                {
                    var idleTask = UniTask.WaitUntil(
                        () => _player == null || _player.StateMachine.IsState<PlayerIdleState>(),
                        cancellationToken: token);
                    var failsafeTask = UniTask.Delay(
                        TimeSpan.FromSeconds(IdleFailsafeSeconds),
                        cancellationToken: token);

                    await UniTask.WhenAny(idleTask, failsafeTask);
                }

                if (_run.IsEnded
                    || (_player != null && _player.StateMachine.IsState<PlayerDeadState>()))
                {
                    _player?.SetTimeUpLock(false);
                    _cameraController?.SetInputEnabled(true);
                    _hud.Unlock(HudLockReason.TimeUp);
                    return false;
                }

                _player?.PlayIdleVisualOnly();

                await _cutscene.PlayAsync(config, token);
                await UniTask.Delay(TimeSpan.FromSeconds(PostCutsceneDelay), cancellationToken: token);
                return true;
            }
            catch (OperationCanceledException)
            {
                _cutscene.Cleanup();
                _player?.SetTimeUpLock(false);
                _hud.Unlock(HudLockReason.TimeUp);
                _cameraController?.SetInputEnabled(true);
                return false;
            }
        }
    }
}
