using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaMenu : MonoBehaviour
{
    private static bool _restartOnLoad;

    private StateMachine _states;
    private Player _player;
    private float _gameSpeed = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSceneEntry() => _restartOnLoad = false;

    internal void Initialize(Player player, ArenaStateMachineFactory factory)
    {
        _player = player;
        _gameSpeed = Time.timeScale > 0f ? Time.timeScale : 1f;
        _states = factory.Create(SuspendGameplay, ResumeGameplay, ReloadArena);

        if (isActiveAndEnabled)
        {
            EnterArena();
        }
    }

    private void OnEnable()
    {
        if (_states != null)
        {
            EnterArena();
        }
    }

    private void EnterArena()
    {
        bool restart = _restartOnLoad;
        _restartOnLoad = false;

        if (restart)
        {
            _states.SetState<PlayingState>();
        }
        else
        {
            _states.SetState<MainMenuState>();
        }
    }

    private void OnDisable()
    {
        if (_states == null)
        {
            return;
        }

        _states.Clear();
        Time.timeScale = _gameSpeed;
    }

    private void Update() => _states?.Update();

    private void SuspendGameplay()
    {
        if (Time.timeScale > 0f)
        {
            _gameSpeed = Time.timeScale;
        }

        Time.timeScale = 0f;
        _player.SuspendControl();
    }

    private void ResumeGameplay()
    {
        Time.timeScale = _gameSpeed;
        _player.ResumeControl();
    }

    private void ReloadArena(bool playImmediately)
    {
        _restartOnLoad = playImmediately;
        _states.SetState<LoadingState>();
    }
}
