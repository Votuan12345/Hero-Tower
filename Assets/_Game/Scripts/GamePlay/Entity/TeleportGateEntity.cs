using System.Linq;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class TeleportGateEntity : BaseEntity
    {
        [SerializeField] private bool isOppositeDirection;
        
        public override EntityType EntityType => EntityType.TeleportGate;
        public override int Power => 0;

        public int PairId { get; private set; }

        public void Initialize(EntityDataSO data, MapNode node, int pairId)
        {
            base.Initialize(data);
            PairId = pairId;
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
    }
}