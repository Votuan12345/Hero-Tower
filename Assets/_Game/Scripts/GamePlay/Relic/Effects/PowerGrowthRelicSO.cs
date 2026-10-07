using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_PowerGrowth", menuName = "HeroTower/Relic/Effects/Power Growth")]
    public class PowerGrowthRelicSO : RelicDataSO
    {
        [SerializeField, Min(0)] private int baseBonus = 10;
        [SerializeField, Min(1)] private int maxKills = 5;

        public int BaseBonus => baseBonus;
        public int MaxKills => maxKills;

        public override RelicRuntime CreateRuntime() => new PowerGrowthRelic(this);

        public override int InitialCounter => maxKills;
    }

    // Kill thứ n (1..maxKills): reward += baseBonus · 2^(n−1).
    public class PowerGrowthRelic : RelicRuntime, IKillRewardModifier, IOnEnemyKilled, IRelicDescriptionCounter
    {
        public int DescriptionCounter => Mathf.Max(0, _data.MaxKills - _kills);

        private readonly PowerGrowthRelicSO _data;
        private int _kills;

        public PowerGrowthRelic(PowerGrowthRelicSO data) : base(data)
        {
            _data = data;
        }

        public int ModifyKillReward(int value, in KillContext ctx) =>
            _kills < _data.MaxKills ? value + (_data.BaseBonus << _kills) : value;

        public void OnEnemyKilled(in KillContext ctx)
        {
            if (_kills < _data.MaxKills)
                _kills++;
        }
    }
}
