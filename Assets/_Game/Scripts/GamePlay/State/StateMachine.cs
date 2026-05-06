
public class StateMachine
{
    protected IState _currentState;

    public IState CurrentState => _currentState;

    public void OnUpdate() => CurrentState?.OnUpdate();
    public void OnFixedUpdate() => CurrentState?.OnFixedUpdate();

    public virtual void ChangeState(IState state, bool force = false)
    {
        if (force || state != _currentState)
        {
            _currentState?.OnExit();
            _currentState = state;
            _currentState?.OnEnter();
        }
    }
}
