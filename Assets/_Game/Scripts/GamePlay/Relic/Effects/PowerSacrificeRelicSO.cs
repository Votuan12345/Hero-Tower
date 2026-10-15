using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_PowerSacrifice", menuName = "HeroTower/Relic/Effects/Power Sacrifice")]
    public class PowerSacrificeRelicSO : RelicDataSO
    {
        [SerializeField] private float costPercent = 20f;
        [SerializeField] private float targetPowerPercent = 50f;

        public float CostPercent => costPercent;
        public float TargetPowerPercent => targetPowerPercent;

        public override RelicRuntime CreateRuntime() => new PowerSacrificeRelic(this);

        public override string FormatDescription(int currentPower)
        {
            if (string.IsNullOrEmpty(description))
                return description;

            return description.Replace("{X}", RelicMath.Scale(currentPower, costPercent / 100f).ToString());
        }

        public override string GetGenericDescription() =>
            string.IsNullOrEmpty(description) ? description : description.Replace("{X}", $"{costPercent}%");
    }

    // Tự động khi nhận (D26): player trừ Cost (caller clamp ≥ 1), enemy trên node có vòng sáng còn 50% (≥ 1).
    public class PowerSacrificeRelic : RelicRuntime, IRelicInstantEffect, IRelicEnemyPowerEffect
    {
        private readonly PowerSacrificeRelicSO _data;

        public PowerSacrificeRelic(PowerSacrificeRelicSO data) : base(data)
        {
            _data = data;
        }

        public RelicPowerChange Apply(in RelicActionContext ctx) =>
            new(-RelicMath.Scale(ctx.CurrentPower, _data.CostPercent / 100f));

        public int ModifyEnemyPower(int power) =>
            Mathf.Max(1, RelicMath.Scale(power, _data.TargetPowerPercent / 100f));
    }
}
