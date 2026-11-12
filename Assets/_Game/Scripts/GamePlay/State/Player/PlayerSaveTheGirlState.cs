using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;

namespace HeroTower.Player
{
    public class PlayerSaveTheGirlState : PlayerBaseState
    {
        private MapNode _targetNode;

        public PlayerSaveTheGirlState(PlayerStateMachine sm) : base(sm) { }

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
                if (_targetNode == null)
                    return;

                var princess = _targetNode.Entities
                    .OfType<PrincessEntity>()
                    .FirstOrDefault();

                if (princess != null)
                {
                    PlayGoalCameraZoom(princess.transform.position, ct);
                    await player.MoveToPrincessInteractionPointAsync(princess, ct);

                    player.FaceTarget(princess.transform.position);

                    await PlayUnshackleAsync(princess, ct);

                    princess.SetFacing(player.transform.position.x >= princess.transform.position.x);
                    princess.PlayDanceLoop();
                }

                EventBus<PrincessRescuedEvent>.Raise(new PrincessRescuedEvent
                {
                    NodeId = _targetNode.NodeId
                });
            }
            catch (OperationCanceledException) { }
        }

        private async UniTask PlayUnshackleAsync(PrincessEntity princess, CancellationToken ct)
        {
            var animator = player.SpineAnimator;
            if (animator == null)
            {
                await princess.PlayRopeUntieAsync(ct);
                return;
            }

            var unshackle = animator.PlayUnshackleAsync(ct);
            await UniTask.Delay(TimeSpan.FromSeconds(animator.UnshackleRopeReleaseTime), cancellationToken: ct);
            await UniTask.WhenAll(unshackle, princess.PlayRopeUntieAsync(ct));
        }
    }
}
