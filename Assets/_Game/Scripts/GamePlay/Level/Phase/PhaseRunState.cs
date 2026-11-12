using System.Collections.Generic;
using HeroTower.Shared;

namespace HeroTower.Level
{
    // Trạng thái chuỗi phase của 1 Run. Level thường = 1 phase (IsLastPhase ngay từ đầu).
    // Chỉ đọc nextPhases của config phase 1 (root).
    public sealed class PhaseRunState
    {
        private readonly List<LevelConfigSO> _phases = new();

        public PhaseRunState(LevelConfigSO rootConfig)
        {
            RootConfig = rootConfig;
            _phases.Add(rootConfig);

            if (rootConfig?.nextPhases == null)
                return;

            foreach (var phase in rootConfig.nextPhases)
            {
                if (phase != null)
                    _phases.Add(phase);
            }
        }

        public LevelConfigSO RootConfig { get; }
        public IReadOnlyList<LevelConfigSO> Phases => _phases;
        public int PhaseCount => _phases.Count;
        public int CurrentPhaseIndex { get; private set; }
        public LevelConfigSO CurrentConfig => _phases[CurrentPhaseIndex];
        public LevelConfigSO NextConfig => IsLastPhase ? null : _phases[CurrentPhaseIndex + 1];
        public bool IsMultiPhase => PhaseCount > 1;
        public bool IsLastPhase => CurrentPhaseIndex >= PhaseCount - 1;
        public bool IsRescueLevel => _phases.Exists(p => p != null && p.levelType == LevelType.SaveTheGirl);
        public bool IsPhaseCompleted { get; private set; }
        public bool IsTransitioning { get; private set; }

        public bool TryCompletePhase()
        {
            if (IsPhaseCompleted || IsLastPhase)
                return false;

            IsPhaseCompleted = true;
            return true;
        }

        public bool TryBeginTransition()
        {
            if (!IsPhaseCompleted || IsTransitioning || IsLastPhase)
                return false;

            IsTransitioning = true;
            return true;
        }

        // Chỉ gọi sau khi map phase kế đã load xong (spec §6.4).
        public void EnterNextPhase()
        {
            if (IsLastPhase)
                return;

            CurrentPhaseIndex++;
            IsPhaseCompleted = false;
            IsTransitioning = false;
        }

        public void CancelTransition() => IsTransitioning = false;
    }
}
