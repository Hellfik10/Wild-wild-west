using System;

internal abstract class RoundMenuState : State
{
    protected readonly ArenaMenuView View;
    private readonly Action _suspend;
    private readonly Action<bool> _reload;

    protected RoundMenuState(StateMachine machine, ArenaMenuView view, Action suspend, Action<bool> reload) : base(machine)
    {
        View = view;
        _suspend = suspend;
        _reload = reload;
    }

    public override void Enter()
    {
        _suspend();

        View.Restart += Restart;
        View.MainMenu += ReturnToMenu;

        View.Show();
    }

    public override void Exit()
    {
        View.Restart -= Restart;
        View.MainMenu -= ReturnToMenu;

        View.Hide();
    }

    protected void Restart() => _reload(true);

    private void ReturnToMenu() => _reload(false);
}
