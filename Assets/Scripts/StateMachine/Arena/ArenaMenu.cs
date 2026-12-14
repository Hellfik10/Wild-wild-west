using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaMenu : MonoBehaviour
{
    [SerializeField] private PlayerSpawner _playerSpawner;
    [SerializeField] private WaveController _waves;
    [SerializeField] private ArenaScreens _screens;
    [SerializeField] private SpawnSmoke[] _smokeEntrances;

    private static bool _restartOnLoad;
    private StateMachine _states;
    private Player _player;
    private float _gameSpeed = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSceneEntry() => _restartOnLoad = false;

    private void Start()
    {
        if (_screens == null || _playerSpawner == null)
        {
            Debug.LogError("ArenaMenu requires the scene UI and player spawner.", this);
            enabled = false;
            return;
        }

        _player = _playerSpawner.Spawn();
        if (_player == null)
        {
            enabled = false;
            return;
        }

        PlayerInputHandler input = _player.GetComponent<PlayerInputHandler>();
        Health health = _player.GetComponent<Health>();
        if (_waves != null)
            _waves.Begin(health);

        _gameSpeed = Time.timeScale > 0f ? Time.timeScale : 1f;
        _screens.HUD.Bind(health, _player.GetComponent<HitscanWeapon>(), _player.GetComponent<PlayerEquipment>(),
            _player.GetComponent<ThirdPersonCameraController>(), _waves);
        _screens.SmokeOverlay.Bind(Camera.main, _smokeEntrances);

        _states = new StateMachine();
        _states.AddState(new MainMenuState(_states, _screens.MainMenu, SuspendGameplay));
        _states.AddState(new PlayingState(_states, _screens.HUD, input, _waves, ResumeGameplay));
        _states.AddState(new PauseState(_states, _screens.PauseMenu, input, SuspendGameplay, ReloadArena));
        _states.AddState(new ResultState(_states, _screens.ResultMenu, _waves, SuspendGameplay, ReloadArena));
        _states.AddState(new LoadingState(_states, _screens.LoadingScreen, gameObject.scene.name));

        bool restart = _restartOnLoad;
        _restartOnLoad = false;
        if (restart)
            _states.SetState<PlayingState>();
        else
            _states.SetState<MainMenuState>();
    }

    private void OnEnable() => _states?.SetState<MainMenuState>();

    private void OnDisable()
    {
        if (_states == null)
            return;

        _states.Clear();
        Time.timeScale = _gameSpeed;
    }

    private void Update() => _states?.Update();

    private void SuspendGameplay()
    {
        if (Time.timeScale > 0f)
            _gameSpeed = Time.timeScale;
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
