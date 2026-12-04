using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Gameplay;
using HeroTower.Map;
using HeroTower.Relic;
using HeroTower.Shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;

namespace HeroTower.Player
{
    internal sealed class BowTrapInteraction
    {
        private readonly PlayerController _player;
        private readonly WorldVfxPool _trapHitVfxPool = new("TrapHitVfxPool");

        public BowTrapInteraction(PlayerController player)
        {
            _player = player;
        }

        internal void DisposeVfx() => _trapHitVfxPool.Dispose();

        // Bẫy không phải EnemyEntity (không có vfxSlot) → hit VFX của đòn Trap spawn ở world tại chỗ đạn trúng.
        private async UniTaskVoid PlayTrapHitVfxAsync(AttackHitEvent hitEvent, Vector3 position)
        {
            var prefab = hitEvent?.hitVfxPrefab;
            if (prefab == null) return;

            var instance = _trapHitVfxPool.Spawn(prefab, position);
            if (instance == null) return;

            var ct = _player != null ? _player.GetCancellationTokenOnDestroy() : CancellationToken.None;
            var lifetime = Mathf.Max(0.1f, WorldVfxPool.EstimateLifetime(prefab));
            await UniTask.Delay(TimeSpan.FromSeconds(lifetime), cancellationToken: ct).SuppressCancellationThrow();
            _trapHitVfxPool.Release(instance);
        }

        public bool TryBuildBowTrapApproach(
            List<MapNode> path,
            out List<MapNode> approachPath,
            out TrapEntity trap,
            out MapNode trapNode)
        {
            approachPath = null;
            trap = null;
            trapNode = null;

            if (path == null || path.Count < 2) return false;
            if (!PetShootsTraps && _player.CurrentWeapon != WeaponType.Bow) return false;

            trapNode = path[^1];
            trap = trapNode?.Entities.OfType<TrapEntity>().FirstOrDefault(t => t != null && t.IsActive);
            if (trap == null) return false;

            approachPath = path.GetRange(0, path.Count - 1);
            return true;
        }

        private bool PetShootsTraps => _player.Pet != null && _player.Pet.ShootsTraps;

        public void FireBowAtTrap(TrapEntity trap, MapNode trapNode)
        {
            _player.ResetInteractionCts();
            FireBowAtTrapAsync(trap, trapNode, _player.InteractionToken).Forget();
        }

        private async UniTaskVoid FireBowAtTrapAsync(TrapEntity trap, MapNode trapNode, CancellationToken ct)
        {
            _player.SetInputEnabled(false);
            _player.ClearProjectedPower();
            _player.FaceTarget(trap.transform.position);
            _player.SpineAnimator.PlayIdle();

            try
            {
                var trapPosition = trap.transform.position;

                var arrowHit = new UniTaskCompletionSource();
                UniTask OnArrowHit(AttackHitEvent hitEvent, CancellationToken __)
                {
                    PlayTrapHitVfxAsync(hitEvent, trapPosition).Forget();
                    arrowHit.TrySetResult();
                    return UniTask.CompletedTask;
                }

                var attack = PetShootsTraps
                    ? _player.Pet.ShootAsync(trapPosition, ct).Preserve()
                    : _player.PlayAttackAsync(ct, new[] { trapPosition }, trapPosition, ProjectileTrajectoryType.Straight,
                        onHit: OnArrowHit, forcedVariant: AttackVariant.Trap).Preserve();

                // Bẫy nổ ngay lúc mũi tên trúng, phần còn lại của anim bắn chạy song song.
                await UniTask.WhenAny(arrowHit.Task, attack);

                // Boom Master: bẫy bom bị bắn vẫn đảo dấu → player nhận phần cộng như khi đi vào bẫy.
                var bombResult = trap.IsBomb
                    ? InteractionResolver.ResolveItem(trap, _player.CurrentPower, PlayerInteractionCommon.Relics)
                    : InteractionResult.Empty;
                var trapData = trap.GetData<ItemDataSO>();

                await trap.PlayInteractVisualAsync(ct);
                trap.Collect();
                await attack;

                trapNode.MarkVisited();
                await _player.MoveToNodeCenterAsync(trapNode, ct);

                if (bombResult.PowerDelta > 0)
                {
                    var powerBefore = _player.CurrentPower;
                    _player.PlayCollectVFX(bombResult.ResultType, trapData);
                    _player.SetPower(powerBefore + bombResult.PowerDelta, false, false);

                    PlayerInteractionCommon.RaiseItemNodeCommitEvents(_player, new List<ItemAppliedEvent>
                    {
                        new ItemAppliedEvent
                        {
                            ItemData = trapData,
                            AppliedDelta = bombResult.PowerDelta,
                            IsNegative = true
                        }
                    }, null, hasPowerEffect: true);
                }

                // Bắn bẫy rồi mới vào node (không qua luồng arrival thường) → Range Enemy trong tầm dậy và bắn player.
                _player.SetPendingRangeAttackersOnArrival(trapNode);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (!_player.StateMachine.IsState<PlayerDeadState>())
                    _player.SpineAnimator.PlayIdle();

                PlayerInteractionCommon.ReturnToIdleIfAlive(_player);
            }
        }
    }
}
