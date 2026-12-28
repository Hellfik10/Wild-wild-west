using System;

internal sealed class ArenaStateMachineFactory
{
    private readonly ArenaScreens _screens;
    private readonly PlayerInputHandler _input;
    private readonly WaveController _waves;
    private readonly string _sceneName;

    public ArenaStateMachineFactory(ArenaScreens screens, PlayerInputHandler input, WaveController waves, string sceneName)
    {
        _screens = screens;
        _input = input;
        _waves = waves;
        _sceneName = sceneName;
    }

    public StateMachine Create(Action suspend, Action resume, Action<bool> reload)
    {
        var states = new StateMachine();
        states.AddState(new MainMenuState(states, _screens.MainMenu, suspend));
        states.AddState(new PlayingState(states, _screens.HUD, _input, _waves, resume));
        states.AddState(new PauseState(states, _screens.PauseMenu, _input, suspend, reload));
        states.AddState(new ResultState(states, _screens.ResultMenu, _waves, suspend, reload));
        states.AddState(new LoadingState(states, _screens.LoadingScreen, _sceneName));

        return states;
    }
}
