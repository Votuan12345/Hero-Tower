using System.Linq;
using HeroTower.Level;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Entities;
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

    public bool IsRunning => _isRunning;

    private void OnEnable()
    {
        var currentPlayer = GetPlayer();
        if (currentPlayer != null)
            currentPlayer.IdleStateEntered += HandleIdleStateEntered;
    }

    private void OnDisable()
    {
        var currentPlayer = GetPlayer();
        if (currentPlayer != null)
            currentPlayer.IdleStateEntered -= HandleIdleStateEntered;

        overlay?.Hide();
    }

    /// <summary>
    /// Gọi bởi LevelIntroFlow ngay khi gameplay input thực sự mở (sau intro,
    /// sau các tutorial sequenced khác nếu có) — tương đương check "vào game".
    /// Không chặn: nếu chưa tìm thấy teleport gate reachable, tự lùi lại chờ
    /// HandleIdleStateEntered lần di chuyển tiếp theo.
    /// </summary>
    public void NotifyGameplayReady() => TryRunCheck();

    private void HandleIdleStateEntered() => TryRunCheck();

    private void TryRunCheck()
    {
        if (_isRunning || !HasPendingTutorial())
            return;

        RunTutorialStepAsync(GameManager.Instance.CurrentFlowToken).Forget();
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
        return dataManager != null && !dataManager.IsTutorialDone(TutorialId.Teleport);
    }

    private async UniTaskVoid RunTutorialStepAsync(CancellationToken token)
    {
        _isRunning = true;

        try
        {
            if (!TryGetReachableTeleportGateTarget(out var targetNode, out var targetPosition))
            {
                GameLogger.Log("[TeleportTutorial] chưa có teleport gate reachable -> thử lại lần IdleStateEntered sau");
                return;
            }

            var succeeded = await PlayTapTeleportStepAsync(targetNode, targetPosition, token);
            if (succeeded)
                MarkTutorialDone();
        }
        catch (System.OperationCanceledException)
        {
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

    private async UniTask<bool> PlayTapTeleportStepAsync(MapNode targetNode, Vector3 targetPosition, CancellationToken token)
    {
        GameManager.Instance?.HudGate.Lock(HudLockReason.Tutorial);
        GetPlayer()?.LockInput(PlayerInputLock.Tutorial);
        GetCameraController()?.SetInputEnabled(false);

        return await TutorialTargetingUtility.FocusHighlightWaitSelectionAsync(
            GetCameraController(), overlay, worldCamera, GetPlayer(),
            targetNode, targetPosition, tapTeleportFocusDuration, tapTeleportHighlightPadding,
            evt => evt.NodeId == targetNode.NodeId,
            token);
    }

    private bool TryGetReachableTeleportGateTarget(out MapNode targetNode, out Vector3 position)
    {
        targetNode = null;
        position = default;

        var currentPlayer = GetPlayer();
        if (currentPlayer == null || currentPlayer.CurrentNode == null)
            return false;

        return TutorialTargetingUtility.TryGetNearestReachableNode(
            currentPlayer.CurrentNode,
            node => node.Entities.OfType<TeleportGateEntity>().Any(),
            out targetNode,
            out position);
    }

    private void MarkTutorialDone() => DataManager.Instance?.CompleteTutorial(TutorialId.Teleport);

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