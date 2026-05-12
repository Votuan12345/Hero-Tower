using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class BossEntity : EnemyEntity
    {
        // Boss đang demoted → EntityType trả về Enemy để CombatResolver
        // xử lý giống normal bot, không trigger boss defeat event
        public override EntityType EntityType => IsDemoted ? EntityType.Enemy : EntityType.Boss;

        public bool IsDemoted { get; private set; }
        private BossEntityDataSO _bossData;

        // ─── Init ────────────────────────────────────────────────────────────────

        /// <param name="isDemoted">
        /// true  = boss đã bị đánh bại ở level trước, xuất hiện dưới dạng normal bot.
        /// false = boss ở trạng thái đầy sức mạnh.
        /// </param>
        public void Initialize(BossEntityDataSO data, MapNode node, bool isDemoted)
        {
            base.Initialize(data, node);
            _bossData  = data;
            IsDemoted  = isDemoted;
            _power     = isDemoted ? data.demotedPower : data.power;

            ApplyDemotedVisuals();
        }

        // ─── Combat ──────────────────────────────────────────────────────────────

        public override void OnDefeated()
        {
            if (!IsDemoted)
            {
                // Boss thật sự bị tiêu diệt → track để demote ở level sau
                EventBus<BossDefeatedEvent>.Raise(new BossDefeatedEvent
                {
                    BossId     = _bossData.bossId,
                    NodeId     = OccupiedNode?.NodeId,
                    PowerGained = _power
                });
            }
            else
            {
                // Demoted boss → xử lý như enemy thường
                EventBus<EnemyDefeatedEvent>.Raise(new EnemyDefeatedEvent
                {
                    NodeId      = OccupiedNode?.NodeId,
                    PowerGained = _power
                });
            }

            OnRemoved();
            PlayDeathAnimation();
        }

        // ─── Visuals ─────────────────────────────────────────────────────────────

        private void ApplyDemotedVisuals()
        {
            if (!IsDemoted) return;

            // Swap icon nếu có
            if (_bossData.demotedIcon != null)
            {
                var sr = GetComponent<SpriteRenderer>();
                if (sr != null) sr.sprite = _bossData.demotedIcon;
            }

            // TODO: swap animator controller sang demoted version
        }

        protected override void PlayDeathAnimation()
        {
            if (IsDemoted && _bossData.demotedDeathAnimation != null)
            {
                // TODO: play demotedDeathAnimation → callback → return to pool
                gameObject.SetActive(false);
                return;
            }

            base.PlayDeathAnimation();
        }
    }
}
