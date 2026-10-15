using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_KillCombo", menuName = "HeroTower/Relic/Effects/Kill Combo")]
    public class KillComboRelicSO : RelicDataSO
    {
        [SerializeField, Min(1)] private int killsPerTrigger = 4;
        [SerializeField] private float multiplier = 2f;

        public int KillsPerTrigger => killsPerTrigger;
        public float Multiplier => multiplier;

        public override RelicRuntime CreateRuntime() => new KillComboRelic(this);
    }

    public class KillComboRelic : RelicRuntime, IKillRewardModifier, IOnEnemyKilled
    {
        private readonly KillComboRelicSO _data;
        private int _count;

        public KillComboRelic(KillComboRelicSO data) : base(data)
        {
            _data = data;
        }

        public int ModifyKillReward(int value, in KillContext ctx) =>
            _count + 1 == _data.KillsPerTrigger ? RelicMath.Scale(value, _data.Multiplier) : value;

        public void OnEnemyKilled(in KillContext ctx)
        {
            _count++;
            if (_count >= _data.KillsPerTrigger)
                _count = 0;
        }
    }
}
