using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using Lean.Touch;
using UnityEngine;

namespace HeroTower.Player
{
    public sealed class PlayerTapInput
    {
        private readonly PlayerController _player;
        private readonly UnityEngine.Camera _camera;
        private readonly LayerMask _nodeLayerMask;
        private readonly NodeEffectController _nodeEffects;

        private MapNode _hoveredNode;
        private bool _hoveredPathIsValid;

        public PlayerTapInput(PlayerController player, UnityEngine.Camera camera, LayerMask nodeLayerMask, NodeEffectController nodeEffects)
        {
            _player = player;
            _camera = camera;
            _nodeLayerMask = nodeLayerMask;
            _nodeEffects = nodeEffects;
        }

        private static bool IsDivineSwordMode =>
            BoosterManager.Instance != null && BoosterManager.Instance.IsDivineSwordActive;

        private bool IsBlocked => !_player.IsInputEnabled || _player.IsTimeUpLocked;

        public void Enable()
        {
            LeanTouch.OnFingerDown += HandleFingerDown;
            LeanTouch.OnFingerTap += HandleFingerTap;
            LeanTouch.OnFingerUp += HandleFingerUp;
        }

        public void Disable()
        {
            LeanTouch.OnFingerDown -= HandleFingerDown;
            LeanTouch.OnFingerTap -= HandleFingerTap;
            LeanTouch.OnFingerUp -= HandleFingerUp;
        }

        public static bool CanRetapNode(MapNode node) =>
            node != null && node.HasEntityOfType(EntityType.TeleportGate);

        public void ClearHover()
        {
            if (_hoveredNode != null)
                _nodeEffects?.HideHoverEffect(_hoveredNode);

            _hoveredNode = null;
            _hoveredPathIsValid = false;
        }

        public void ShowInvalidTap(MapNode node)
        {
            _nodeEffects?.ShowInvalidTapEffect(node);
            ClearHover();
        }

        public void ConfirmTap(MapNode node)
        {
            _nodeEffects?.ShowTapConfirmEffect(node);
            EventBus<PlayerTargetSelectedEvent>.Raise(new PlayerTargetSelectedEvent
            {
                NodeId = node.NodeId,
                HasCombatEntity = node.HasCombatEntity()
            });
            ClearHover();
        }

        private void HandleFingerDown(LeanFinger finger)
        {
            if (IsBlocked || finger.IsOverGui) return;

            if (IsDivineSwordMode)
            {
                if (!_player.StateMachine.IsState<PlayerIdleState>()) return;
                var node = GetNodeAtScreenPos(finger.ScreenPosition);
                if (node == null) return;
                if (!node.IsInteractable)
                {
                    node.DisableCollider();
                    return;
                }

                if (BoosterManager.Instance.OnDivineSwordHover(node))
                    BeginHover(node);

                return;
            }

            var normalNode = GetNodeAtScreenPos(finger.ScreenPosition);
            if (normalNode == null) return;
            if (normalNode == _player.CurrentNode && !CanRetapNode(normalNode)) return;
            if (!normalNode.IsInteractable)
            {
                normalNode.DisableCollider();
                return;
            }
            if (!_player.StateMachine.IsState<PlayerIdleState>()) return;
            BeginHover(normalNode);
        }

        private void HandleFingerTap(LeanFinger finger)
        {
            if (IsBlocked || finger.IsOverGui) return;

            if (IsDivineSwordMode)
            {
                if (!_player.StateMachine.IsState<PlayerIdleState>()) return;
                var node = GetNodeAtScreenPos(finger.ScreenPosition);
                if (node == null) return;
                BoosterManager.Instance.OnDivineSwordTap(node);
                ClearHover();
                return;
            }

            if (!_player.StateMachine.IsState<PlayerIdleState>()) return;
            if (_hoveredNode == null) return;
            var hoveredNode = _hoveredNode;

            if (!_hoveredPathIsValid)
            {
                ShowInvalidTap(hoveredNode);
                return;
            }

            _player.HandleNodeTapped(hoveredNode);
        }

        private void HandleFingerUp(LeanFinger finger)
        {
            if (IsBlocked) return;

            if (IsDivineSwordMode)
                BoosterManager.Instance.OnDivineSwordHoverEnd();

            ClearHover();
        }

        private MapNode GetNodeAtScreenPos(Vector2 screenPos)
        {
            var worldPos = _camera.ScreenToWorldPoint(screenPos);
            var hit = Physics2D.OverlapPoint(worldPos, _nodeLayerMask);
            return hit?.GetComponent<MapNode>();
        }

        private void BeginHover(MapNode node)
        {
            ClearHover();

            _hoveredNode = node;
            _hoveredPathIsValid = node == _player.CurrentNode
                ? CanRetapNode(node)
                : MapController.Current != null && MapController.Current.HasValidPath(_player.CurrentNode, node);
            _nodeEffects?.ShowHoverEffect(node, _hoveredPathIsValid);
        }
    }
}
