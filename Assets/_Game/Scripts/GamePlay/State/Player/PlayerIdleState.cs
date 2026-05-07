using UnityEngine;

public class PlayerIdleState : PlayerBaseState
{
    public PlayerIdleState(PlayerStateMachine sm) : base(sm) { }

    public override void OnEnter()
    {
        animator.SetBool(IsMove, false);
        animator.SetBool(IsJump, false);
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        player.TickGravity();
        player.TickMove(Vector2.zero, player.Input.AnalogMovement);

        Vector2 move = player.Input.Move;

        if (move.sqrMagnitude > 0.01f)
        {
            sm.ChangeState(sm.RunState);
            return;
        }

        if (!player.Grounded)
        {
            sm.ChangeState(sm.FallState);
            return;
        }

        if (player.Input.Jump)
        {
            sm.ChangeState(sm.JumpState);
            return;
        }
    }

    public override void OnExit()
    {

    }
}