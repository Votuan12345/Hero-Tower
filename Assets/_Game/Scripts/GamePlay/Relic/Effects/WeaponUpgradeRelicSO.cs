using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_WeaponUpgrade", menuName = "HeroTower/Relic/Effects/Weapon Upgrade")]
    public class WeaponUpgradeRelicSO : RelicDataSO
    {
        [SerializeField] private float multiplier = 2f;

        public float Multiplier => multiplier;

        public override RelicRuntime CreateRuntime() => new WeaponUpgradeRelic(this);
    }

    // Weapon đầu tiên mỗi phase (mọi nguồn): Power nhận từ Weapon x2. Weapon Power 0 vẫn dùng lượt (D24).
    public class WeaponUpgradeRelic : RelicRuntime, IItemValueModifier, IRewardRoomPowerModifier, IOnWeaponReceived, IOnPhaseEntered
    {
        private readonly WeaponUpgradeRelicSO _data;
        private bool _usedThisPhase;

        public WeaponUpgradeRelic(WeaponUpgradeRelicSO data) : base(data)
        {
            _data = data;
        }

        public PowerValue ModifyItemValue(PowerValue value, in ItemContext ctx) =>
            !_usedThisPhase && ctx.IsWeapon ? value.Scale(_data.Multiplier) : value;

        public PowerValue ModifyRewardRoomPower(PowerValue value, in RewardRoomContext ctx) =>
            !_usedThisPhase && ctx.IsWeapon ? value.Scale(_data.Multiplier) : value;

        public void OnWeaponReceived(in WeaponContext ctx) => _usedThisPhase = true;

        public void OnPhaseEntered(int phaseIndex) => _usedThisPhase = false;
    }
}
