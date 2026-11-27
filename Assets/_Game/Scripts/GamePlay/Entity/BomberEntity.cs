using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace HeroTower.Entities
{
    public class BomberEntity : EnemyEntity
    {
        [Header("Bomb")]
        [SerializeField] private BombHazard bomb;
        [Tooltip("Bom chỉ hiện khi chết (vd. Nấm ném lựu đạn). Tắt = bom đeo sẵn trên người như Bomber thường.")]
        [SerializeField] private bool hideBombUntilDeath;
        [SerializeField] List<Renderer> descendingOrderRenderers = new();

        private BomberDataSO _bomberData;
        private float _explosionRadiusOverride = -1f;

        public BombHazard Bomb => bomb;

        public override void Initialize(EnemyDataSO data, MapNode node, int overridePower = -1, int order = 0, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, node, overridePower, order, stopOffsetOverride);

            _bomberData = data as BomberDataSO;
            if (_bomberData == null)
                GameLogger.LogError($"BomberEntity '{data.entityId}' requires a BomberDataSO (got {data.GetType().Name}).");

            _explosionRadiusOverride = -1f;

            if (bomb == null)
                GameLogger.LogError($"BomberEntity '{data.entityId}' is missing BombHazard reference.");
            else
            {
                bomb.Init();
                // Pool: lần chết trước đã bật bom, phải tắt lại khi tái sử dụng.
                if (hideBombUntilDeath) bomb.gameObject.SetActive(false);
            }
        }

        public void SetExplosionRadiusOverride(float radius)
        {
            _explosionRadiusOverride = radius;
        }

        private float ResolveExplosionRadius() =>
            _explosionRadiusOverride > 0f
                ? _explosionRadiusOverride
                : (_bomberData != null ? _bomberData.explosionRadius : 0f);

        public override async UniTask PlayDieAsync(
            CancellationToken ct,
            Func<EnemyEntity, CancellationToken, UniTask> onFallen = null)
        {
            if (bomb != null)
                bomb.gameObject.SetActive(true);

            var dieTimeScale = _spineAnimator != null ? _spineAnimator.DieTimeScale : 1f;
            var bombDieTask = bomb != null ? bomb.PlayDieAsync(ct, dieTimeScale) : UniTask.CompletedTask;

            await UniTask.WhenAll(base.PlayDieAsync(ct, onFallen), bombDieTask);
        }

        public override void OnDefeated(bool raiseEvent = true)
        {
            ReportRelicKill();

            if (raiseEvent)
            {
                EventBus<EnemyDefeatedEvent>.Raise(new EnemyDefeatedEvent
                {
                    NodeId = OccupiedNode?.NodeId,
                    PowerGained = Power
                });
            }

            // Khac EnemyEntity binh thuong: khong despawn ngay.
            // Unregister khoi node truoc (node het entity -> IsInteractable/IsBlocked tu dong false),
            // roi kich hoat Bomb. RequestDespawn() chi goi sau khi bomb no xong.
            OnRemoved();

            if (bomb == null || _bomberData == null)
            {
                RequestDespawn();
                return;
            }

            bomb.gameObject.SetActive(true);
            bomb.Detonate(ResolveExplosionRadius(), Power, _bomberData.explosionDelaySeconds, RequestDespawn);
        }

        public override void SetOrderSorting(int order)
        {
            base.SetOrderSorting(order);

            SetSortingOrderDescending(descendingOrderRenderers, order - 1);
        }

        private void SetSortingOrderDescending(List<Renderer> renderers, int order)
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                renderers[i].sortingOrder = order - i;
            }
        }
    }
}