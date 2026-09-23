using System;

namespace HeroTower.Player
{
    public class PlayerStateMachine : StateMachine
    {
        public readonly PlayerIdleState IdleState;
        public readonly PlayerMovingState MovingState;
        public readonly PlayerAttackState AttackState;
        public readonly PlayerRangeAttackState RangeAttackState;
        public readonly PlayerDeadState DeadState;
        public readonly PlayerEndRoomState EndRoomState;
        public readonly PlayerSaveTheGirlState SaveTheGirlState;
        
        public readonly PlayerController Player;

        public event Action OnStateChanged;

        public PlayerStateMachine(PlayerController player)
        {
            Player = player;

            IdleState = new PlayerIdleState(this);
            MovingState = new PlayerMovingState(this);
            AttackState = new PlayerAttackState(this);
            RangeAttackState = new PlayerRangeAttackState(this);
            DeadState = new PlayerDeadState(this);
            EndRoomState = new PlayerEndRoomState(this);
            SaveTheGirlState = new PlayerSaveTheGirlState(this);
        }

        public override void ChangeState(IState state, bool force = false)
        {
            var hasChanged = force || state != _currentState;
            if (!hasChanged)
            {
                if (state == IdleState)
                    IdleState.OnIdleReentryRequested(); 
                return;
            }

            base.ChangeState(state, force);
            OnStateChanged?.Invoke();
        }

        public bool IsState<T>() where T : IState => _currentState is T;
    }
}
