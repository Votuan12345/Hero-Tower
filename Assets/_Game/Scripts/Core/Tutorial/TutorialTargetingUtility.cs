using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Player;
using System;
using System.Threading;
using UnityEngine;

/// <summary>
/// Shared step logic for tap-target tutorials: find nearest reachable node,
/// focus camera, highlight, wait for player selection. Extracted from the
/// duplicated shape in GameplayTutorialManager/TeleportTutorialManager/BoosterTutorialManager.
/// </summary>
public static class TutorialTargetingUtility
{
    public static bool TryGetNearestReachableNode(
        MapNode fromNode,
        Func<MapNode, bool> nodePredicate,
        out MapNode targetNode,
        out Vector3 position,
        int minPathLength = 0)
    {
        targetNode = null;
        position = default;

        if (fromNode == null || MapController.Current == null || nodePredicate == null)
            return false;

        var bestPathLength = int.MaxValue;
        var reachability = MapReachability.Build(fromNode, MapController.Current);

        foreach (var node in MapController.Current.GetAllNodes())
        {
            if (node == null || !nodePredicate(node))
                continue;

            if (!reachability.TryGetPathLength(node, out var pathLength) || pathLength < minPathLength)
                continue;

            if (pathLength >= bestPathLength)
                continue;

            targetNode = node;
            bestPathLength = pathLength;
        }
 
        if (targetNode == null)
            return false;

        position = GetNodeFocusPosition(targetNode);
        return true;
    }

    public static Vector3 GetNodeFocusPosition(MapNode node)
    {
        var targetCollider = node.Collider;
        return targetCollider != null && targetCollider.bounds.size != Vector3.zero
            ? targetCollider.bounds.center
            : node.transform.position;
    }

    public static async UniTask<bool> FocusHighlightWaitSelectionAsync(
        CameraController cameraController,
        TutorialOverlay overlay,
        Camera worldCamera,
        PlayerController player,
        MapNode targetNode,
        Vector3 targetPosition,
        float focusDuration,
        Vector2 highlightPadding,
        Func<PlayerTargetSelectedEvent, bool> isMatch,
        CancellationToken token)
    {
        if (overlay == null || targetNode == null || isMatch == null)
            return false;

        var targetSelected = false;
        void HandleTargetSelected(PlayerTargetSelectedEvent evt)
        {
            if (isMatch(evt))
                targetSelected = true;
        }

        EventBus<PlayerTargetSelectedEvent>.Subscribe(HandleTargetSelected);

        try
        {
            if (cameraController != null)
                await cameraController.FocusWorldPositionAsync(targetPosition, focusDuration, token);

            var targetCollider = targetNode.Collider;
            if (targetCollider == null
                || !overlay.ShowForCollider(targetCollider, worldCamera, highlightPadding, blocksRaycasts: true))
            {
                overlay.ShowForWorld(targetPosition, worldCamera, blocksRaycasts: true);
            }

            player?.UnlockInput(PlayerInputLock.Tutorial);

            await UniTask.WaitUntil(() => targetSelected, cancellationToken: token);
            overlay.Hide();

            return true;
        }
        finally
        {
            EventBus<PlayerTargetSelectedEvent>.Unsubscribe(HandleTargetSelected);
        }
    }
}