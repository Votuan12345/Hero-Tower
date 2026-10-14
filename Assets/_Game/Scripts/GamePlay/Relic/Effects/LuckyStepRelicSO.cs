using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_LuckyStep", menuName = "HeroTower/Relic/Effects/Lucky Step")]
    public class LuckyStepRelicSO : RelicDataSO
    {
        [SerializeField, Min(1)] private int nodesPerTrigger = 5;
        [SerializeField] private float multiplier = 2f;

        public int NodesPerTrigger => nodesPerTrigger;
        public float Multiplier => multiplier;

        public override RelicRuntime CreateRuntime() => new LuckyStepRelic(this);
    }

    // Node cộng/trừ Power thứ N (kill có điểm, Item, Reward Room): x2 mọi giá trị Power của node đó, rồi reset.
    public class LuckyStepRelic : RelicRuntime, IKillRewardModifier, IItemValueModifier, IRewardRoomPowerModifier,
        IOnEnemyKilled, IOnNodePowerEffect
    {
        private readonly LuckyStepRelicSO _data;
        private int _count;

        public LuckyStepRelic(LuckyStepRelicSO data) : base(data)
        {
            _data = data;
        }

        private bool IsLuckyNext => _count + 1 == _data.NodesPerTrigger;

        public int ModifyKillReward(int value, in KillContext ctx) =>
            IsLuckyNext ? RelicMath.Scale(value, _data.Multiplier) : value;

        public PowerValue ModifyItemValue(PowerValue value, in ItemContext ctx) =>
            IsLuckyNext ? value.Scale(_data.Multiplier) : value;

        public PowerValue ModifyRewardRoomPower(PowerValue value, in RewardRoomContext ctx) =>
            IsLuckyNext ? value.Scale(_data.Multiplier) : value;

        public void OnEnemyKilled(in KillContext ctx) => Advance();

        public void OnNodePowerEffect(in NodeContext ctx) => Advance();

        private void Advance()
        {
            _count++;
            if (_count >= _data.NodesPerTrigger)
                _count = 0;
        }
    }
}
