using UnityEngine;

public class PlayerJumpState : PlayerBaseState
{
    public PlayerJumpState(PlayerStateMachine sm) : base(sm)
    {
    }

    public override void OnEnter()
    {
        base.OnEnter();
        animator.SetBool(IsJump, true);
        animator.SetBool(IsMove, false);
        //AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxJump);

        if (player.SmokeEffect != null)
        {
            player.SmokeEffect.SetActive(false);
        }
    }

    public override void OnUpdate()
    {
        base.OnUpdate(); 
        player.TickJump(true);
        player.TickGravity();

        Vector2 move = player.Input.Move;
        
        player.TickMove(move, player.Input.AnalogMovement);

        if (player.VerticalVelocity < 0 && !player.Grounded)
        {
            sm.ChangeState(sm.FallState);
            return;
        }
    }

    public override void OnExit()
    {
        if (player.SmokeEffect != null)
        {
            player.SmokeEffect.SetActive(true);
        }
        base.OnExit();
    }
}