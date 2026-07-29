using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;

namespace HeroTower.Player
{
    public class PlayerEndRoomState : PlayerBaseState
    {
        private MapNode _targetNode;

        public PlayerEndRoomState(PlayerStateMachine sm) : base(sm) { }

        public void Setup(MapNode node) => _targetNode = node;

        public override void OnEnter()
        {
            player.SetInputEnabled(false);
            ExecuteAsync(player.InteractionToken).Forget();
        }

        private async UniTaskVoid ExecuteAsync(CancellationToken ct)
        {
            try
            {
                player.SpineAnimator.PlayIdle();
                
                var endRoom = _targetNode.Entities
                    .OfType<EndRoomEntity>()
                    .FirstOrDefault();
                
                if (endRoom != null)
                {
                    await endRoom.PlayOpenAsync(ct);

                    if (endRoom.CoinReward > 0)
                    {
                        await GameManager.Instance.PlayCoinRewardFlyAsync(
                            endRoom.CoinReward, endRoom.CoinFlyWorldPosition, ct);
                    }
                }
                
                EventBus<EndRoomRescuedEvent>.Raise(new EndRoomRescuedEvent
                {
                    NodeId = _targetNode.NodeId
                });
            }
            catch (OperationCanceledException) { }
        }
    }
}
