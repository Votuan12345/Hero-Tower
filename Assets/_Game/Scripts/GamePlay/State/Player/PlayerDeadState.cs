namespace HeroTower.Player
{
    public class PlayerDeadState : PlayerBaseState
    {
        public PlayerDeadState(PlayerStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            player.SetInputEnabled(false);
        }

        public void OnRevived()
        {
            sm.ChangeState(sm.IdleState);
        }
    }
}
