using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_ItemAmplifier", menuName = "HeroTower/Relic/Effects/Item Amplifier")]
    public class ItemAmplifierRelicSO : RelicDataSO
    {
        [SerializeField] private float multiplier = 1.5f;

        public float Multiplier => multiplier;

        public override RelicRuntime CreateRuntime() => new ItemAmplifierRelic(this);
    }

    public class ItemAmplifierRelic : RelicRuntime, IItemValueModifier
    {
        private readonly ItemAmplifierRelicSO _data;

        public ItemAmplifierRelic(ItemAmplifierRelicSO data) : base(data)
        {
            _data = data;
        }

        public PowerValue ModifyItemValue(PowerValue value, in ItemContext ctx) => value.Scale(_data.Multiplier);
    }
}
