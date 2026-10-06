using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_RiskRebound", menuName = "HeroTower/Relic/Effects/Risk Rebound")]
    public class RiskReboundRelicSO : RelicDataSO
    {
        [SerializeField] private float multiplier = 2f;

        public float Multiplier => multiplier;

        public override RelicRuntime CreateRuntime() => new RiskReboundRelic(this);
    }

    // Negative Item thực sự trừ Power → kill tiếp theo x2.
    public class RiskReboundRelic : RelicRuntime, IKillRewardModifier, IOnItemApplied, IOnEnemyKilled
    {
        private readonly RiskReboundRelicSO _data;
        private bool _armed;

        public RiskReboundRelic(RiskReboundRelicSO data) : base(data)
        {
            _data = data;
        }

        public int ModifyKillReward(int value, in KillContext ctx) =>
            _armed ? RelicMath.Scale(value, _data.Multiplier) : value;

        public void OnItemApplied(in ItemAppliedContext ctx)
        {
            if (ctx.IsNegative && ctx.AppliedDelta < 0)
                _armed = true;
        }

        public void OnEnemyKilled(in KillContext ctx) => _armed = false;
    }
}
