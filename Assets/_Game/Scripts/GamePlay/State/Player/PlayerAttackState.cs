using System;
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

        public PlayerAttackState(PlayerStateMachine sm) : base(sm) { }

        public void Setup(InteractionResult result, MapNode targetNode)
        {
            _pendingResult = result;
            _targetNode    = targetNode;
        }

        public override void OnEnter()
        {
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
                var  enemy  = _targetNode.Entities.OfType<EnemyEntity>().FirstOrDefault();
                bool isBoss = enemy is BossEntity;

                // ── Boss Roar ─────────────────────────────────────────────────────
                enemy?.FaceTarget(player.transform.position);
                
                if (isBoss && enemy is BossEntity boss)
                {
                    await boss.PlayRoarAsync(ct);
                }

                if (isWin)
                    await ExecuteWinSequence(enemy, isBoss, ct);
                else
                    await ExecuteLoseSequence(enemy, ct);
            }
            catch (OperationCanceledException) { }
        }

        private async UniTask ExecuteLoseSequence(EnemyEntity enemy, CancellationToken ct)
        {
            // Enemy attack → player hurt → player die
            if (enemy != null)
                await enemy.PlayAttackAsync(ct);

            await player.PlayHurtAsync(ct);
            await player.PlayDieAsync(ct);
            
            sm.DeadState.SetDeathContext(_pendingResult.RevivePower, _targetNode);
            player.SetPower(0);
            
            EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
            sm.ChangeState(sm.DeadState);
        }
        
        private async UniTask ExecuteWinSequence(EnemyEntity enemy, bool isBoss, CancellationToken ct)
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
            
            if (enemy != null)
            {
                await enemy.PlayHurtAsync(ct);
                await enemy.PlayDieAsync(ct);
            }

            ApplyPower();
            DefeatEntities(_targetNode);

            if (isBoss && enemy is BossEntity boss)
                await boss.PlayChestAsync(ct);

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