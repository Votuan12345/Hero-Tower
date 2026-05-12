namespace HeroTower.Player
{
    public class PlayerIdleState : PlayerBaseState
    {
        public PlayerIdleState(PlayerStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            player.SetInputEnabled(true);
        }
    }
}
