using HeroTower.Editor.LevelGenerator;
using HeroTower.Editor.PowerBalancer;
using HeroTower.Shared;
using NUnit.Framework;
using static HeroTower.Tests.PowerBalancer.BalanceTestLevels;

namespace HeroTower.Tests.LevelGenerator
{
    public class GenScorerTests
    {
        private static BalanceConfigSO Config() => LevelGeneratorConfigSO.LoadDefault().balanceConfig;

        // start 10 → enemy 5 → boss 12.
        private static BalanceLevel Trivial()
        {
            var phase = Phase(0, LevelType.Boss);
            Add(phase, "a", Enemy(5));
            Add(phase, "boss", Boss(12));
            Chain(phase, "s", "a", "boss");
            return MakeLevel(10, phase);
        }

        [Test]
        public void Formula_MatchesPython()
        {
            Assert.AreEqual(0, GenScorer.Formula(1, 1, 1, 1.3f));
            Assert.AreEqual(100, GenScorer.Formula(0, 0, 0, null));
            Assert.AreEqual(40, GenScorer.Formula(1, 1, 0.5f, 1.0f));
        }

        [Test]
        public void Evaluate_TrivialLevelWins()
        {
            var score = GenScorer.Evaluate(Trivial(), Config(), 20);
            Assert.AreEqual(1f, score.WinSensible);
            Assert.AreEqual(15, score.ArrivalMin["0:boss"]);
            Assert.AreEqual(15, score.ArrivalMedian["0:boss"]);
            Assert.AreEqual(15f / 12f, score.Margin.Value, 1e-4f);
        }

        [Test]
        public void Evaluate_IsDeterministic()
        {
            var a = GenScorer.Evaluate(Trivial(), Config(), 30);
            var b = GenScorer.Evaluate(Trivial(), Config(), 30);
            Assert.AreEqual(a.Score, b.Score);
            Assert.AreEqual(a.WinRandom, b.WinRandom);
        }
    }
}
