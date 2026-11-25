using HeroTower.Level;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Player;
using UnityEngine;

public class GameplayTutorialManager : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private int tutorialLevelId = 0;
    [SerializeField, Min(1f)] private float swipeCompleteScreenDistance = 150f;
    [SerializeField, Min(0.01f)] private float zoomCompleteOrthographicDelta = 0.5f;

    [Header("References")]
    [SerializeField] private GameObject swipeGuideObject;
    [SerializeField] private GameObject zoomGuideObject;
    [SerializeField] private TutorialOverlay overlay;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private PlayerController player;

    [Header("Tap Enemy")]
    [SerializeField] private float tapEnemyFocusDuration = 0.25f;
    [SerializeField] private Vector2 tapEnemyHighlightPadding = new Vector2(70f, 70f);

    private bool _isRunning;

    private void OnDisable()
    {
        HideGuides();
        overlay?.Hide();
    }

    public bool HasPendingTutorial(int levelId)
    {
        var dataManager = DataManager.Instance;
        return dataManager != null
               && levelId == tutorialLevelId
               && !dataManager.IsTutorialDone(TutorialId.Gameplay);
    }

    public async UniTask<bool> TryPlayTutorialAsync(int levelId, CancellationToken token)
    {
        if (_isRunning || !HasPendingTutorial(levelId))
            return false;

        _isRunning = true;
        GetPlayer()?.LockInput(PlayerInputLock.Tutorial);

        try
        {
            HideGuides();
            overlay?.Hide();

            if (!await PlaySwipeStepAsync(token))
                return false;

            await UniTask.Delay(System.TimeSpan.FromSeconds(0.4f), cancellationToken: token);

            if (!await PlayTapEnemyStepAsync(token))
                return false;

            MarkTutorialDone();
            return true;
        }
        finally
        {
            HideGuides();
            overlay?.Hide();
            GetCameraController()?.SetInputEnabled(false);
            GetPlayer()?.UnlockInput(PlayerInputLock.Tutorial);
            GameManager.Instance?.HudGate.Unlock(HudLockReason.Tutorial);
            _isRunning = false;
        }
    }

    private async UniTask<bool> PlaySwipeStepAsync(CancellationToken token)
    {
        var camera = GetCameraController();
        if (camera == null)
        {
            GameLogger.LogError("[GameplayTutorial] Missing camera controller.");
            return false;
        }

        var distance = 0f;
        void HandlePan(float delta) => distance += Mathf.Abs(delta);

        camera.PanApplied += HandlePan;

        try
        {
            GameManager.Instance?.HudGate.Lock(HudLockReason.Tutorial);
            GetPlayer()?.LockInput(PlayerInputLock.Tutorial);
            SetGuideActive(swipeGuideObject, true);
            camera.SetInputMode(CameraController.CameraInputMode.PanOnly);

            await UniTask.WaitUntil(
                () => distance >= swipeCompleteScreenDistance,
                cancellationToken: token);

            return true;
        }
        finally
        {
            camera.PanApplied -= HandlePan;
            SetGuideActive(swipeGuideObject, false);
            camera.SetInputEnabled(false);
        }
    }

    private async UniTask<bool> PlayZoomStepAsync(CancellationToken token)
    {
        var camera = GetCameraController();
        if (camera == null)
        {
            GameLogger.LogError("[GameplayTutorial] Missing camera controller.");
            return false;
        }

        var delta = 0f;
        void HandleZoom(float value) => delta += Mathf.Abs(value);

        camera.ZoomApplied += HandleZoom;

        try
        {
            GameManager.Instance?.HudGate.Lock(HudLockReason.Tutorial);
            GetPlayer()?.LockInput(PlayerInputLock.Tutorial);
            SetGuideActive(zoomGuideObject, true);
            camera.SetInputMode(CameraController.CameraInputMode.ZoomOnly);

            await UniTask.WaitUntil(
                () => delta >= zoomCompleteOrthographicDelta,
                cancellationToken: token);

            return true;
        }
        finally
        {
            camera.ZoomApplied -= HandleZoom;
            SetGuideActive(zoomGuideObject, false);
            camera.SetInputEnabled(false);
        }
    }

    private async UniTask<bool> PlayTapEnemyStepAsync(CancellationToken token)
    {
        if (overlay == null)
        {
            GameLogger.LogError("[GameplayTutorial] Missing tutorial overlay.");
            return false;
        }

        if (!TryGetTapEnemyTarget(out var targetNode, out var targetPosition))
        {
            GameLogger.LogWarning("[GameplayTutorial] Level 1 has no valid enemy target for tap tutorial (vd. pet đã giết quái) → bỏ qua.");
            return false;
        }

        var targetSelected = false;

        void HandleTargetSelected(PlayerTargetSelectedEvent evt)
        {
            if (evt.HasCombatEntity)
                targetSelected = true;
        }

        EventBus<PlayerTargetSelectedEvent>.Subscribe(HandleTargetSelected);

        try
        {
            GameManager.Instance?.HudGate.Lock(HudLockReason.Tutorial);
            GetPlayer()?.LockInput(PlayerInputLock.Tutorial);
            GetCameraController()?.SetInputEnabled(false);

            await FocusCameraToTargetAsync(targetPosition, token);

            var targetCollider = targetNode != null ? targetNode.Collider : null;
            if (targetCollider == null
                || !overlay.ShowForCollider(
                    targetCollider,
                    worldCamera,
                    tapEnemyHighlightPadding,
                    blocksRaycasts: true))
            {
                overlay.ShowForWorld(targetPosition, worldCamera, blocksRaycasts: true);
            }

            GetPlayer()?.UnlockInput(PlayerInputLock.Tutorial);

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

        await camera.FocusWorldPositionAsync(targetPosition, tapEnemyFocusDuration, token);
    }

    private bool TryGetTapEnemyTarget(out MapNode targetNode, out Vector3 position)
    {
        targetNode = null;
        position = default;

        var currentPlayer = GetPlayer();
        if (currentPlayer == null || currentPlayer.CurrentNode == null || MapController.Current == null)
            return false;

        var bestPathLength = int.MaxValue;
        var bestPower = int.MinValue;
        var reachability = MapReachability.Build(currentPlayer.CurrentNode, MapController.Current);

        foreach (var node in MapController.Current.GetAllNodes())
        {
            if (node == null || !node.HasCombatEntity())
                continue;

            if (!reachability.TryGetPathLength(node, out var pathLength) || pathLength <= 1)
                continue;

            var power = node.TotalPower;
            if (pathLength > bestPathLength)
                continue;

            if (pathLength == bestPathLength && power <= bestPower)
                continue;

            targetNode = node;
            bestPathLength = pathLength;
            bestPower = power;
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

    private void MarkTutorialDone() => DataManager.Instance?.CompleteTutorial(TutorialId.Gameplay);

    private void HideGuides()
    {
        SetGuideActive(swipeGuideObject, false);
        SetGuideActive(zoomGuideObject, false);
    }

    private static void SetGuideActive(GameObject guideObject, bool active)
    {
        if (guideObject != null)
            guideObject.SetActive(active);
    }
}
