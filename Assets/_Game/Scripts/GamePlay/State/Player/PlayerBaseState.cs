namespace HeroTower.Player
{
    public abstract class PlayerBaseState : IState
    {
        protected readonly PlayerStateMachine sm;
        protected readonly PlayerController player;

        protected PlayerBaseState(PlayerStateMachine sm)
        {
            this.sm = sm;
            player = sm.Player;
        }

        public virtual void OnEnter() { }
        public virtual void OnUpdate() { }
        public virtual void OnFixedUpdate() { }
        public virtual void OnExit() { }
    }
}
