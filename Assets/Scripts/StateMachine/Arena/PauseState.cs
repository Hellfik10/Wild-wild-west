using System;

internal sealed class PauseState : RoundMenuState
{
    private readonly PlayerInputHandler _input;

    public PauseState(StateMachine machine, ArenaMenuView view, PlayerInputHandler input, Action suspend, Action<bool> reload)
        : base(machine, view, suspend, reload)
    {
        _input = input;
    }

    public override void Enter()
    {
        base.Enter();

        View.Primary += Continue;
        _input.CancelPressed += Continue;
    }

    public override void Exit()
    {
        View.Primary -= Continue;
        _input.CancelPressed -= Continue;

        base.Exit();
    }

    private void Continue() => Machine.SetState<PlayingState>();
}
