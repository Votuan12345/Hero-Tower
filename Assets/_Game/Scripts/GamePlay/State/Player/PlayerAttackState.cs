using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Gameplay;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerAttackState : PlayerBaseState
    {
        private InteractionResult _pendingResult;
        private MapNode _targetNode;
        private readonly List<EnemyEntity> enemies = new();
        private const float hurtDelay = 0.4f;
        
        public PlayerAttackState(PlayerStateMachine sm) : base(sm) { }

        public void Setup(InteractionResult result, MapNode targetNode)
        {
            _pendingResult = result;
            _targetNode    = targetNode;
        }

        public override void OnEnter()
        {
            enemies.Clear();
            player.SetInputEnabled(false);
            player.SpineAnimator?.PlayIdle();
            ExecuteAsync(player.InteractionToken).Forget();
        }

        // ─────────────────────────────────────────────────────────────────────────
        private async UniTaskVoid ExecuteAsync(CancellationToken ct)
        {
            try
            {
                bool isWin  = _pendingResult.ResultType == InteractionResultType.CombatWin;
                enemies.AddRange(_targetNode.Entities.OfType<EnemyEntity>());
                bool isBoss = enemies.Count == 1 && enemies[0] is BossEntity;

                // ── Boss Roar ─────────────────────────────────────────────────────
                foreach (var e in enemies)
                {
                    e.FaceTarget(player.transform.position);
                }
                
                if (isBoss)
                {
                    var boss = enemies[0] as BossEntity;
                    if (boss != null) await boss.PlayRoarAsync(ct);
                }

                if (isWin)
                    await ExecuteWinSequence(isBoss, ct);
                else
                    await ExecuteLoseSequence(ct);
            }
            catch (OperationCanceledException) { }
        }

        private async UniTask ExecuteLoseSequence(CancellationToken ct)
        {
            if (enemies.Count > 0)
            {
                await UniTask.WhenAll(
                    UniTask.WhenAll(enemies.Select(e => e.PlayAttackAsync(ct))),
                    DelayThenAsync(hurtDelay, () => player.PlayHurtAsync(ct), ct)
                );
            }
            
            await player.PlayDieAsync(ct);

            sm.DeadState.SetDeathContext(_pendingResult.RevivePower, _targetNode);
            player.SetPower(0);
            EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
            sm.ChangeState(sm.DeadState);
        }
        
        private async UniTask ExecuteWinSequence(bool isBoss, CancellationToken ct)
        {
            bool isAttackA = !player.LastAttackWasA;
            player.PlayCombatVFXAsync(isAttackA, ct).Forget();
            
            var targetPos = _targetNode.transform.position + new Vector3(0, 3f, 0);
            
            await UniTask.WhenAll(
                player.PlayAttackAsync(ct, targetPos),
                DelayThenAsync(hurtDelay, 
                    () => UniTask.WhenAll(enemies.Select(e => e.PlayHurtAsync(ct))), ct)
            );

            await UniTask.WhenAll(enemies.Select(e => e.PlayDieAsync(ct)));
            
            ApplyPower();

            player.SpineAnimator?.PlayIdle();
            
            DefeatEntities(_targetNode); 
            
            sm.ChangeState(sm.IdleState);
        }

        // ─────────────────────────────────────────────────────────────────────────
        private void ApplyPower()
        {
            if (_pendingResult.PowerMultiplier > 0f)
                player.SetPower(Mathf.RoundToInt(player.CurrentPower * _pendingResult.PowerMultiplier));
            else if (_pendingResult.PowerDelta != 0)
                player.SetPower(player.CurrentPower + _pendingResult.PowerDelta);
        }

        private static void DefeatEntities(MapNode node)
        {
            var targets = node.Entities.OfType<EnemyEntity>().ToList();
            foreach (var e in targets)
                e.OnDefeated();
        }
        
        private static async UniTask DelayThenAsync(
            float delay, Func<UniTask> action, CancellationToken ct)
        {
            if (delay > 0f)
                await UniTask.Delay(
                    TimeSpan.FromSeconds(delay), 
                    cancellationToken: ct);
            await action();
        }
    }
}
