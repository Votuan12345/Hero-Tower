namespace HeroTower.Player
{
    public class PlayerAttackState : PlayerBaseState
    {
        public PlayerAttackState(PlayerStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            player.SetInputEnabled(false);
        }
    }
}
