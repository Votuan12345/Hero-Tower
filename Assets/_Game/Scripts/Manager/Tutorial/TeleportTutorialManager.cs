using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Player;
using UnityEngine;

public class TeleportTutorialManager : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private int tutorialLevelId = 10;

    [Header("References")]
    [SerializeField] private TutorialOverlay overlay;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private PlayerController player;

    [Header("Tap Teleport")]
    [SerializeField] private float tapTeleportFocusDuration = 0.25f;
    [SerializeField] private Vector2 tapTeleportHighlightPadding = new Vector2(70f, 70f);

    private bool _isRunning;

    private void OnDisable()
    {
        overlay?.Hide();
    }

    public bool HasPendingTutorial(int levelId)
    {
        var data = DataManager.Instance?.PlayerData;
        return data != null
               && levelId == tutorialLevelId
               && !data.IsTeleportTutorialDone;
    }

    public async UniTask<bool> TryPlayTutorialAsync(int levelId, CancellationToken token)
    {
        if (_isRunning || !HasPendingTutorial(levelId))
            return false;

        if (!TryGetReachableTeleportGateTarget(out var targetNode, out var targetPosition))
        {
            GameLogger.LogError(
                $"[TeleportTutorial] Level {levelId} has no reachable teleport gate for tap tutorial.");
            return false;
        }

        _isRunning = true;

        try
        {
            var succeeded = await PlayTapTeleportStepAsync(targetNode, targetPosition, token);
            if (succeeded)
                MarkTutorialDone();

            return succeeded;
        }
        finally
        {
            overlay?.Hide();
            GetCameraController()?.SetInputEnabled(false);
            GetPlayer()?.SetInputEnabled(false);
            _isRunning = false;
        }
    }

    private async UniTask<bool> PlayTapTeleportStepAsync(
        MapNode targetNode,
        Vector3 targetPosition,
        CancellationToken token)
    {
        if (overlay == null)
        {
            GameLogger.LogError("[TeleportTutorial] Missing tutorial overlay.");
            return false;
        }

        var targetSelected = false;

        void HandleTargetSelected(PlayerTargetSelectedEvent evt)
        {
            if (evt.NodeId == targetNode.NodeId)
                targetSelected = true;
        }

        EventBus<PlayerTargetSelectedEvent>.Subscribe(HandleTargetSelected);

        try
        {
            UIManager.Instance?.InGameUI?.SetGameplayHudInputEnabled(false);
            GetPlayer()?.SetInputEnabled(false);
            GetCameraController()?.SetInputEnabled(false);

            await FocusCameraToTargetAsync(targetPosition, token);

            var targetCollider = targetNode.Collider;
            if (targetCollider == null
                || !overlay.ShowForCollider(
                    targetCollider,
                    worldCamera,
                    tapTeleportHighlightPadding,
                    blocksRaycasts: true))
            {
                overlay.ShowForWorld(targetPosition, worldCamera, blocksRaycasts: true);
            }

            GetPlayer()?.SetInputEnabled(true);

            await UniTask.WaitUntil(() => targetSelected, cancellationToken: token);
            overlay.Hide();

            return true;
        }
        finally
        {
            EventBus<PlayerTargetSelectedEvent>.Unsubscribe(HandleTargetSelected);
        }
    }

    private async UniTask FocusCameraToTargetAsync(Vector3 targetPosition, CancellationToken token)
    {
        var camera = GetCameraController();
        if (camera == null)
            return;

        await camera.FocusWorldPositionAsync(targetPosition, tapTeleportFocusDuration, token);
    }

    private bool TryGetReachableTeleportGateTarget(out MapNode targetNode, out Vector3 position)
    {
        targetNode = null;
        position = default;

        var currentPlayer = GetPlayer();
        if (currentPlayer == null || currentPlayer.CurrentNode == null || MapController.Current == null)
            return false;

        var bestPathLength = int.MaxValue;
        var reachability = MapReachability.Build(currentPlayer.CurrentNode, MapController.Current);

        foreach (var node in MapController.Current.GetAllNodes())
        {
            if (node == null || !node.Entities.OfType<TeleportGateEntity>().Any())
                continue;

            if (!reachability.TryGetPathLength(node, out var pathLength))
                continue;

            if (pathLength >= bestPathLength)
                continue;

            targetNode = node;
            bestPathLength = pathLength;
        }

        if (targetNode == null)
            return false;

        var targetCollider = targetNode.Collider;
        if (targetCollider != null && targetCollider.bounds.size != Vector3.zero)
            position = targetCollider.bounds.center;
        else
            position = targetNode.transform.position;

        return true;
    }

    private void MarkTutorialDone()
    {
        var dataManager = DataManager.Instance;
        if (dataManager?.PlayerData == null)
            return;

        dataManager.PlayerData.IsTeleportTutorialDone = true;
        dataManager.SavePlayerData();
    }

    private CameraController GetCameraController()
    {
        if (cameraController == null)
            cameraController = FindObjectOfType<CameraController>();

        return cameraController;
    }

    private PlayerController GetPlayer()
    {
        if (player == null)
            player = FindObjectOfType<PlayerController>();

        return player;
    }
}