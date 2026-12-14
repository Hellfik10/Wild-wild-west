using System;

internal sealed class ResultState : RoundMenuState
{
    private readonly WaveController _waves;

    public ResultState(StateMachine machine, ArenaMenuView view, WaveController waves, Action suspend, Action<bool> reload)
        : base(machine, view, suspend, reload)
    {
        _waves = waves;
    }

    public override void Enter()
    {
        View.SetTitle(_waves.Phase == WaveController.WavePhase.Victory ? "Арена пройдена" : "Поражение");
        base.Enter();
    }
}
