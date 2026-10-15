using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_LastResort", menuName = "HeroTower/Relic/Effects/Last Resort")]
    public class LastResortRelicSO : RelicDataSO
    {
        [SerializeField] private float costPercent = 50f;

        public float CostPercent => costPercent;

        public override RelicRuntime CreateRuntime() => new LastResortRelic(this);

        public override string FormatDescription(int currentPower)
        {
            if (string.IsNullOrEmpty(description))
                return description;

            return description.Replace("{X}", RelicMath.Scale(currentPower, costPercent / 100f).ToString());
        }

        public override string GetGenericDescription() =>
            string.IsNullOrEmpty(description) ? description : description.Replace("{X}", $"{costPercent}%");
    }

    // Charged: trừ Cost, target chết ngay, reward đi qua kill pipeline (KillSource.LastResort).
    public class LastResortRelic : RelicRuntime, IRelicChargedAction
    {
        private readonly LastResortRelicSO _data;

        public LastResortRelic(LastResortRelicSO data) : base(data)
        {
            _data = data;
        }

        public int Charges { get; private set; } = 1;

        public ChargedOutcome Resolve(int playerPower, int targetPower) =>
            new(RelicMath.Scale(playerPower, _data.CostPercent / 100f), 0, true);

        public void ConsumeCharge() => Charges = 0;
    }
}
