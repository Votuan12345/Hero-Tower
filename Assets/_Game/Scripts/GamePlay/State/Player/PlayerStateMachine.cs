using UnityEngine;
using System;
using Game.Player;

public class PlayerStateMachine : StateMachine
{
    // locomotion
    public readonly PlayerIdleState IdleState;
    public readonly PlayerRunState RunState;
    public readonly PlayerJumpState JumpState;
    public readonly PlayerFallState FallState;
    public readonly PlayerHitState HitState;
    
    public readonly PlayerController player;
    public readonly Animator animator;
    
    public event Action OnStateChanged;

    public PlayerStateMachine(PlayerController player, Animator animator)
    {
        this.player = player;
        this.animator = animator;
        
        IdleState = new PlayerIdleState(this);
        RunState = new PlayerRunState(this);
        JumpState = new PlayerJumpState(this);
        FallState = new PlayerFallState(this);
        HitState = new PlayerHitState(this);
    }

    public override void ChangeState(IState state, bool force = false)
    {
        base.ChangeState(state, force);

        if (force || state != _currentState)
        {
            OnStateChanged?.Invoke();
        }
    }
}
