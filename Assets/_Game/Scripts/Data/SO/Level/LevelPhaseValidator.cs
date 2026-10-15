using System.Collections.Generic;

namespace HeroTower.Level
{
    public enum PhaseIssueSeverity
    {
        Warning,
        Error
    }

    public readonly struct PhaseValidationIssue
    {
        public readonly PhaseIssueSeverity Severity;
        public readonly string Message;

        public PhaseValidationIssue(PhaseIssueSeverity severity, string message)
        {
            Severity = severity;
            Message = message;
        }
    }

    // Validate chuỗi phase (spec Multi-Phase §4.3). Thuần, dùng cho Odin InfoBox + test.
    public static class LevelPhaseValidator
    {
        public const int MaxNextPhases = 2;

        public static List<PhaseValidationIssue> Validate(LevelConfigSO root)
        {
            var issues = new List<PhaseValidationIssue>();
            if (root == null)
                return issues;

            var phases = new List<LevelConfigSO> { root };
            var next = root.nextPhases;

            if (next != null)
            {
                if (next.Count > MaxNextPhases)
                    Error(issues, $"Tối đa {MaxNextPhases + 1} phase, đang có {next.Count + 1}.");

                for (int i = 0; i < next.Count; i++)
                {
                    var phase = next[i];
                    int phaseNumber = i + 2;

                    if (phase == null) { Error(issues, $"Phase {phaseNumber}: config trống."); continue; }
                    if (phase == root) { Error(issues, $"Phase {phaseNumber}: trỏ về chính config phase 1."); continue; }
                    if (phases.Contains(phase)) { Error(issues, $"Phase {phaseNumber}: '{phase.name}' bị trùng."); continue; }
                    if (phase.nextPhases is { Count: > 0 })
                        Error(issues, $"Phase {phaseNumber}: '{phase.name}' không được có nextPhases (chỉ đặt trên phase 1).");

                    phases.Add(phase);
                }
            }

            for (int i = 0; i < phases.Count; i++)
            {
                var phase = phases[i];
                bool isLast = i == phases.Count - 1;
                int exits = CountPhaseExitDoors(phase);

                if (!isLast && exits != 1)
                    Error(issues, $"Phase {i + 1} ('{phase.name}'): cần đúng 1 cửa thoát phase, đang có {exits}.");
                else if (isLast && exits > 0)
                    Error(issues, $"Phase {i + 1} ('{phase.name}') là phase cuối nhưng có cửa thoát phase.");

                if (HasExitDoorWithTriggers(phase))
                    issues.Add(new PhaseValidationIssue(PhaseIssueSeverity.Warning,
                        $"Phase {i + 1} ('{phase.name}'): cửa thoát phase có requiredTriggerIds — sẽ bị bỏ qua."));
            }

            return issues;
        }

        public static int CountPhaseExitDoors(LevelConfigSO config)
        {
            int count = 0;
            ForEachExitDoor(config, _ => count++);
            return count;
        }

        private static bool HasExitDoorWithTriggers(LevelConfigSO config)
        {
            bool found = false;
            ForEachExitDoor(config, entry => found |= entry.requiredTriggerIds is { Count: > 0 });
            return found;
        }

        private static void ForEachExitDoor(LevelConfigSO config, System.Action<EntityEntry> action)
        {
            if (config?.spawnConfigs == null) return;

            foreach (var spawn in config.spawnConfigs)
            {
                if (spawn?.entities == null) continue;

                foreach (var entry in spawn.entities)
                {
                    if (entry?.data is DoorDataSO { isPhaseExit: true })
                        action(entry);
                }
            }
        }

        private static void Error(List<PhaseValidationIssue> issues, string message) =>
            issues.Add(new PhaseValidationIssue(PhaseIssueSeverity.Error, message));
    }
}
