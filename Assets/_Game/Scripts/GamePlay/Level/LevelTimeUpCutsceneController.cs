using System;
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

namespace HeroTower.Level
{
    [System.Serializable]
    public sealed class LevelTimeUpCutsceneController
    {
        [SerializeField] private TimeUpAmbushDatabaseSO timeUpAmbushDatabase;
        [SerializeField] private float timeUpCameraFocusDuration = 0.6f;
        [SerializeField] private GameObject meteorVfxPrefab;
        [SerializeField] private float meteorImpactDelay = 0.75f;
        [SerializeField] private Vector3 meteorLocalScale = Vector3.one;
        [SerializeField] private Vector3 meteorLocalRotation = Vector3.zero;

        private CameraController _cameraController;
        private PlayerController _player;

        private EnemyEntity _timeUpAmbushEnemy;
        private EndRoomEntity _timeUpChestEntity;
        private PrincessEntity _timeUpPrincessEntity;
        private GameObject _timeUpMeteorInstance;

        public void Initialize(CameraController cameraController, PlayerController player)
        {
            _cameraController = cameraController;
            _player = player;
        }

        public UniTask PlayAsync(LevelConfigSO config, CancellationToken token)
        {
            if (config == null)
                return UniTask.CompletedTask;

            return config.levelType switch
            {
                LevelType.Normal => PlayNormalAsync(config, token),
                LevelType.Boss => PlayBossAsync(token),
                LevelType.SaveTheGirl => PlaySaveThePrincessAsync(token),
                _ => UniTask.CompletedTask
            };
        }

        public void Cleanup()
        {
            if (_timeUpAmbushEnemy != null)
            {
                EventBus<EntityDespawnRequestedEvent>.Raise(new EntityDespawnRequestedEvent { Entity = _timeUpAmbushEnemy });
                _timeUpAmbushEnemy = null;
            }

            if (_timeUpChestEntity != null)
            {
                _timeUpChestEntity.ResetCutsceneVisual();
                _timeUpChestEntity = null;
            }

            if (_timeUpMeteorInstance != null)
            {
                UnityEngine.Object.Destroy(_timeUpMeteorInstance);
                _timeUpMeteorInstance = null;
            }

            if (_timeUpPrincessEntity != null)
            {
                _timeUpPrincessEntity.PlayScaredLoop();
                _timeUpPrincessEntity = null;
            }

            if (_player != null && !_player.StateMachine.IsState<PlayerDeadState>())
                _player.PlayIdleVisualOnly();
        }

        // ─── Normal ──────────────────────────────────────────────────────────
        private async UniTask PlayNormalAsync(LevelConfigSO config, CancellationToken token)
        {
            var chestNode = FindNodeWithEntity<EndRoomEntity>(out var chest);
            if (chest == null || chestNode == null) return;

            bool faceRightOffset = !chest.IsFaceRight;
            Vector3 offset = chest.AmbushSpawnOffset;

            if (faceRightOffset) offset = new Vector3(-offset.x, offset.y, offset.z);
            var spawnPosition = chestNode.transform.position + offset;
            var openDirection = GetOppositeOpenDirection(
                    chest.transform.position, spawnPosition, chest.IsFaceRight);

            void SpawnAmbushEnemy()
            {
                var enemyData = GetTimeUpAmbushEnemyData(config);
                if (enemyData != null)
                {
                    _timeUpAmbushEnemy = GameManager.Instance.SpawnRewardRoomAmbushEnemy(
                        enemyData, chestNode, spawnPosition, faceRight: chest.IsFaceRight);
                    _timeUpAmbushEnemy.SetLayerPreview();
                }
            }

            _timeUpChestEntity = chest;

            if (_cameraController != null)
                await _cameraController.FocusWorldPositionAsync(chestNode.transform.position, timeUpCameraFocusDuration, token);

            await chest.PlayAmbushAsync(SpawnAmbushEnemy, spawnPosition, token);
            await chest.PlayOpenAsync(openDirection, token);
        }

        private EnemyDataSO GetTimeUpAmbushEnemyData(LevelConfigSO config)
        {
            if (config == null || timeUpAmbushDatabase == null)
                return null;

            return timeUpAmbushDatabase.GetTier1Enemy(config.enemyTheme);
        }

        private static ChestOpenDirection GetOppositeOpenDirection(
            Vector3 chestPosition, Vector3 playerPosition, bool isModelMirrored)
        {
            var delta = playerPosition - chestPosition;

            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
            {
                var direction = delta.x >= 0f ? ChestOpenDirection.Left : ChestOpenDirection.Right;
                return isModelMirrored ? Flip(direction) : direction;
            }

            return delta.y >= 0f ? ChestOpenDirection.Down : ChestOpenDirection.Up;
        }

        private static ChestOpenDirection Flip(ChestOpenDirection direction)
        {
            return direction == ChestOpenDirection.Left ? ChestOpenDirection.Right : ChestOpenDirection.Left;
        }

        // ─── Boss ────────────────────────────────────────────────────────────
        private async UniTask PlayBossAsync(CancellationToken token)
        {
            var bossNode = FindNodeWithEntity<BossEntity>(out var boss);
            
            await _cameraController.FocusWorldPositionAsync(bossNode.transform.position, timeUpCameraFocusDuration, token);
            await PlayPreviewBossRoarAsync(bossNode, token);
            await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: token);
            await _cameraController.FocusWorldPositionAsync(_player.transform.position, timeUpCameraFocusDuration, token);
            await UniTask.Delay(TimeSpan.FromSeconds(0.4f), cancellationToken: token);

            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxMeteor);
        
            if (meteorVfxPrefab != null && _player != null)
            {
                _timeUpMeteorInstance = UnityEngine.Object.Instantiate(meteorVfxPrefab, _player.transform.position, Quaternion.Euler(meteorLocalRotation));
                _timeUpMeteorInstance.transform.localScale = meteorLocalScale;
            }

            if (meteorImpactDelay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(meteorImpactDelay), cancellationToken: token);

            GameManager.Instance.PlayShake(CameraShakeType.Ultimate);
            AudioManager.Instance?.PlayPlayerDie();
            await _player.SpineAnimator.PlayDieAsync(token);
        }

        private async UniTask PlayPreviewBossRoarAsync(MapNode node, CancellationToken token)
        {
            if (node == null || !node.IsBoss)
                return;

            try
            {
                foreach (var entity in node.BaseEntities)
                {
                    if (entity is BossEntity boss)
                    {
                        await boss.PlayRoarAsync(token);
                        return;
                    }
                }
            }
            catch (System.OperationCanceledException) when (token.IsCancellationRequested)
            {
                foreach (var entity in node.BaseEntities)
                {
                    if (entity is BossEntity boss)
                    {
                        boss.PlayIdle();
                    }
                }

                throw;
            }
        }

        // ─── Save The Princess ───────────────────────────────────────────────
        private async UniTask PlaySaveThePrincessAsync(CancellationToken token)
        {
            var node = FindNodeWithBossAndPrincess(out var boss, out var princess);
            if (node == null || princess == null)
                return;

            _timeUpPrincessEntity = princess;

            if (_cameraController != null)
                await _cameraController.FocusWorldPositionAsync(node.transform.position, timeUpCameraFocusDuration, token);

            await UniTask.WaitForSeconds(0.5f,  cancellationToken: token);
            
            if (boss != null)
                await PlayBossAttackPrincessAsync(boss, princess, token);
            else
                await princess.PlayDieAsync(token);
        }

        private static async UniTask PlayBossAttackPrincessAsync(BossEntity boss, PrincessEntity princess, CancellationToken ct)
        {
            bool deathStarted = false;
            UniTask princessDeathTask = default;

            async UniTask TriggerDeathAtHitMomentAsync()
            {
                var hitDelay = GetKillingHitDelay(boss);
                if (hitDelay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(hitDelay), cancellationToken: ct);

                deathStarted = true;
                princessDeathTask = princess.PlayDieAsync(ct);
            }

            await UniTask.WhenAll(boss.PlayAttackAsync(ct), TriggerDeathAtHitMomentAsync());

            if (deathStarted)
                await princessDeathTask;
        }

        private static float GetKillingHitDelay(EnemyEntity enemy)
        {
            var hitEvents = enemy?.GetAttackHitEvents();
            if (hitEvents == null || hitEvents.Count == 0)
                return AttackHitEvent.DefaultDelay;

            float maxDelay = 0f;
            foreach (var hitEvent in hitEvents)
                maxDelay = Mathf.Max(maxDelay, Mathf.Max(0f, hitEvent?.delay ?? AttackHitEvent.DefaultDelay));

            return maxDelay;
        }

        // ─── Helpers ─────────────────────────────────────────────────────
        private static MapNode FindNodeWithEntity<T>(out T entity) where T : class
        {
            entity = null;
            if (MapController.Current == null) return null;

            foreach (var node in MapController.Current.GetAllNodes())
            {
                if (node == null) continue;
                foreach (var e in node.Entities)
                {
                    if (e is T typed)
                    {
                        entity = typed;
                        return node;
                    }
                }
            }
            return null;
        }

        private static MapNode FindNodeWithBossAndPrincess(out BossEntity boss, out PrincessEntity princess)
        {
            boss = null;
            princess = null;

            if (MapController.Current == null)
                return null;

            foreach (var node in MapController.Current.GetAllNodes())
            {
                if (node == null) continue;

                BossEntity foundBoss = null;
                PrincessEntity foundPrincess = null;

                foreach (var entity in node.Entities)
                {
                    if (entity is BossEntity b) foundBoss = b;
                    else if (entity is PrincessEntity p) foundPrincess = p;
                }

                if (foundBoss != null && foundPrincess != null)
                {
                    boss = foundBoss;
                    princess = foundPrincess;
                    return node;
                }
            }

            return null;
        }
    }
}