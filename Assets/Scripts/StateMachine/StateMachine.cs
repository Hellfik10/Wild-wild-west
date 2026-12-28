using System;
using System.Collections.Generic;

public sealed class StateMachine
{
    private readonly Dictionary<Type, State> _states = new Dictionary<Type, State>();
    private State _currentState;
    private bool _isChangingState;

    public void AddState(State state)
    {
        if (state == null)
        {
            throw new ArgumentNullException(nameof(state));
        }

        _states.Add(state.GetType(), state);
    }

    public void SetState<T>() where T : State
    {
        if (!_states.TryGetValue(typeof(T), out State state))
        {
            throw new InvalidOperationException($"State {typeof(T).Name} has not been registered.");
        }

        ChangeState(state);
    }

    public void Update()
    {
        _currentState?.Update();
    }

    public void FixedUpdate()
    {
        _currentState?.FixedUpdate();
    }

    public void Clear()
    {
        ChangeState(null);
    }

    private void ChangeState(State nextState)
    {
        if (_isChangingState)
        {
            throw new InvalidOperationException("Change states outside Enter and Exit callbacks.");
        }

        if (ReferenceEquals(_currentState, nextState))
        {
            return;
        }

        _isChangingState = true;

        try
        {
            _currentState?.Exit();
            _currentState = nextState;
            _currentState?.Enter();
        }
        finally
        {
            _isChangingState = false;
        }
    }
}
