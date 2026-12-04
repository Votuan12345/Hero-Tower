using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using System;
using System.Collections.Generic;
using System.Threading;
using TMPro;
using UnityEngine;

namespace HeroTower.Entities
{
    public class PrincessEntity : BaseEntity
    {
        [SerializeField] private PrincessSpineAnimator _spineAnimator;
        [SerializeField] private List<Renderer> _flipXRenderers;
        [SerializeField] Renderer cotGoRender;

        [Header("Help Me Box")]
        [SerializeField] private GameObject helpMeBox;
        [SerializeField] private TextMeshPro helpMeText;

        [SerializeField, Min(0.01f)] private float helpBoxVisibleDuration = 2f;
        [SerializeField, Min(0.01f)] private float helpBoxHiddenDuration = 2f;

        [Header("Scared Sfx")]
        [SerializeField, Min(PrincessScaredSfxSchedule.MinAllowedInterval)] private float scaredSfxMinInterval = 15f;
        [SerializeField, Min(PrincessScaredSfxSchedule.MinAllowedInterval)] private float scaredSfxMaxInterval = 20f;

        private CancellationTokenSource _helpBoxCts;
        private readonly PrincessScaredSfxSchedule _scaredSfx = new(UnityEngine.Random.Range);
        private bool _gameplayInputOpen;

        private readonly Dictionary<Transform, Vector3> _startLocalPositions = new();
        private readonly Dictionary<Transform, Vector3> _startLocalScales = new();

        public override EntityType EntityType => EntityType.Princess;
        public override int Power => 0;

        public void Initialize(PrincessDataSO data, MapNode node, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, stopOffsetOverride);

            MapController.Current?.RegisterEntity(node, this);

            helpMeText.SetText("Help Me!");
            StartHelpBoxCycle();

            var gameManager = GameManager.Instance;
            _gameplayInputOpen = gameManager != null && gameManager.HudGate.State.HudInputEnabled;
            _scaredSfx.Arm(scaredSfxMinInterval, scaredSfxMaxInterval);

            CacheFlipXRenderers();
            ApplyFlipX();

            _spineAnimator.Init();
        }

        private void CacheFlipXRenderers()
        {
            foreach (Renderer renderer in _flipXRenderers)
            {
                if (renderer == null)
                    continue;

                Transform target = renderer.transform;

                if (_startLocalPositions.ContainsKey(target))
                    continue;

                _startLocalPositions[target] = target.localPosition;
                _startLocalScales[target] = target.localScale;
            }
        }

        private void ApplyFlipX()
        {
            bool isFlipped = model.localScale.x < 0f;

            foreach (Renderer renderer in _flipXRenderers)
            {
                if (renderer == null)
                    continue;

                Transform target = renderer.transform;

                Vector3 localPosition = _startLocalPositions[target];
                Vector3 localScale = _startLocalScales[target];

                if (isFlipped)
                {
                    localPosition.x *= -1f;
                    localScale.x *= -1f;
                }

                target.localPosition = localPosition;
                target.localScale = localScale;
            }
        }

        public override void SetFloorOrderSorting(int minRendererOrder, int orderInt = 1)
        {
            base.SetFloorOrderSorting(minRendererOrder, orderInt);

            cotGoRender.sortingLayerName = GameConst.EntitySortingLayer;
            cotGoRender.sortingOrder = minRendererOrder - (orderInt + 2);
        }

        public override void SetFacing(bool faceRight)
        {
            base.SetFacing(!faceRight);
            helpMeText.rectTransform.localScale = new Vector3(faceRight ? -1f : 1f, 1f, 1f);
        }

        public void PlayScaredLoop()
        {
            _spineAnimator?.PlayScaredLoop();
        }

        public void PlayCrySfx()
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfx_princess_cry);
        }

        public void PlayerHelpMeSfx()
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfx_princess_help_me);
        }   

        public void PlayDanceLoop()
        {
            StopHelpBoxCycle();
            _scaredSfx.Stop();

            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfx_princess_happy);
            _spineAnimator?.ResetMainSkeleton();
            _spineAnimator?.PlayDanceLoop();
        }
        
        public UniTask PlayDieAsync(CancellationToken ct)
        {
            StopHelpBoxCycle();
            _scaredSfx.Stop();

            return _spineAnimator != null ? _spineAnimator.PlayDie(ct) : UniTask.CompletedTask;
        }

        public UniTask PlayRopeUntieAsync(CancellationToken ct)
        {
            return _spineAnimator != null ? _spineAnimator.PlayRopeUntieAsync(ct) : UniTask.CompletedTask;
        }

        public override void OnRemoved()
        {
            StopHelpBoxCycle();
            _scaredSfx.Stop();
            base.OnRemoved();
        }

        private void OnEnable()
        {
            EventBus<GameplayHudStateChangedEvent>.Subscribe(HandleHudStateChanged);
            EventBus<PlayerTargetSelectedEvent>.Subscribe(HandlePlayerTargetSelected);
            EventBus<NodeInteractedEvent>.Subscribe(HandleNodeInteracted);
            EventBus<DivineSwordTargetSelectedEvent>.Subscribe(HandleDivineSwordTargetSelected);
        }

        protected override void OnDisable()
        {
            EventBus<GameplayHudStateChangedEvent>.Unsubscribe(HandleHudStateChanged);
            EventBus<PlayerTargetSelectedEvent>.Unsubscribe(HandlePlayerTargetSelected);
            EventBus<NodeInteractedEvent>.Unsubscribe(HandleNodeInteracted);
            EventBus<DivineSwordTargetSelectedEvent>.Unsubscribe(HandleDivineSwordTargetSelected);

            StopHelpBoxCycle();
            _scaredSfx.Stop();
            base.OnDisable();
        }

        // Scaled time: popup đặt timeScale = 0 thì đồng hồ đứng. Intro / tutorial / thua-thắng khoá HUD input nên cũng đứng.
        private void Update()
        {
            if (_scaredSfx.Tick(Time.deltaTime, _gameplayInputOpen))
                PlayCrySfx();
        }

        private void HandleHudStateChanged(GameplayHudStateChangedEvent evt) =>
            _gameplayInputOpen = evt.State.HudInputEnabled;

        private void HandlePlayerTargetSelected(PlayerTargetSelectedEvent evt) => StopScaredSfxIfBossNode(evt.NodeId);

        private void HandleNodeInteracted(NodeInteractedEvent evt) => StopScaredSfxIfBossNode(evt.NodeId);

        private void HandleDivineSwordTargetSelected(DivineSwordTargetSelectedEvent evt) => StopScaredSfxIfBossNode(evt.NodeId);

        private void StopScaredSfxIfBossNode(string nodeId)
        {
            if (!_scaredSfx.IsActive || string.IsNullOrEmpty(nodeId)) return;

            var map = MapController.Current;
            if (map == null || !map.TryGetNode(nodeId, out var node) || node == null) return;

            if (node.IsBoss || node == OccupiedNode)
                _scaredSfx.Stop();
        }

        private void StartHelpBoxCycle()
        {
            StopHelpBoxCycle();

            if (helpMeBox == null) return;

            _helpBoxCts = new CancellationTokenSource();
            PlayHelpBoxBlinkLoopAsync(_helpBoxCts.Token).Forget();
        }

        private void StopHelpBoxCycle()
        {
            _helpBoxCts?.Cancel();
            _helpBoxCts?.Dispose();
            _helpBoxCts = null;

            if (helpMeBox != null)
                helpMeBox.SetActive(false);
        }

        private async UniTaskVoid PlayHelpBoxBlinkLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    helpMeBox.SetActive(true);
                    await UniTask.Delay(TimeSpan.FromSeconds(helpBoxVisibleDuration), cancellationToken: ct);

                    helpMeBox.SetActive(false);
                    await UniTask.Delay(TimeSpan.FromSeconds(helpBoxHiddenDuration), cancellationToken: ct);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
