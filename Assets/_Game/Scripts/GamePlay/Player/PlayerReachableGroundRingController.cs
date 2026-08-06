using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerReachableGroundRingController : MonoBehaviour
    {
        [SerializeField] private PlayerController player;

        private readonly HashSet<MapNode> _visibleRingNodes = new();

        private void Reset()
        {
            player = GetComponent<PlayerController>();
        }

        public void Initialize(PlayerController owner)
        {
            if (owner != null)
                player = owner;
        }

        public void RefreshReachableRings()
        {
            if (player == null || player.CurrentNode == null || MapController.Current == null)
            {
                HideAllImmediate();
                return;
            }

            var reachability = MapReachability.Build(player.CurrentNode, MapController.Current);
            var nextVisibleNodes = new HashSet<MapNode>();

            foreach (var pair in reachability.DistanceByNode)
            {
                var node = pair.Key;
                if (node == null) continue;
                if (node == player.CurrentNode) continue;
                if (!node.IsInteractable) continue;
                if (node.BaseEntities == null || node.BaseEntities.Count == 0) continue;

                nextVisibleNodes.Add(node);
            }

            foreach (var node in _visibleRingNodes)
            {
                if (node == null) continue;
                if (nextVisibleNodes.Contains(node)) continue;

                HideNodeImmediate(node);
            }

            foreach (var node in nextVisibleNodes)
            {
                ShowNode(node);
            }

            _visibleRingNodes.Clear();
            foreach (var node in nextVisibleNodes)
                _visibleRingNodes.Add(node);
        }

        public void HideNodeAnimated(MapNode node)
        {
            if (node == null) return;

            HideNodeAnimatedInternal(node);
            _visibleRingNodes.Remove(node);
        }

        public void HideAllImmediate()
        {
            foreach (var node in _visibleRingNodes)
                HideNodeImmediate(node);

            _visibleRingNodes.Clear();
        }

        private static void ShowNode(MapNode node)
        {
            foreach (var entity in node.BaseEntities)
            {
                if (entity == null || !entity.IsActive || entity is not EnemyEntity) continue;
                entity.ShowGroundRing();
                entity.SetReachableOutline(true);
            }
        }

        private static void HideNodeAnimatedInternal(MapNode node)
        {
            foreach (var entity in node.BaseEntities)
            {
                if (entity == null || entity is not EnemyEntity) continue;
                entity.HideGroundRingAnimated();
                entity.SetReachableOutline(false);
            }
        }

        private static void HideNodeImmediate(MapNode node)
        {
            foreach (var entity in node.BaseEntities)
            {
                if (entity == null || entity is not EnemyEntity) continue;
                entity.HideGroundRingImmediate();
                entity.SetReachableOutline(false);
            }
        }
    }
}