namespace HeroTower.Player
{
    public abstract class PlayerBaseState : IState
    {
        protected readonly PlayerStateMachine sm;
        protected readonly PlayerController player;
        protected readonly PlayerSpineAnimator spineAnimator;
        
        protected PlayerBaseState(PlayerStateMachine sm)
        {
            this.sm = sm;
            player = sm.Player;
            spineAnimator = sm.Player.SpineAnimator;
        }

        public virtual void OnEnter() { }
        public virtual void OnUpdate() { }
        public virtual void OnFixedUpdate() { }
        public virtual void OnExit() { }
    }
}
