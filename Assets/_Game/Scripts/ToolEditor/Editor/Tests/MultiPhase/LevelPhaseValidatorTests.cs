using System.Collections.Generic;
using System.Linq;
using HeroTower.Level;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.MultiPhase
{
    public class LevelPhaseValidatorTests
    {
        private static EntityEntry Door(bool exit, params int[] triggers)
        {
            var data = ScriptableObject.CreateInstance<DoorDataSO>();
            data.isPhaseExit = exit;
            return new EntityEntry { data = data, requiredTriggerIds = new List<int>(triggers) };
        }

        private static LevelConfigSO Cfg(int exitDoors, params LevelConfigSO[] next)
        {
            var c = ScriptableObject.CreateInstance<LevelConfigSO>();
            c.spawnConfigs = new List<NodeSpawnConfig>();
            for (int i = 0; i < exitDoors; i++)
                c.spawnConfigs.Add(new NodeSpawnConfig { nodeId = "d" + i, entities = new List<EntityEntry> { Door(true) } });
            c.nextPhases = new List<LevelConfigSO>(next);
            return c;
        }

        private static void AssertHasError(List<PhaseValidationIssue> issues) =>
            Assert.IsTrue(issues.Any(i => i.Severity == PhaseIssueSeverity.Error), "expected an Error issue");

        [Test] public void NormalLevel_NoIssues() => Assert.IsEmpty(LevelPhaseValidator.Validate(Cfg(0)));

        [Test] public void NormalDoorOnly_NoIssues()
        {
            var c = Cfg(0);
            c.spawnConfigs.Add(new NodeSpawnConfig { nodeId = "lever-door", entities = new List<EntityEntry> { Door(false, 1) } });
            Assert.IsEmpty(LevelPhaseValidator.Validate(c));
        }

        [Test] public void ValidThreePhases_NoIssues() => Assert.IsEmpty(LevelPhaseValidator.Validate(Cfg(1, Cfg(1), Cfg(0))));

        [Test] public void MissingExitOnPhase2_Error() => AssertHasError(LevelPhaseValidator.Validate(Cfg(1, Cfg(0), Cfg(0))));

        [Test] public void TwoExitsOnPhase1_Error() => AssertHasError(LevelPhaseValidator.Validate(Cfg(2, Cfg(0))));

        [Test] public void ExitOnLastPhase_Error() => AssertHasError(LevelPhaseValidator.Validate(Cfg(1, Cfg(1))));

        [Test] public void NestedNextPhases_Error() => AssertHasError(LevelPhaseValidator.Validate(Cfg(1, Cfg(1, Cfg(0)))));

        [Test]
        public void NullOrSelfOrDuplicate_Error()
        {
            AssertHasError(LevelPhaseValidator.Validate(Cfg(1, new LevelConfigSO[] { null })));

            var self = Cfg(1); self.nextPhases.Add(self);
            AssertHasError(LevelPhaseValidator.Validate(self));

            var p = Cfg(1);
            AssertHasError(LevelPhaseValidator.Validate(Cfg(1, p, p)));
        }

        [Test] public void MoreThanThreePhases_Error() => AssertHasError(LevelPhaseValidator.Validate(Cfg(1, Cfg(1), Cfg(1), Cfg(0))));

        [Test]
        public void ExitDoorWithTriggers_Warning()
        {
            var root = Cfg(0, Cfg(0));
            root.spawnConfigs.Add(new NodeSpawnConfig { nodeId = "exit", entities = new List<EntityEntry> { Door(true, 3) } });
            var issues = LevelPhaseValidator.Validate(root);
            Assert.IsTrue(issues.Any(i => i.Severity == PhaseIssueSeverity.Warning));
            Assert.IsFalse(issues.Any(i => i.Severity == PhaseIssueSeverity.Error));
        }
    }
}
