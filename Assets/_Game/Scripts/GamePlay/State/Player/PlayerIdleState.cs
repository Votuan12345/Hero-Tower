namespace HeroTower.Player
{
    public class PlayerIdleState : PlayerBaseState
    {
        public PlayerIdleState(PlayerStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            player.ClearProjectedPower();

            if (player.HasPendingRangeAttackers && !player.IsRangeAttackHeld) 
            {
                player.SetInputEnabled(false);
                return;
            }

            player.SetInputEnabled(true);
            player.NotifyIdleStateEnteredFromState();
        }

        public override void OnUpdate()
        {
            if (player.IsRangeAttackHeld) return; 

            if (!player.TryConsumePendingRangeAttackers(out var attackers))
                return;

            player.ResetInteractionCts();
            sm.RangeAttackState.Setup(attackers);
            sm.ChangeState(sm.RangeAttackState);
        }
    }
}