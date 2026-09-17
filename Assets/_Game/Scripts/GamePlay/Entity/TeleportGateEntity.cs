using System.Collections.Generic;
using System.Linq;
using EPOOutline;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class TeleportGateEntity : BaseEntity
    {
        [SerializeField] private List<Renderer> portalRenders = new();
        [SerializeField] private List<ParticleSystem> colorParticles = new();

        [Header("Floor Pad")]
        [Tooltip("Ban kinh (world unit) quanh node ma Player se duoc lien tuc refresh sorting trong luc di chuyen toi, khong doi den luc arrival moi cap nhat.")]
        [SerializeField] private float floorPadSortingCrossoverRadius = 0f;

        private TeleportGateDataSO _gateData;
        public TeleportGateDataSO GateData => _gateData;

        public override EntityType EntityType => EntityType.TeleportGate;
        public override int Power => 0;

        public int PairId { get; private set; }

        public Vector2 TeleportOffset { get; private set; }

        private bool IsFloorPad =>
            _gateData != null && _gateData.visualMode == TeleportGateDataSO.VisualMode.FloorPad;

        public override bool AlwaysBelowPlayer => IsFloorPad;
        public override float SortingCrossoverRadius => IsFloorPad ? floorPadSortingCrossoverRadius : 0f;

        public void Initialize(EntityDataSO data, MapNode node, int pairId, Vector2 teleportOffset, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, stopOffsetOverride);

            _gateData = data as TeleportGateDataSO;

            PairId = pairId;
            TeleportOffset = teleportOffset;
            MapController.Current?.RegisterEntity(node, this);
        }

        public override void SetFacing(bool faceRight)
        {
            // FloorPad nam phang tren san, khong co huong trai/phai — giu nguyen VFX goc,
            // khong lat de tranh lech tam xoay.
            if (IsFloorPad) return;

            base.SetFacing(faceRight);
        }

        public override void SetOrderSorting(int order)
        {
            if (IsFloorPad)
            {
                SetFlatOrderSorting(order);
                return;
            }

            base.SetOrderSorting(order);
        }

        /// <summary>
        /// FloorPad: khong dung kieu split-theo-do-sau cua ApplyRendererSorting (von danh cho object
        /// co chieu cao that) — moi visual (renderer chinh, portal, VFX xoay) deu nam PHANG tren san,
        /// nen dung chung 1 order duy nhat. AlwaysBelowPlayer da dam bao Player luon de len tren.
        /// </summary>
        private void SetFlatOrderSorting(int order)
        {
            CurrentSortingOrder = order;

            foreach (var ren in renderers)
            {
                if (ren == null) continue;
                ren.sortingLayerName = GameConst.EntitySortingLayer;
                ren.sortingOrder = order;
            }

            foreach (var ren in portalRenders)
            {
                if (ren == null) continue;
                ren.sortingLayerName = GameConst.EntitySortingLayer;
                ren.sortingOrder = order;
            }

            foreach (var ps in colorParticles)
            {
                if (ps == null) continue;
                var psRenderer = ps.GetComponent<Renderer>();
                if (psRenderer == null) continue;

                psRenderer.sortingLayerName = GameConst.EntitySortingLayer;
                psRenderer.sortingOrder = order;
            }

            SetFloorOrderSorting(order);
        }

        public override void SetFloorOrderSorting(int minRendererOrder, int orderInt = 1)
        {
            if (IsFloorPad)
            {
                base.SetFloorOrderSorting(minRendererOrder, orderInt);
                SetPortalsVfxOrderSorting(minRendererOrder + 10, orderInt);
                return;
            }

            SetPortalsVfxOrderSorting(minRendererOrder, orderInt);

            base.SetFloorOrderSorting(minRendererOrder, orderInt + 1);
        }

        private void SetPortalsVfxOrderSorting(int minRendererOrder, int orderInt = 1)
        {
            if (portalRenders == null || portalRenders.Count == 0) return;

            foreach (var ren in portalRenders)
            {
                if (ren == null) continue; 
                ren.sortingLayerName = GameConst.EntitySortingLayer;
                ren.sortingOrder = minRendererOrder - orderInt;
            }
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

        public void ApplyPairVisual(TeleportGateColorSet colorSet)
        {
            for (int i = 0; i < colorParticles.Count; i++)
            {
                var ps = colorParticles[i];
                if (ps == null) continue;

                var main = ps.main;
                main.startColor = colorSet.GetColor(i);
            }
        }
    }
}