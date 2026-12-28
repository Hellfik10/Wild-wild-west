using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ArenaMenu))]
public sealed class ArenaBootstrap : MonoBehaviour
{
    [SerializeField] private PlayerSpawner _playerSpawner;
    [SerializeField] private WaveController _waves;
    [SerializeField] private ArenaScreens _screens;
    [SerializeField] private SpawnSmoke[] _smokeEntrances;

    private void Start()
    {
        if (_screens == null || _playerSpawner == null)
        {
            Debug.LogError("ArenaBootstrap requires the scene UI and player spawner.", this);

            return;
        }

        Player player = _playerSpawner.Spawn();

        if (player == null)
        {
            return;
        }

        if (_waves != null)
        {
            _waves.Begin(player.GetComponent<Health>());
        }

        _screens.Bind(player, _waves, _smokeEntrances);

        PlayerInputHandler input = player.GetComponent<PlayerInputHandler>();
        var factory = new ArenaStateMachineFactory(_screens, input, _waves, gameObject.scene.name);
        GetComponent<ArenaMenu>().Initialize(player, factory);
    }
}
