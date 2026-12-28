using System;
using UnityEngine;

internal sealed class ResultState : RoundMenuState
{
    private const float DEFEAT_DISPLAY_SECONDS = 2f;

    private readonly WaveController _waves;
    private float? _restartTime;

    public ResultState(StateMachine machine, ArenaMenuView view, WaveController waves, Action suspend, Action<bool> reload)
        : base(machine, view, suspend, reload)
    {
        _waves = waves;
    }

    public override void Enter()
    {
        bool defeated = _waves.Phase == WaveController.WavePhase.Defeat;
        View.SetTitle(defeated ? "Поражение" : "Victory");
        base.Enter();
        _restartTime = defeated ? Time.unscaledTime + DEFEAT_DISPLAY_SECONDS : null;
    }

    public override void Update()
    {
        if (_restartTime.HasValue && Time.unscaledTime >= _restartTime.Value)
        {
            Restart();
        }
    }
}
