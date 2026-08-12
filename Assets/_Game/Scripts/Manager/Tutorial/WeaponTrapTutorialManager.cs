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

    private void OnDisable()
    {
        overlay?.Hide();
    }

    public bool HasPendingTutorial(int levelId)
    {
        var data = DataManager.Instance?.PlayerData;
        return data != null
               && levelId == tutorialLevelId
               && !data.IsWeaponTrapTutorialDone;
    }

    public async UniTask<bool> TryPlayTutorialAsync(int levelId, CancellationToken token)
    {
        Debug.Log(HasPendingTutorial(levelId));
        if (_isRunning || !HasPendingTutorial(levelId))
            return false;
        Debug.Log("Checl");
        if (!TryGetWeaponTarget(out var weaponNode, out var weaponPosition))
        {
            GameLogger.LogError($"[WeaponTrapTutorial] Level {levelId} has no reachable weapon for tap tutorial.");
            return false;
        }

        _isRunning = true;

        try
        {
            if (!await PlayWeaponStepAsync(weaponNode, weaponPosition, token))
                return false;

            if (!TryGetTrapTarget(out var trapNode, out var trapPosition))
            {
                GameLogger.LogError($"[WeaponTrapTutorial] Level {levelId} has no reachable trap after weapon pickup.");
                return false;
            }

            if (!await PlayTrapStepAsync(trapNode, trapPosition, token))
                return false;

            MarkTutorialDone();
            return true;
        }
        finally
        {
            overlay?.Hide();
            GetCameraController()?.SetInputEnabled(false);
            GetPlayer()?.SetInputEnabled(false);
            _isRunning = false;
        }
    }

    private async UniTask<bool> PlayWeaponStepAsync(MapNode weaponNode, Vector3 weaponPosition, CancellationToken token)
    {
        UIManager.Instance?.InGameUI?.SetGameplayHudInputEnabled(false);
        GetPlayer()?.SetInputEnabled(false);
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
        GetPlayer()?.SetInputEnabled(false);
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
        Debug.Log("Check");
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

    private void MarkTutorialDone()
    {
        var dataManager = DataManager.Instance;
        if (dataManager?.PlayerData == null)
            return;

        dataManager.PlayerData.IsWeaponTrapTutorialDone = true;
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