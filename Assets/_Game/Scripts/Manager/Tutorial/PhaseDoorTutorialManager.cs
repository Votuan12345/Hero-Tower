using System.Threading;
using HeroTower.Level;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Player;
using UnityEngine;

/// <summary>
/// Tutorial chỉ tay vào cửa thoát phase (Multi-Phase) ở phase 1 của 1 level cố định.
/// Không tự nghe event: GameManager.PhaseExitRevealFlowAsync gọi PlayAsync thay cho camera reveal,
/// nên IsPhaseExitRevealRunning giữ true suốt tutorial → hàng chờ Idle của Relic không chen vào.
/// </summary>
public class PhaseDoorTutorialManager : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private int tutorialLevelId = 5;

    [Header("References")]
    [SerializeField] private TutorialOverlay overlay;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private PlayerController player;

    [Header("Tap Door")]
    [SerializeField] private float tapDoorFocusDuration = 0.25f;
    [SerializeField] private Vector2 tapDoorHighlightPadding = new Vector2(70f, 70f);

    private bool _isRunning;

    public bool IsRunning => _isRunning;

    private void OnDisable()
    {
        overlay?.Hide();
    }

    public bool HasPendingTutorial(int phaseIndex)
    {
        if (_isRunning || phaseIndex != 0)
            return false;

        var gm = GameManager.Instance;
        return gm != null && gm.IsLevelActive && HasPendingTutorialForLevel(gm.CurrentProgressLevelId);
    }

    public bool HasPendingTutorialForLevel(int levelId)
    {
        if (levelId != tutorialLevelId)
            return false;

        var dataManager = DataManager.Instance;
        return dataManager != null && !dataManager.IsTutorialDone(TutorialId.PhaseDoor);
    }

    /// <summary>
    /// Gọi sau door.Open() + ResumeAfterPhaseGoal(). Focus camera song song anim mở cửa,
    /// mở xong mới khoanh vùng + chờ player tap đúng node cửa. Huỷ (Restart/Home) → không lưu cờ.
    /// </summary>
    public async UniTask PlayAsync(DoorEntity door, CancellationToken token)
    {
        if (door == null || door.OccupiedNode == null)
            return;

        _isRunning = true;
        var doorNode = door.OccupiedNode;

        try
        {
            GameManager.Instance?.HudGate.Lock(HudLockReason.Tutorial);
            GetPlayer()?.LockInput(PlayerInputLock.Tutorial);
            GetCameraController()?.SetInputEnabled(false);

            var targetPosition = TutorialTargetingUtility.GetNodeFocusPosition(doorNode);
            var focusTask = GetCameraController() != null
                ? GetCameraController().FocusWorldPositionAsync(targetPosition, tapDoorFocusDuration, token)
                : UniTask.CompletedTask;
            await UniTask.WhenAll(focusTask, door.WaitForOpenAsync().AttachExternalCancellation(token));

            // Camera đã focus ở trên → không truyền cameraController để khỏi lia lại.
            var succeeded = await TutorialTargetingUtility.FocusHighlightWaitSelectionAsync(
                null, overlay, worldCamera, GetPlayer(),
                doorNode, targetPosition, 0f, tapDoorHighlightPadding,
                evt => evt.NodeId == doorNode.NodeId,
                token);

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

    private void MarkTutorialDone() => DataManager.Instance?.CompleteTutorial(TutorialId.PhaseDoor);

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
