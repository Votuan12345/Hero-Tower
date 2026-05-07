public class PlayerHitState : PlayerBaseState
{
    private bool _isEndHit;
    private const float StopThreshold = 0.05f;
    
    public PlayerHitState(PlayerStateMachine sm) : base(sm) { }
    
    public override void OnEnter()
    {
        base.OnEnter();
        
        _isEndHit = false;

        animator.SetBool(IsMove, false);
        animator.SetBool(IsJump, false);
        animator.SetBool(IsHit, true);

       // AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxHit);
    }
    
    public override void OnUpdate()
    {
        base.OnUpdate();

        //player.MoveHitOnly();

        // if (!player.HitReaction.Active && !_isEndHit)
        // {
        //     _isEndHit = true;
        //     player.EndHit();
        //     return;
        // }
        //
        // if (!player.HitReaction.IsNearlyStopped(StopThreshold) || _isEndHit) return;
        // _isEndHit = true;
        // player.EndHit();
    }

    public override void OnExit()
    {
        base.OnExit();
        animator.SetBool(IsHit, false);
    }
}