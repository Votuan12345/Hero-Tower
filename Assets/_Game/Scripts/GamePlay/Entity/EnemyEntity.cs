using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using Sirenix.OdinInspector;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    [Serializable]
    public class EnemyAttackVFXConfig
    {
        public GameObject vfxObj;
        public float delay;
    }

    public class EnemyEntity : BaseEntity
    {
        [SerializeField] protected SkeletonAnimation _skeletonAnimation;

        [Header("Attack VFX")]
        [SerializeField] private List<EnemyAttackVFXConfig> attackVFXs = new();
        
        public override EntityType EntityType => EntityType.Enemy;
        public override int Power => _power;

        protected int _power;
        protected EnemyDataSO _enemyData;
        protected EnemySpineAnimator _spineAnimator;
        protected MeshRenderer _renderer;
        
        // ─── Init ────────────────────────────────────────────────────────────────
        public virtual void Initialize(EnemyDataSO data, MapNode node, int overridePower = -1, int order = 0)
        {
            base.Initialize(data);
            _enemyData     = data;
            _power         = overridePower > 0 ? overridePower : data.power;
            _spineAnimator = GetComponent<EnemySpineAnimator>();
            _spineAnimator?.ResetToIdle();
            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
            
            DisableVFX();
        }

        // ─── Combat ──────────────────────────────────────────────────────────────
        public void FaceTarget(Vector3 targetPosition)
        {
            bool targetIsRight = targetPosition.x >= transform.position.x;
            SetFacing(targetIsRight);
        }

        [Button("Test Enemy Dead")]
        public virtual void OnDefeated(bool raiseEvent = true)
        {
            if (raiseEvent)
            {
                EventBus<EnemyDefeatedEvent>.Raise(new EnemyDefeatedEvent
                {
                    NodeId      = OccupiedNode?.NodeId,
                    PowerGained = _power
                });
            }
            
            OnRemoved();
            RequestDespawn();
        }

        public override void SetOrderSorting(int order)
        {
            base.SetOrderSorting(order);
            
            if (_skeletonAnimation == null) return;
            if (_renderer == null)
            {
                _renderer = _skeletonAnimation.GetComponent<MeshRenderer>();
            }

            if (_renderer == null) return;
            
            var so = _renderer.sortingOrder;
            _renderer.sortingOrder = order;
            
            _spineAnimator?.SetOrderSorting(order);
        }

        public override void SetFacing(bool faceRight)
        {
            base.SetFacing(faceRight);
            
            _spineAnimator?.SetFaceRight(faceRight);
        }

        // ─── Async Anim ──────────────────────────────────────────────────────────
        [Button("Attack")]
        public virtual async UniTask PlayAttackAsync(CancellationToken ct)
        {
            PlayAttackVFXAsync(ct).Forget();
            
            AudioManager.Instance.PlayEnemyAttack(AudioProfileId);
            
            if (_spineAnimator != null)
            {
                _spineAnimator.PlayAttackAsync(ct);
            }
            else
            {
                await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: ct);
            }
        }

        public virtual async UniTask PlayHurtAsync(CancellationToken ct)
        {
            if (_spineAnimator != null)
            {
                await _spineAnimator.PlayHurtAsync(ct);
            }
            else await UniTask.Delay(TimeSpan.FromSeconds(0.3f), cancellationToken: ct);
        }

        public virtual async UniTask PlayDieAsync(CancellationToken ct)
        {
            AudioManager.Instance?.PlayEnemyDie(AudioProfileId);
            
            if (_spineAnimator != null)
                await _spineAnimator.PlayDieAsync(ct);
            else
                await UniTask.Delay(TimeSpan.FromSeconds(0.6f), cancellationToken: ct);
        }

        private async UniTaskVoid PlayAttackVFXAsync(CancellationToken ct)
        {
            try
            {
                DisableVFX();

                if (attackVFXs != null && attackVFXs.Count > 0)
                {
                    foreach (var hit in attackVFXs)
                        PlayAttackVFXHitAsync(hit, ct).Forget(); 
                }
            }
            catch (OperationCanceledException) { }
        }

        private async UniTask PlayAttackVFXHitAsync(EnemyAttackVFXConfig config, CancellationToken ct)
        {
            if (config?.vfxObj == null) return;

            try
            {
                if (config.delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(config.delay), cancellationToken: ct);

                config.vfxObj.SetActive(false);
                config.vfxObj.SetActive(true);
            }
            catch (OperationCanceledException) { }
        }

        private void DisableVFX()
        {
            if (attackVFXs == null) return;
            foreach (var hit in attackVFXs)
            {
                if (hit?.vfxObj == null) continue;
                hit.vfxObj.SetActive(false);
            }
        }
    }
}
