using UnityEngine;
using System;

public class PlayerStateMachine : StateMachine
{
    // locomotion
    public readonly Animator animator;

    public event Action OnStateChanged;

    public PlayerStateMachine(Animator animator)
    {
        this.animator = animator;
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
