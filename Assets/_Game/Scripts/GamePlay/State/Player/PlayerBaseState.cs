using UnityEngine;
using Game.Player;

public abstract class PlayerBaseState : IState
{
    protected PlayerStateMachine sm;
    protected PlayerController player;
    protected Animator animator;

    protected static readonly int IsMove = Animator.StringToHash("IsMove");
    protected static readonly int IsJump = Animator.StringToHash("IsJump");
    protected static readonly int IsHit = Animator.StringToHash("IsHit");

    protected PlayerBaseState(PlayerStateMachine sm)
    {
        this.sm = sm;
        player = sm.player;
        animator = sm.animator;
    }

    public virtual void OnEnter() { }
    public virtual void OnUpdate() { }
    public virtual void OnExit() { }
    public virtual void OnFixedUpdate() { }
}