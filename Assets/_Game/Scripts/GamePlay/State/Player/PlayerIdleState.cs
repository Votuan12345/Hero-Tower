namespace HeroTower.Player
{
    public class PlayerIdleState : PlayerBaseState
    {
        private bool _deferredIdleNotify;

        public PlayerIdleState(PlayerStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            player.ClearProjectedPower();

            if (player.IsRangeAttackHeld)
            {
                player.SetInputEnabled(false);
                _deferredIdleNotify = true;
                return;
            }

            EnterIdleCore();
        }

        public override void OnExit()
        {
            _deferredIdleNotify = false;
        }

        public override void OnUpdate()
        {
            if (player.IsRangeAttackHeld || _deferredIdleNotify) return;

            if (!player.TryConsumePendingRangeAttackers(out var attackers))
                return;

            player.ResetInteractionCts();
            sm.RangeAttackState.Setup(attackers);
            sm.ChangeState(sm.RangeAttackState);
        }

        /// <summary>
        /// Goi khi co flow yeu cau vao Idle trong luc da o Idle (ChangeState bi skip vi cung state).
        /// Chi co tac dung neu dang no event tu luc revive.
        /// </summary>
        public void OnIdleReentryRequested()
        {
            if (!_deferredIdleNotify || player.IsRangeAttackHeld) return;

            _deferredIdleNotify = false;
            EnterIdleCore();
        }

        private void EnterIdleCore()
        {
            if (player.HasPendingRangeAttackers)
            {
                player.SetInputEnabled(false);
                return;
            }

            player.SetInputEnabled(true);
            player.NotifyIdleStateEnteredFromState();
        }
    }
}