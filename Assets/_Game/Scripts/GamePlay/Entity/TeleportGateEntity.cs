using System.Linq;
using EPOOutline;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class TeleportGateEntity : BaseEntity
    {
        [SerializeField] private bool isOppositeDirection;
        [SerializeField] private Outlinable outlinable;
        
        public override EntityType EntityType => EntityType.TeleportGate;
        public override int Power => 0;

        public int PairId { get; private set; }
        
        public Vector2 TeleportOffset { get; private set; }
        
        public void Initialize(EntityDataSO data, MapNode node, int pairId, Vector2 teleportOffset)
        {
            base.Initialize(data);
            PairId = pairId;
            TeleportOffset = teleportOffset;
            MapController.Current?.RegisterEntity(node, this);
        }
        
        public TeleportGateEntity FindPartner()
        {
            if (PairId < 0 || MapController.Current == null)
                return null;

            foreach (var node in MapController.Current.GetAllNodes())
            {
                var gate = node.Entities.OfType<TeleportGateEntity>()
                    .FirstOrDefault(g => g != this && g.PairId == PairId);
                if (gate != null)
                    return gate;
            }

            return null;
        }

        public override void SetFacing(bool faceRight)
        {
            bool isDirection = faceRight;
            if(isOppositeDirection) isDirection = !isDirection;
            base.SetFacing(isDirection);
        }

        public override void SetOutline(bool enabled)
        {
            if(outlinable.enabled != enabled) outlinable.enabled = enabled;
            base.SetOutline(enabled);
        }
    }
}