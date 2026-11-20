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
    internal static class PlayerInteractionCommon
    {
        public static IRelicModifierView Relics => RelicManager.Instance;

        public static int PetBonusPerKill(PlayerController player) =>
            player != null && player.Pet != null ? player.Pet.KillRewardBonus(1) : 0;

        public static void ReturnToIdleIfAlive(PlayerController player)
        {
            if (player.StateMachine.IsState<PlayerDeadState>()) return;
            player.SetInputEnabled(true);
            player.StateMachine.ChangeState(player.StateMachine.IdleState);
            player.RefreshReachableGroundRings();
        }

        public static void RaiseItemNodeCommitEvents(PlayerController player, List<ItemAppliedEvent> appliedItems,
            ItemDataSO receivedWeapon, bool hasPowerEffect)
        {
            foreach (var applied in appliedItems)
                EventBus<ItemAppliedEvent>.Raise(applied);

            if (receivedWeapon != null)
            {
                EventBus<WeaponReceivedEvent>.Raise(new WeaponReceivedEvent
                {
                    WeaponItem = receivedWeapon,
                    Source = WeaponSource.Map
                });
            }

            if (hasPowerEffect)
                RaiseNodePowerEffect(player);
        }

        public static void RaiseNodePowerEffect(PlayerController player) =>
            EventBus<NodePowerEffectEvent>.Raise(new NodePowerEffectEvent { NodeId = player.CurrentNode?.NodeId });

        public static void PlayClaimItemSfx()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxClaimItem);
        }

        public static void PlayGetPointSfx()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxGetPoint);
        }
    }
}
