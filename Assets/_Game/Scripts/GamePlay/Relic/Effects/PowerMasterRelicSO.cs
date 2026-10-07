using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_PowerMaster", menuName = "HeroTower/Relic/Effects/Power Master")]
    public class PowerMasterRelicSO : RelicDataSO
    {
        [Tooltip("% cộng thêm cho kill thứ 1, 2, 3… của mỗi phase.")]
        [SerializeField] private float[] percents = { 10f, 20f, 30f };

        public float[] Percents => percents;

        public override RelicRuntime CreateRuntime() => new PowerMasterRelic(this);

        public override int InitialCounter => percents != null ? percents.Length : 0;
    }

    public class PowerMasterRelic : RelicRuntime, IKillRewardModifier, IOnEnemyKilled, IOnPhaseEntered,
        IRelicDescriptionCounter
    {
        public int DescriptionCounter => Mathf.Max(0, _data.InitialCounter - _kills);

        private readonly PowerMasterRelicSO _data;
        private int _kills;

        public PowerMasterRelic(PowerMasterRelicSO data) : base(data)
        {
            _data = data;
        }

        public int ModifyKillReward(int value, in KillContext ctx)
        {
            var percents = _data.Percents;
            if (percents == null || _kills >= percents.Length)
                return value;

            return value + RelicMath.Scale(value, percents[_kills] / 100f);
        }

        public void OnEnemyKilled(in KillContext ctx) => _kills++;

        public void OnPhaseEntered(int phaseIndex) => _kills = 0;
    }
}
