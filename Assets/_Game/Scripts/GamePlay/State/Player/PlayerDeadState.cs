namespace HeroTower.Player
{
    public class PlayerDeadState : PlayerBaseState
    {
        public int RevivePower { get; private set; }
        public HeroTower.Map.MapNode DeadNode { get; private set; }

        public void SetDeathContext(int revivePower, HeroTower.Map.MapNode deadNode)
        {
            RevivePower = revivePower;
            DeadNode    = deadNode;
        }
        
        public PlayerDeadState(PlayerStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            player.SetTimeScale(1.5f);
            player.SetInputEnabled(false);
        }

        public override void OnExit()
        {
            player.SetTimeScale(1f);
        }

        public void OnRevived(bool goIdle = true)
        {
            DeadNode = null;
            if (goIdle)
            {
                sm.ChangeState(sm.IdleState);
            }
        }
    }
}
