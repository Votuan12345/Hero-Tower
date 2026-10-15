using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_WeaponChain", menuName = "HeroTower/Relic/Effects/Weapon Chain")]
    public class WeaponChainRelicSO : RelicDataSO
    {
        [SerializeField] private float multiplier = 1.5f;

        public float Multiplier => multiplier;

        public override RelicRuntime CreateRuntime() => new WeaponChainRelic(this);
    }

    public class WeaponChainRelic : RelicRuntime, IKillRewardModifier, IOnWeaponReceived, IOnEnemyKilled
    {
        private readonly WeaponChainRelicSO _data;
        private bool _armed;

        public WeaponChainRelic(WeaponChainRelicSO data) : base(data)
        {
            _data = data;
        }

        public int ModifyKillReward(int value, in KillContext ctx) =>
            _armed ? RelicMath.Scale(value, _data.Multiplier) : value;

        public void OnWeaponReceived(in WeaponContext ctx) => _armed = true;

        public void OnEnemyKilled(in KillContext ctx) => _armed = false;
    }
}
