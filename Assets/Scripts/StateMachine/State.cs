public abstract class State
{
    protected State(StateMachine stateMachine)
    {
        Machine = stateMachine;
    }

    protected StateMachine Machine { get; }

    public virtual void Enter() { }

    public virtual void Update() { }

    public virtual void FixedUpdate() { }

    public virtual void Exit() { }
}
