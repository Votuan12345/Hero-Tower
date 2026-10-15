using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Level
{
    public sealed class LevelIntroFlow
    {
        private const float ObjectiveHoldDelay = 1f;
        private const float TargetFirstRevealHoldDelay = 0.4f;

        private CameraController _cameraController;
        private PlayerController _player;

        private CancellationTokenSource _introCts;
        private bool _introRunning;
        private bool _introCompletionHandled;
        private List<BossEntity> _activeIntroBossEntities;
        private List<EndRoomEntity> _activeIntroEndRoomEntities;

        private enum IntroCameraFlowMode
        {
            PlayerFirst,
            TargetFirst
        }

        public void Initialize(CameraController cameraController, PlayerController player)
        {
            _cameraController = cameraController;
            _player = player;
        }

        // ─── Entry points ────────────────────────────────────────────────────
        public async UniTask PlayIntroAsync(LevelConfigSO config, CancellationToken flowToken, Action onGameplayReady)
        {
            _introCts?.Cancel();
            _introCts?.Dispose();
            _introCts = CancellationTokenSource.CreateLinkedTokenSource(flowToken);
            var introToken = _introCts.Token;

            _ = UIManager.Instance.InGameUI.SetIntroMode(true);

            _introRunning = true;
            _introCompletionHandled = false;
            _activeIntroBossEntities = null;
            _activeIntroEndRoomEntities = null;
            _player.SetInputEnabled(false);
            _cameraController.SetInputEnabled(false);
            SetRelicTabInteractable(false);

            try
            {
                var targets = BuildIntroTargetNodes(config);
                if (_cameraController != null && targets.Count > 0)
                {
                    var flowMode = ResolveFlowMode(config);
                    await PlayIntroSegmentsAsync(targets, flowMode, introToken);
                    await _cameraController.PlayIntroReturnToFollowTargetAsync(introToken);
                }
                else
                {
                    _cameraController?.SnapToFollowTarget();
                }
            }
            catch (OperationCanceledException) when (!flowToken.IsCancellationRequested)
            {
                _cameraController?.SnapToFollowTarget();
            }
            finally
            {
                _introCts?.Dispose();
                _introCts = null;
                ResetIntroBossVisualState();
                ResetIntroEndRoomVisualState();

                if (flowToken.IsCancellationRequested)
                {
                    _cameraController?.SnapToFollowTarget();
                    _introRunning = false;
                    _introCompletionHandled = true;
                }
                else
                {
                    CompleteIntroForGameplay(playEnterTween: true, onGameplayReady);
                }
            }
        }

        public void EnableGameplayAfterLevelLoad(CancellationToken flowToken, Action onGameplayReady)
        {
            if (flowToken.IsCancellationRequested) return;

            _introCompletionHandled = false;
            CompleteIntroForGameplay(playEnterTween: true, onGameplayReady);
        }

        public void SkipIntro(Action onGameplayReady)
        {
            if (!_introRunning) return;

            _introCts?.Cancel();
            _cameraController?.SnapToFollowTarget();
            CompleteIntroForGameplay(playEnterTween: true, onGameplayReady);
        }

        public void CancelIntro()
        {
            _introCts?.Cancel();
        }

        public void Dispose()
        {
            _introCts?.Cancel();
            _introCts?.Dispose();
            _introCts = null;
        }

        // ─── Completion ──────────────────────────────────────────────────────
        private void CompleteIntroForGameplay(bool playEnterTween, Action onGameplayReady)
        {
            if (_introCompletionHandled)
                return;

            _introCompletionHandled = true;
            _introRunning = false;

            var gameplayTutorialManager = GameManager.Instance.GameplayTutorialManager;
            var boosterTutorialManager = GameManager.Instance.BoosterTutorialManager;

            var levelId = GameManager.Instance.CurrentProgressLevelId;
            var hasGameplayTutorial = gameplayTutorialManager != null
                                      && gameplayTutorialManager.HasPendingTutorial(levelId);
            var hasBoosterTutorial = boosterTutorialManager != null
                                     && boosterTutorialManager.HasPendingUnlockTutorial(levelId);

            if (hasGameplayTutorial || hasBoosterTutorial)
            {
                CompleteIntroWithTutorialsAsync(
                    playEnterTween,
                    gameplayTutorialManager,
                    boosterTutorialManager,
                    onGameplayReady).Forget();
                return;
            }

            EnableGameplayInputAfterIntroAsync(playEnterTween, onGameplayReady).Forget();
        }

        private async UniTaskVoid CompleteIntroWithTutorialsAsync(
            bool playEnterTween,
            GameplayTutorialManager gameplayTutorialManager,
            BoosterTutorialManager boosterTutorialManager,
            Action onGameplayReady)
        {
            var token = GameManager.Instance.CurrentFlowToken;
            var inGameUI = UIManager.Instance.InGameUI;
            var levelId = GameManager.Instance.CurrentProgressLevelId;

            _player.SetInputEnabled(false);
            _cameraController.SetInputEnabled(false);

            try
            {
                var enterTween = inGameUI?.SetIntroMode(
                    false,
                    playEnterTween,
                    enableHudInputOnComplete: false);

                if (enterTween != null)
                {
                    await enterTween.ToUniTask(
                        TweenCancelBehaviour.CancelAwait,
                        cancellationToken: token);
                }

                var playedPhaseBanner = ShouldPlayPhaseStart();
                if (playedPhaseBanner)
                    await PlayPhaseStartAsync(token);

                if (gameplayTutorialManager != null
                    && gameplayTutorialManager.HasPendingTutorial(levelId))
                {
                    await gameplayTutorialManager.TryPlayTutorialAsync(levelId, token);
                }

                if (boosterTutorialManager != null
                    && boosterTutorialManager.HasPendingUnlockTutorial(levelId))
                {
                    inGameUI?.SetGameplayHudInputEnabled(true);
                    await boosterTutorialManager.TryPlayUnlockTutorialAsync(levelId, token);
                }

                inGameUI?.SetGameplayHudInputEnabled(true);
                GameManager.Instance.CheckInteractableSwordBooster();
                _cameraController?.SetInputEnabled(true);
                SetRelicTabInteractable(true);
                EnablePlayerInputIfIdle();
                if (playedPhaseBanner)
                    RelicManager.Instance?.RunIdleQueue();
                GameManager.Instance.WeaponTrapTutorialManager?.NotifyGameplayReady();
                GameManager.Instance.TeleportTutorialManager?.NotifyGameplayReady();
                GameManager.Instance.LeverTutorialManager?.NotifyGameplayReady();
                onGameplayReady?.Invoke();
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async UniTaskVoid EnableGameplayInputAfterIntroAsync(bool playEnterTween, Action onGameplayReady)
        {
            // Có banner phase: giữ khoá input player/camera/HUD tới khi banner ẩn.
            var playPhaseBanner = ShouldPlayPhaseStart();
            var inGameUI = UIManager.Instance.InGameUI;
            var enterTween = inGameUI.SetIntroMode(false, playEnterTween, enableHudInputOnComplete: !playPhaseBanner);

            if (!playPhaseBanner)
                EnableGameplayInput();

            var token = GameManager.Instance.CurrentFlowToken;

            try
            {
                if (enterTween != null)
                    await enterTween.ToUniTask(TweenCancelBehaviour.CancelAwait, cancellationToken: token);

                if (playPhaseBanner)
                {
                    await PlayPhaseStartAsync(token);
                    inGameUI?.SetGameplayHudInputEnabled(true);
                    EnableGameplayInput();

                    // Idle queue relic bị chặn lúc Relic Intro / banner chạy → chạy lại sau khi mở input.
                    RelicManager.Instance?.RunIdleQueue();
                }

                GameManager.Instance.WeaponTrapTutorialManager?.NotifyGameplayReady();
                GameManager.Instance.TeleportTutorialManager?.NotifyGameplayReady();
                GameManager.Instance.LeverTutorialManager?.NotifyGameplayReady();
                onGameplayReady?.Invoke();
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void EnablePlayerInputIfIdle()
        {
            if (_player == null)
                return;

            if (_player.StateMachine == null || _player.StateMachine.IsState<PlayerIdleState>())
                _player.SetInputEnabled(true);
        }

        private void EnableGameplayInput()
        {
            GameManager.Instance.CheckInteractableSwordBooster();
            _cameraController.SetInputEnabled(true);
            _player.SetInputEnabled(true);
            SetRelicTabInteractable(true);
        }

        // Nút tab Relic khoá từ đầu intro tới khi vào gameplay (bấm nhầm lúc intro → panel che màn hình).
        public static void SetRelicTabInteractable(bool interactable) =>
            UIManager.Instance?.InGameUI?.CurrentRelicsPanel?.SetTabInteractable(interactable);

        // ─── Relic Intro + Phase Start Banner (Multi-Phase) ──────────────────
        // Level ≥2 phase: [Relic Intro (chỉ phase 1)] → banner, sau intro, trước tutorial/gameplay. Level 1 phase → không hiện.
        private static bool ShouldPlayPhaseStart()
        {
            var phaseRun = GameManager.Instance?.PhaseRun;
            return phaseRun != null && phaseRun.IsMultiPhase;
        }

        private static async UniTask PlayPhaseStartAsync(CancellationToken token)
        {
            var phaseRun = GameManager.Instance.PhaseRun;
            var relicManager = RelicManager.Instance;

            if (relicManager != null && relicManager.ShouldPlayIntro(phaseRun.CurrentPhaseIndex))
                await relicManager.PlayIntroAsync(token);

            var banner = UIManager.Instance != null ? UIManager.Instance.PhaseStartBanner : null;
            if (banner != null)
                await banner.PlayAsync(phaseRun.CurrentPhaseIndex, phaseRun.PhaseCount, token);
        }

        // ─── Camera path ─────────────────────────────────────────────────────
        private async UniTask PlayIntroSegmentsAsync(IReadOnlyList<MapNode> targets, IntroCameraFlowMode flowMode, CancellationToken token)
        {
            if (_cameraController == null || targets == null || targets.Count == 0)
                return;

            var segment = new List<Transform>();
            foreach (var node in targets)
            {
                if (node == null) continue;
                segment.Add(node.transform);

                List<BossEntity> bossEntities = null;
                PrincessEntity princessEntity = null;

                foreach (var entity in node.BaseEntities)
                {
                    if (entity is EndRoomEntity endRoom)
                    {
                        endRoom.ShowLocationTag(true);
                        _activeIntroEndRoomEntities ??= new List<EndRoomEntity>();
                        _activeIntroEndRoomEntities.Add(endRoom);
                    }
                    else if (entity is BossEntity boss)
                    {
                        boss.ShowLocationTag(true);
                        boss.SetPowerTextVisible(false);
                        bossEntities ??= new List<BossEntity>();
                        bossEntities.Add(boss);
                    }
                    else if (entity is PrincessEntity princess)
                    {
                        princessEntity = princess;
                    }
                }

                if (bossEntities == null) continue;

                _activeIntroBossEntities = bossEntities; // node.IsBoss = true
                await _cameraController.PlayIntroPathAsync(segment, token);
                segment.Clear();

                if (flowMode == IntroCameraFlowMode.TargetFirst)
                    await HoldAsync(TargetFirstRevealHoldDelay, token);

                PlayPrincessCry(princessEntity);
                await PlayIntroBossRoarAsync(node, _activeIntroBossEntities, token);
            }

            if (segment.Count > 0)
            {
                await _cameraController.PlayIntroPathAsync(segment, token);
                await HoldAsync(ObjectiveHoldDelay, token); // ignore delay for boss roar
            }
        }

        private static async UniTask HoldAsync(float delaySeconds, CancellationToken token)
        {
            if (delaySeconds > 0f)
            {
                await UniTask.Delay(
                    TimeSpan.FromSeconds(delaySeconds),
                    ignoreTimeScale: true,
                    cancellationToken: token);
            }
        }

        private static void PlayPrincessCry(PrincessEntity princess)
        {
            if(princess != null)
            {
                princess.PlayCrySfx();
            }
        }

        private static async UniTask PlayIntroBossRoarAsync(MapNode node, List<BossEntity> bossEntities, CancellationToken token)
        {
            if (node == null || !node.IsBoss)
                return;

            try
            {
                foreach (var boss in bossEntities)
                {
                    await boss.PlayRoarAsync(token);
                    return;
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                foreach (var boss in bossEntities)
                {
                    boss.PlayIdle();
                    boss.StopRoarVFXObj();
                }

                GameLogger.Log("Skip!!!");
                throw;
            }
        }

        private void ResetIntroBossVisualState()
        {
            if (_activeIntroBossEntities == null)
                return;

            foreach (var boss in _activeIntroBossEntities)
            {
                if (boss == null) continue;
                boss.ShowLocationTag(false);
                boss.SetPowerTextVisible(true);
            }

            _activeIntroBossEntities = null;
        }

        private void ResetIntroEndRoomVisualState()
        {
            if (_activeIntroEndRoomEntities == null)
                return;

            // no disable
            //foreach (var endRoom in _activeIntroEndRoomEntities)
            //{
            //    if (endRoom == null) continue;
            //    endRoom.ShowLocationTag(false);
            //}

            _activeIntroEndRoomEntities = null;
        }

        // ─── Target resolution ───────────────────────────────────────────────
        private List<MapNode> BuildIntroTargetNodes(LevelConfigSO config)
        {
            var targets = new List<MapNode>();
            if (config == null || MapController.Current == null)
                return targets;

            var targetNode = FindIntroObjectiveNode(config);
            if (targetNode == null)
                return targets;

            var startNode = _player != null ? _player.CurrentNode : null;
            if (startNode == targetNode)
                return targets;

            targets.Add(targetNode);
            return targets;
        }

        private static MapNode FindIntroObjectiveNode(LevelConfigSO config)
        {
            if (config == null || MapController.Current == null)
                return null;

            var targetType = config.levelType switch
            {
                LevelType.Normal => EntityType.EndRoom,
                LevelType.SaveTheGirl => EntityType.Princess,
                LevelType.Boss => EntityType.Boss,
                _ => EntityType.EndRoom
            };

            foreach (var node in MapController.Current.GetAllNodes())
            {
                if (node == null) continue;

                foreach (var entity in node.Entities)
                {
                    if (entity != null && entity.EntityType == targetType)
                        return node;
                }
            }

            return null;
        }

        private static IntroCameraFlowMode ResolveFlowMode(LevelConfigSO config)
        {
            if (config == null) return IntroCameraFlowMode.PlayerFirst;

            return config.levelType switch
            {
                LevelType.Boss => IntroCameraFlowMode.TargetFirst,
                LevelType.SaveTheGirl => IntroCameraFlowMode.TargetFirst,
                LevelType.Normal => IntroCameraFlowMode.TargetFirst,
                _ => IntroCameraFlowMode.PlayerFirst
            };
        }

        public void PrepareCameraBeforeReveal(LevelConfigSO config, bool playIntro)
        {
            if (!playIntro || ResolveFlowMode(config) != IntroCameraFlowMode.TargetFirst)
            {
                _cameraController?.ResetCamera();
                return;
            }

            var targetNode = FindIntroObjectiveNode(config);
            var startNode = _player != null ? _player.CurrentNode : null;

            if (targetNode == null || targetNode == startNode)
            {
                _cameraController?.ResetCamera();
                return;
            }

            _cameraController?.ResetCameraToWorldPosition(targetNode.transform.position);
            PrepareBossVisualStateEarly(targetNode);
        }

        private static void PrepareBossVisualStateEarly(MapNode targetNode)
        {
            foreach (var entity in targetNode.BaseEntities)
            {
                if (entity is BossEntity boss)
                {
                    boss.ShowLocationTag(true);
                    boss.SetPowerTextVisible(false);
                }
            }
        }
    }
}