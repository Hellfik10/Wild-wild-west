using System;
using UnityEngine;

internal sealed class MainMenuState : State
{
    private readonly ArenaMenuView _view;
    private readonly Action _suspend;

    public MainMenuState(StateMachine machine, ArenaMenuView view, Action suspend) : base(machine)
    {
        _view = view;
        _suspend = suspend;
    }

    public override void Enter()
    {
        _suspend();

        _view.Primary += StartGame;
        _view.Quit += Quit;

        _view.Show();
    }

    public override void Exit()
    {
        _view.Primary -= StartGame;
        _view.Quit -= Quit;

        _view.Hide();
    }

    private void StartGame() => Machine.SetState<PlayingState>();

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
