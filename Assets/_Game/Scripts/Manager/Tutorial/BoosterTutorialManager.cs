using HeroTower.Level;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.UI;
using UnityEngine;
using CameraController = HeroTower.Camera.CameraController;

public class BoosterTutorialManager : MonoBehaviour
{
    private static readonly HashSet<string> ShownBoosterTutorials = new();

    [SerializeField] private BoosterDatabaseSO boosterDatabase;
    [SerializeField] private TutorialOverlay overlay;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private PlayerController player;
    [SerializeField] private BoosterManager boosterManager;
    [SerializeField] private InGameUI inGameUI;
    [SerializeField] private float divineSwordFocusDuration = 0.25f;
    [SerializeField] private Vector2 divineSwordNodeHighlightPadding = new Vector2(70f, 70f);

    private bool _isRunning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionTutorials()
    {
        ShownBoosterTutorials.Clear();
    }

    public bool HasPendingUnlockTutorial(int levelId)
    {
        var booster = GetUnlockBooster(levelId);
        return booster != null && !ShownBoosterTutorials.Contains(booster.BoosterId);
    }

    public async UniTask<bool> TryPlayUnlockTutorialAsync(int levelId, CancellationToken token)
    {
        if (_isRunning)
            return false;

        var booster = GetUnlockBooster(levelId);
        if (booster == null || ShownBoosterTutorials.Contains(booster.BoosterId))
            return false;

        var slot = inGameUI != null ? inGameUI.GetBoosterSlot(booster.BoosterId) : null;

        if (overlay == null)
        {
            GameLogger.LogError("[BoosterTutorial] Missing overlay reference.");
            return false;
        }

        if (slot == null || slot.TargetRect == null)
        {
            GameLogger.LogError($"[BoosterTutorial] Booster slot not found: {booster.BoosterId}");
            return false;
        }

        if (booster.BoosterId == DivineSwordDataSO.ID && !HasDivineSwordTutorialTarget())
        {
            GameLogger.LogWarning("[BoosterTutorial] Divine Sword unlock level has no valid enemy target (vd. pet đã giết quái) → bỏ qua.");
            return false;
        }

        _isRunning = true;
        GetPlayer()?.LockInput(PlayerInputLock.Tutorial);
        ShownBoosterTutorials.Add(booster.BoosterId);

        try
        {
            await PlayBoosterButtonStepAsync(booster, slot, token);

            if (booster.BoosterId == DivineSwordDataSO.ID)
                await PlayDivineSwordTargetStepAsync(token);

            return true;
        }
        finally
        {
            overlay.Hide();
            GetPlayer()?.UnlockInput(PlayerInputLock.Tutorial);
            GameManager.Instance?.HudGate.Unlock(HudLockReason.Tutorial);
            _isRunning = false;
        }
    }

    private BoosterDataSO GetUnlockBooster(int levelId)
    {
        var db = boosterDatabase != null ? boosterDatabase : DataManager.Instance?.BoosterDatabase;
        return db != null ? db.GetUnlockAtLevel(levelId) : null;
    }

    private async UniTask PlayBoosterButtonStepAsync(
        BoosterDataSO booster,
        BoosterSlot slot,
        CancellationToken token)
    {
        var activated = false;

        void HandleBoosterActivated(BoosterActivatedEvent evt)
        {
            if (evt.BoosterId == booster.BoosterId)
                activated = true;
        }

        EventBus<BoosterActivatedEvent>.Subscribe(HandleBoosterActivated);

        try
        {
            overlay.ShowForRect(slot.TargetRect);
            await UniTask.WaitUntil(() => activated, cancellationToken: token);
        }
        finally
        {
            EventBus<BoosterActivatedEvent>.Unsubscribe(HandleBoosterActivated);
        }
    }

    private async UniTask PlayDivineSwordTargetStepAsync(CancellationToken token)
    {
        if (!TryGetDivineSwordTutorialTarget(out var targetNode, out var targetPosition))
        {
            GameLogger.LogWarning("[BoosterTutorial] Divine Sword target was lost before target tutorial step → bỏ qua.");
            return;
        }

        var targetSelected = false;

        void HandleTargetSelected(DivineSwordTargetSelectedEvent evt)
        {
            targetSelected = true;
        }

        EventBus<DivineSwordTargetSelectedEvent>.Subscribe(HandleTargetSelected);

        try
        {
            GameManager.Instance?.HudGate.Lock(HudLockReason.Tutorial);
            GetPlayer()?.LockInput(PlayerInputLock.Tutorial);

            await FocusCameraToDivineSwordTargetAsync(targetPosition, token);

            GetPlayer()?.UnlockInput(PlayerInputLock.Tutorial);

            var targetCollider = targetNode != null ? targetNode.Collider : null;
            if (targetCollider == null
                || !overlay.ShowForCollider(targetCollider, worldCamera, divineSwordNodeHighlightPadding, true))
            {
                overlay.ShowForWorld(targetPosition, worldCamera);
            }

            await UniTask.WaitUntil(() => targetSelected, cancellationToken: token);
            overlay.Hide();

            await UniTask.WaitUntil(
                () => boosterManager == null || !boosterManager.IsExecutingBooster,
                cancellationToken: token);
        }
        finally
        {
            EventBus<DivineSwordTargetSelectedEvent>.Unsubscribe(HandleTargetSelected);
        }
    }

    private async UniTask FocusCameraToDivineSwordTargetAsync(Vector3 targetPosition, CancellationToken token)
    {
        var camera = GetCameraController();
        if (camera == null)
            return;

        await camera.FocusWorldPositionAsync(targetPosition, divineSwordFocusDuration, token);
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

    private bool HasDivineSwordTutorialTarget()
    {
        return boosterManager != null
               && boosterManager.TryGetSuggestedDivineSwordTarget(out _, out _);
    }

    private bool TryGetDivineSwordTutorialTarget(out MapNode targetNode, out Vector3 position)
    {
        targetNode = null;
        position = default;

        if (boosterManager == null)
            return false;

        if (!boosterManager.TryGetSuggestedDivineSwordTarget(out targetNode, out EnemyEntity targetEnemy))
            return false;

        var targetCollider = targetNode != null ? targetNode.GetComponent<Collider2D>() : null;
        if (targetCollider != null && targetCollider.bounds.size != Vector3.zero)
        {
            position = targetCollider.bounds.center;
        }
        else
        {
            position = targetEnemy != null
                ? targetEnemy.transform.position
                : targetNode.transform.position;
        }

        return true;
    }
}
