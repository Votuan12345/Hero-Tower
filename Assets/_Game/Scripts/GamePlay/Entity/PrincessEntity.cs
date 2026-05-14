using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;

namespace HeroTower.Entities
{
    /// <summary>
    /// Princess/Girl cần được giải cứu trong SaveTheGirl level.
    /// Power = 0 — không có combat, chỉ block đường đi.
    /// Khi player đến node → trigger Rescue → GameManager check win condition.
    /// </summary>
    public class PrincessEntity : BaseEntity
    {
        public override EntityType EntityType => EntityType.Princess;
        public override int Power => 0;

        // ─── Init ────────────────────────────────────────────────────────────────

        public void Initialize(PrincessDataSO data, MapNode node)
        {
            base.Initialize(data);
            
            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
        }

        // ─── Rescue ──────────────────────────────────────────────────────────────

        /// <summary>Gọi bởi PlayerController khi player đến node của princess.</summary>
        public void Rescue()
        {
            if (!IsActive) return;

            EventBus<PrincessRescuedEvent>.Raise(new PrincessRescuedEvent
            {
                NodeId = OccupiedNode?.NodeId
            });

            OnRemoved();
            PlayRescueAnimation();
        }

        private void PlayRescueAnimation()
        {
            // TODO: play rescue anim → return to ObjectPool
            gameObject.SetActive(false);
        }
    }
}
