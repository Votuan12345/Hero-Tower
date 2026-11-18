using HeroTower.Level;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Shared;
using UnityEngine;

public class AmbushTutorialManager : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private int tutorialLevelId = 0;

    [Header("References")]
    [SerializeField] private TutorialOverlay overlay;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private PlayerController player;

    [Header("Ambush Step")]
    [SerializeField] private float focusDuration = 0.25f;
    [SerializeField] private Vector2 highlightPadding = new Vector2(70f, 70f);

    private bool _isRunning;

    private void OnEnable()
    {
        EventBus<ItemCollectedEvent>.Subscribe(HandleItemCollected);
    }

    private void OnDisable()
    {
        EventBus<ItemCollectedEvent>.Unsubscribe(HandleItemCollected);
        overlay?.Hide();
    }

    private void HandleItemCollected(ItemCollectedEvent evt)
    {
        if (evt.ItemType != ItemType.Buff)
            return;

        if (!HasPendingTutorial())
            return;

        TryPlayTutorialAsync(GameManager.Instance.CurrentFlowToken).Forget();
    }

    private bool HasPendingTutorial()
    {
        var gm = GameManager.Instance;
        return gm != null && gm.IsLevelActive && HasPendingTutorialForLevel(gm.CurrentProgressLevelId);
    }

    public bool HasPendingTutorialForLevel(int levelId)
    {
        if (levelId != tutorialLevelId)
            return false;

        var dataManager = DataManager.Instance;
        return dataManager != null && !dataManager.IsTutorialDone(TutorialId.Ambush);
    }

    private async UniTaskVoid TryPlayTutorialAsync(CancellationToken token)
    {
        if (_isRunning)
            return;

        if (!TryGetAmbushTarget(out var targetNode, out var targetPosition))
        {
            GameLogger.LogError($"[AmbushTutorial] Level {tutorialLevelId} has no reachable ambush reward room.");
            return;
        }

        _isRunning = true;

        try
        {
            GameManager.Instance?.HudGate.Lock(HudLockReason.Tutorial);
            GetPlayer()?.LockInput(PlayerInputLock.Tutorial);
            GetCameraController()?.SetInputEnabled(false);

            var succeeded = await TutorialTargetingUtility.FocusHighlightWaitSelectionAsync(
                GetCameraController(), overlay, worldCamera, GetPlayer(),
                targetNode, targetPosition, focusDuration, highlightPadding,
                evt => evt.NodeId == targetNode.NodeId,
                token);

            if (succeeded)
                MarkTutorialDone();
        }
        finally
        {
            overlay?.Hide();
            GetCameraController()?.SetInputEnabled(true);
            GetPlayer()?.UnlockInput(PlayerInputLock.Tutorial);
            GameManager.Instance?.HudGate.Unlock(HudLockReason.Tutorial);
            _isRunning = false;
        }
    }

    private bool TryGetAmbushTarget(out MapNode targetNode, out Vector3 position)
    {
        targetNode = null;
        position = default;

        var currentPlayer = GetPlayer();
        if (currentPlayer == null || currentPlayer.CurrentNode == null)
            return false;

        return TutorialTargetingUtility.TryGetNearestReachableNode(
            currentPlayer.CurrentNode,
            node => node.Entities.OfType<RewardRoomEntity>()
                .Any(e => e.IsEnemyAmbush),
            out targetNode,
            out position);
    }

    private void MarkTutorialDone() => DataManager.Instance?.CompleteTutorial(TutorialId.Ambush);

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