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
using Object = UnityEngine.Object;

namespace HeroTower.Player
{
    public class PlayerAttackState : PlayerBaseState
    {
        private InteractionResult _pendingResult;
        private MapNode _targetNode;
        private readonly List<EnemyEntity> enemies = new();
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
            // Enemy attack → player hurt → player die
            if (enemies.Count > 0)
            {
                var tasks = new List<UniTask>();
                
                foreach (var e in enemies)
                {
                    tasks.Add(e.PlayAttackAsync(ct));
                }
                
                await UniTask.WhenAll(tasks);
            }
            
            await player.PlayHurtAsync(ct);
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

            bool isBow = player.CurrentWeaponData != null && player.CurrentWeaponData.weaponType == WeaponType.Bow;
            if (isBow)
            {
                player.SpineAnimator.ShowIdleArrow(true);
            }
            
            await player.PlayAttackAsync(ct);
            
            if(isBow) player.SpineAnimator.ShowIdleArrow(false);
            
            if (enemies.Count > 0)
            {
                var tasks1 = new List<UniTask>();
                var tasks2 = new List<UniTask>();
                
                foreach (var e in enemies)
                {
                    tasks1.Add(e.PlayHurtAsync(ct));
                    tasks2.Add(e.PlayDieAsync(ct));
                }
                
                await UniTask.WhenAll(tasks1);
                await UniTask.WhenAll(tasks2);
            }

            ApplyPower();
            DefeatEntities(_targetNode);

            if (isBoss)
            {
                var boss = enemies[0] as BossEntity;
                if (boss != null) await boss.PlayChestAsync(ct);
            }

            player.SpineAnimator?.PlayIdle();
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
    }
}