using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_FirstBlood", menuName = "HeroTower/Relic/Effects/First Blood")]
    public class FirstBloodRelicSO : RelicDataSO
    {
        [SerializeField] private float multiplier = 2f;

        public float Multiplier => multiplier;

        public override RelicRuntime CreateRuntime() => new FirstBloodRelic(this);
    }

    public class FirstBloodRelic : RelicRuntime, IKillRewardModifier, IOnEnemyKilled, IOnPhaseEntered
    {
        private readonly FirstBloodRelicSO _data;
        private bool _usedThisPhase;

        public FirstBloodRelic(FirstBloodRelicSO data) : base(data)
        {
            _data = data;
        }

        public int ModifyKillReward(int value, in KillContext ctx) =>
            _usedThisPhase ? value : RelicMath.Scale(value, _data.Multiplier);

        public void OnEnemyKilled(in KillContext ctx) => _usedThisPhase = true;

        public void OnPhaseEntered(int phaseIndex) => _usedThisPhase = false;
    }
}
