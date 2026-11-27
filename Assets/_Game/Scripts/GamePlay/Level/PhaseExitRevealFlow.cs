using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Shared;

namespace HeroTower.Level
{
    public sealed class PhaseExitRevealFlow
    {
        private const float GoalDoneFailsafeSeconds = 10f;

        private PlayerController _player;
        private LevelRunState _run;
        private PhaseDoorTutorialManager _phaseDoorTutorial;
        private PetTrialCutscene _petTrial;

        public bool IsRunning { get; private set; }

        public void Initialize(PlayerController player, LevelRunState run, PhaseDoorTutorialManager phaseDoorTutorial,
            PetTrialCutscene petTrial)
        {
            _player = player;
            _run = run;
            _phaseDoorTutorial = phaseDoorTutorial;
            _petTrial = petTrial;
        }

        public async UniTask RunAsync(int levelId, int phaseIndex, CancellationToken ct)
        {
            IsRunning = true;

            try
            {
                await UniTask.Yield(ct);

                // Boss: event raise giữa PlayerAttackState → chờ về Idle.
                // Princess / End Room: state không tự về Idle → dùng cờ do handler đặt.
                var goalDone = UniTask.WaitUntil(
                    () => _run.PhaseGoalSequenceDone
                          || _player == null
                          || _player.StateMachine.IsState<PlayerIdleState>(),
                    cancellationToken: ct);
                var failsafe = UniTask.Delay(TimeSpan.FromSeconds(GoalDoneFailsafeSeconds), cancellationToken: ct);
                await UniTask.WhenAny(goalDone, failsafe);

                if (_player == null || _player.StateMachine.IsState<PlayerDeadState>())
                    return;

                var camera = _player.CameraController;
                camera?.RestoreGoalZoomAsync(ct).SuppressCancellationThrow().Forget();

                var door = FindPhaseExitDoor();
                if (door != null && _petTrial != null && _petTrial.HasPending(levelId, phaseIndex))
                    await _petTrial.PlayAsync(door, ct); // chạy trước tutorial cửa / camera reveal

                if (door == null)
                {
                    GameLogger.LogError($"[PhaseExitRevealFlow] Phase {phaseIndex + 1}: không tìm thấy cửa thoát phase (DoorDataSO.isPhaseExit).");
                    camera?.SetInputEnabled(true);
                }
                else if (_phaseDoorTutorial != null && _phaseDoorTutorial.HasPendingTutorial(phaseIndex))
                {
                    // Có tutorial cửa: bỏ camera reveal, tutorial tự focus cửa 1 lần (tránh lia đi lia về).
                    door.Open();
                    _player.ResumeAfterPhaseGoal();
                    await _phaseDoorTutorial.PlayAsync(door, ct); // finally tự mở lại input player/camera/HUD
                    return;
                }
                else
                    await _player.RevealPhaseExitAsync(door, ct);

                ct.ThrowIfCancellationRequested();

                _player.ResumeAfterPhaseGoal();
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                IsRunning = false;
            }
        }

        private static DoorEntity FindPhaseExitDoor()
        {
            var map = MapController.Current;
            if (map == null) return null;

            foreach (var node in map.GetAllNodes())
            {
                if (node == null) continue;

                foreach (var entity in node.BaseEntities)
                {
                    if (entity is DoorEntity { IsPhaseExit: true } door)
                        return door;
                }
            }

            return null;
        }
    }
}
