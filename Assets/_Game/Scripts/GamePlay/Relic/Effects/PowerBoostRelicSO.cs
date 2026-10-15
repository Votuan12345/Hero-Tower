using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_PowerBoost", menuName = "HeroTower/Relic/Effects/Power Boost")]
    public class PowerBoostRelicSO : RelicDataSO
    {
        [SerializeField] private float percent = 150f;

        public float Percent => percent;

        public override RelicRuntime CreateRuntime() => new PowerBoostRelic(this);

        public override string FormatDescription(int currentPower)
        {
            if (string.IsNullOrEmpty(description))
                return description;

            return description.Replace("{X}", RelicMath.Scale(currentPower, percent / 100f).ToString());
        }

        public override string GetGenericDescription() =>
            string.IsNullOrEmpty(description) ? description : description.Replace("{X}", $"{percent}%");
    }

    public class PowerBoostRelic : RelicRuntime, IRelicInstantEffect
    {
        private readonly PowerBoostRelicSO _data;

        public PowerBoostRelic(PowerBoostRelicSO data) : base(data)
        {
            _data = data;
        }

        public RelicPowerChange Apply(in RelicActionContext ctx) =>
            new(RelicMath.Scale(ctx.CurrentPower, _data.Percent / 100f));
    }
}
