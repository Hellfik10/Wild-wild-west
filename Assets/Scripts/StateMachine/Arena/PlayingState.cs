using System;
using UnityEngine;

internal sealed class PlayingState : State
{
    private const float RESULT_DELAY_SECONDS = 1.2f;

    private readonly CombatHUD _hud;
    private readonly PlayerInputHandler _input;
    private readonly WaveController _waves;
    private readonly Action _resume;
    private float? _resultTime;

    public PlayingState(StateMachine machine, CombatHUD hud, PlayerInputHandler input, WaveController waves,
        Action resume) : base(machine)
    {
        _hud = hud;
        _input = input;
        _waves = waves;
        _resume = resume;
    }

    public override void Enter()
    {
        _resultTime = null;
        _resume();
        _hud.gameObject.SetActive(true);

        _input.CancelPressed += Pause;

        if (_waves != null)
        {
            _waves.Finished += ScheduleResult;

            if (_waves.IsFinished)
            {
                ScheduleResult();
            }
        }
    }

    public override void Update()
    {
        if (_resultTime.HasValue && Time.unscaledTime >= _resultTime.Value)
        {
            Machine.SetState<ResultState>();
        }
    }

    public override void Exit()
    {
        _input.CancelPressed -= Pause;

        if (_waves != null)
        {
            _waves.Finished -= ScheduleResult;
        }

        if (_hud != null)
        {
            _hud.gameObject.SetActive(false);
        }
    }

    private void ScheduleResult() => _resultTime = Time.unscaledTime + RESULT_DELAY_SECONDS;

    private void Pause()
    {
        if (!_resultTime.HasValue)
        {
            Machine.SetState<PauseState>();
        }
    }
}
