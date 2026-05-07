using UnityEngine;

public class PlayerFallState : PlayerBaseState
{
    public PlayerFallState(PlayerStateMachine sm) : base(sm)
    {
    }

    public override void OnEnter()
    {
        base.OnEnter();
        animator.SetBool(IsMove, false);
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        player.TickGravity();
        player.TickMove(
            player.Input.Move,
            player.Input.AnalogMovement
        );

        Vector2 move = player.Input.Move;
        
        if (player.Grounded)
        {
            if(move.sqrMagnitude > 0.01f)
            {
                sm.ChangeState(sm.RunState);
            }
            else sm.ChangeState(sm.IdleState);

            return;
        }
    }

    public override void OnExit()
    {
        base.OnExit();
        animator.SetBool(IsJump, false);
    }
}