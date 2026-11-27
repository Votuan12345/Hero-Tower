using System.Linq;
using HeroTower.Level;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Player;
using UnityEngine;

public class WeaponTrapTutorialManager : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private int tutorialLevelId = 0;

    [Header("References")]
    [SerializeField] private TutorialOverlay overlay;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private PlayerController player;

    [Header("Weapon Step")]
    [SerializeField] private float weaponFocusDuration = 0.25f;
    [SerializeField] private Vector2 weaponHighlightPadding = new Vector2(70f, 70f);

    [Header("Trap Step")]
    [SerializeField] private float trapFocusDuration = 0.25f;
    [SerializeField] private Vector2 trapHighlightPadding = new Vector2(70f, 70f);

    private bool _isRunning;

    public bool IsRunning => _isRunning;
    private bool _weaponCollected;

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
    /// Gọi đúng 1 lần bởi LevelIntroFlow ngay khi gameplay input thực sự mở (sau intro,
    /// sau các tutorial sequenced khác nếu có) — tương đương check tại "node xuất phát".
    /// Không chặn: nếu chưa tìm thấy target, tự lùi lại chờ HandleMovementCompleted.
    /// </summary>
    public void NotifyGameplayReady()
    {
        _weaponCollected = false;
        TryRunCheck();
    }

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
        return dataManager != null && !dataManager.IsTutorialDone(TutorialId.WeaponTrap);
    }

    private async UniTaskVoid RunTutorialStepAsync(CancellationToken token)
    {
        _isRunning = true;

        try
        {
            if (!_weaponCollected)
            {
                if (!TryGetWeaponTarget(out var weaponNode, out var weaponPosition))
                {
                    GameLogger.Log("chưa có cung reachable -> thử lại lần MovementCompleted sau");
                    return;
                }

                if (!await PlayWeaponStepAsync(weaponNode, weaponPosition, token))
                    return;

                _weaponCollected = true;
            }

            if (!TryGetTrapTarget(out var trapNode, out var trapPosition))
            {
                GameLogger.Log("đã có cung, chưa có trap reachable -> thử lại lần sau");
                return;
            }

            if (!await PlayTrapStepAsync(trapNode, trapPosition, token))
                return;

            MarkTutorialDone();
        }
        catch (System.OperationCanceledException)
        {
        }
        finally
        {
            overlay?.Hide();

            var cameraController = GetCameraController();
            cameraController?.SetInputEnabled(true);
            cameraController?.FocusPlayer(); 

            GetPlayer()?.UnlockInput(PlayerInputLock.Tutorial);
            GameManager.Instance?.HudGate.Unlock(HudLockReason.Tutorial);
            _isRunning = false;
        }
    }

    private async UniTask<bool> PlayWeaponStepAsync(MapNode weaponNode, Vector3 weaponPosition, CancellationToken token)
    {
        GameManager.Instance?.HudGate.Lock(HudLockReason.Tutorial);
        GetPlayer()?.LockInput(PlayerInputLock.Tutorial);
        GetCameraController()?.SetInputEnabled(false);

        var selected = await TutorialTargetingUtility.FocusHighlightWaitSelectionAsync(
            GetCameraController(), overlay, worldCamera, GetPlayer(),
            weaponNode, weaponPosition, weaponFocusDuration, weaponHighlightPadding,
            evt => evt.NodeId == weaponNode.NodeId,
            token);

        if (!selected)
            return false;

        return await WaitForWeaponCollectedAsync(weaponNode, token);
    }

    private static async UniTask<bool> WaitForWeaponCollectedAsync(MapNode weaponNode, CancellationToken token)
    {
        var collected = false;
        void HandleItemCollected(ItemCollectedEvent evt)
        {
            if (evt.NodeId == weaponNode.NodeId)
                collected = true;
        }

        EventBus<ItemCollectedEvent>.Subscribe(HandleItemCollected);

        try
        {
            await UniTask.WaitUntil(() => collected, cancellationToken: token);
            return true;
        }
        finally
        {
            EventBus<ItemCollectedEvent>.Unsubscribe(HandleItemCollected);
        }
    }

    private async UniTask<bool> PlayTrapStepAsync(MapNode trapNode, Vector3 trapPosition, CancellationToken token)
    {
        GetPlayer()?.LockInput(PlayerInputLock.Tutorial);
        GetCameraController()?.SetInputEnabled(false);

        return await TutorialTargetingUtility.FocusHighlightWaitSelectionAsync(
            GetCameraController(), overlay, worldCamera, GetPlayer(),
            trapNode, trapPosition, trapFocusDuration, trapHighlightPadding,
            evt => evt.NodeId == trapNode.NodeId,
            token);
    }

    private bool TryGetWeaponTarget(out MapNode targetNode, out Vector3 position)
    {
        targetNode = null;
        position = default;

        var currentPlayer = GetPlayer();
        if (currentPlayer == null || currentPlayer.CurrentNode == null)
            return false;

        return TutorialTargetingUtility.TryGetNearestReachableNode(
            currentPlayer.CurrentNode,
            node => node.Entities.OfType<ItemEntity>().Any(e => e.GetData<ItemDataSO>()?.IsWeapon == true),
            out targetNode,
            out position);
    }

    private bool TryGetTrapTarget(out MapNode targetNode, out Vector3 position)
    {
        targetNode = null;
        position = default;

        var currentPlayer = GetPlayer();
        if (currentPlayer == null || currentPlayer.CurrentNode == null)
            return false;

        return TutorialTargetingUtility.TryGetNearestReachableNode(
            currentPlayer.CurrentNode,
            node => node.Entities.OfType<TrapEntity>().Any(),
            out targetNode,
            out position);
    }

    private void MarkTutorialDone() => DataManager.Instance?.CompleteTutorial(TutorialId.WeaponTrap);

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