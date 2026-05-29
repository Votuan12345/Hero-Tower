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
            player.SetInputEnabled(false);
        }

        public void OnRevived()
        {
            DeadNode = null; 
            sm.ChangeState(sm.IdleState);
        }
    }
}
