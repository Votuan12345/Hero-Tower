using System.Collections.Generic;
using HeroTower.Map;

namespace HeroTower.Player
{
    public class PlayerMovingState : PlayerBaseState
    {
        public MapNode Destination { get; private set; }

        public PlayerMovingState(PlayerStateMachine sm) : base(sm) { }

        public void Setup(List<MapNode> path)
        {
            Destination = path[^1];
        }

        public void Setup(MapNode destination)
        {
            Destination = destination;
        }

        public override void OnEnter()
        {
            player.SetInputEnabled(false);
            spineAnimator.PlayMove();
        }

        public override void OnExit()
        {
            player.PathVisualizer?.HidePath();
        }
    }
}
