using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_BoomMaster", menuName = "HeroTower/Relic/Effects/Boom Master")]
    public class BoomMasterRelicSO : RelicDataSO
    {
        public override RelicRuntime CreateRuntime() => new BoomMasterRelic(this);
    }

    // Boom vẫn nổ như cũ, chỉ đảo dấu delta Power (−d → +d) (D14).
    public class BoomMasterRelic : RelicRuntime, IBombValueModifier
    {
        public BoomMasterRelic(BoomMasterRelicSO data) : base(data)
        {
        }

        public int ModifyBombDelta(int delta) => delta < 0 ? -delta : delta;
    }
}
