using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WaveController : MonoBehaviour
{
    public enum WavePhase
    {
        Waiting,
        Spawning,
        Fighting,
        Boss,
        Victory,
        Defeat
    }

    [Serializable]
    private sealed class SpawnGroup
    {
        public Enemy Prefab = null;
        [Min(1)] public int Count = 1;
    }

    [Serializable]
    private sealed class Wave
    {
        public SpawnGroup[] Groups = Array.Empty<SpawnGroup>();
        public Enemy Boss = null;
    }

    private sealed class SpawnedEnemy
    {
        public readonly Enemy Prefab;
        public Enemy Instance;

        public SpawnedEnemy(Enemy prefab)
        {
            Prefab = prefab;
        }
    }

    [SerializeField] private NavMeshSurface _navigationSurface;
    [SerializeField] private EnemySpawner[] _spawners;
    [SerializeField] private Wave[] _waves;
    [SerializeField, Min(0f)] private float _openingDelay = 3f;
    [SerializeField, Min(0f)] private float _betweenWavesDelay = 5f;
    [SerializeField, Min(0.1f)] private float _spawnInterval = 1f;

    private readonly List<SpawnedEnemy> _alive = new List<SpawnedEnemy>();
    private readonly Queue<Enemy> _pending = new Queue<Enemy>();
    private Health _target;
    private int _nextSpawner;
    private float _nextActionTime;

    public int WaveNumber { get; private set; }
    public int WaveCount => _waves?.Length ?? 0;

    public int RemainingEnemies => _alive.Count + _pending.Count +
        (Phase == WavePhase.Waiting || Phase == WavePhase.Spawning || Phase == WavePhase.Fighting ? 1 : 0);

    public float SecondsUntilWave => Mathf.Max(0f, _nextActionTime - Time.time);
    public WavePhase Phase { get; private set; }
    public bool IsFinished => Phase == WavePhase.Victory || Phase == WavePhase.Defeat;

    public event Action Finished;

    public void Begin(Health target)
    {
        if (WaveNumber > 0)
        {
            return;
        }

        _target = target;

        if (!HasValidSetup())
        {
            Debug.LogError("WaveController requires a target, spawners and waves with enemy groups and a boss.", this);
            enabled = false;

            return;
        }

        if (_navigationSurface != null && _navigationSurface.navMeshData == null)
        {
            _navigationSurface.BuildNavMesh();
        }

        PrepareNextWave(_openingDelay);
    }

    private void Update()
    {
        if (WaveNumber == 0 || IsFinished || Time.timeScale == 0f)
        {
            return;
        }

        if (_target == null || _target.IsDead)
        {
            Finish(WavePhase.Defeat);

            return;
        }

        foreach (SpawnedEnemy enemy in _alive)
        {
            if (enemy.Instance != null)
            {
                if (enemy.Instance.isActiveAndEnabled)
                {
                    continue;
                }

                enemy.Instance.Died -= HandleEnemyDeath;

                Destroy(enemy.Instance.gameObject);
            }

            SpawnInstance(enemy);
        }

        if (Phase == WavePhase.Fighting)
        {
            if (_alive.Count == 0)
            {
                Spawn(_waves[WaveNumber - 1].Boss);
                Phase = WavePhase.Boss;
            }

            return;
        }

        if (Phase == WavePhase.Boss)
        {
            if (_alive.Count > 0)
            {
                return;
            }

            if (WaveNumber == WaveCount)
            {
                Finish(WavePhase.Victory);
            }
            else
            {
                PrepareNextWave(_betweenWavesDelay);
            }

            return;
        }

        if (Time.time < _nextActionTime)
        {
            return;
        }

        Spawn(_pending.Dequeue());
        _nextActionTime = Time.time + _spawnInterval;
        Phase = _pending.Count == 0 ? WavePhase.Fighting : WavePhase.Spawning;
    }

    private void Finish(WavePhase outcome)
    {
        Phase = outcome;
        Finished?.Invoke();
    }

    private void Spawn(Enemy prefab)
    {
        SpawnedEnemy enemy = new SpawnedEnemy(prefab);
        SpawnInstance(enemy);
        _alive.Add(enemy);
    }

    private void SpawnInstance(SpawnedEnemy enemy)
    {
        EnemySpawner spawner = _spawners[_nextSpawner];
        _nextSpawner = (_nextSpawner + 1) % _spawners.Length;
        enemy.Instance = spawner.Spawn(enemy.Prefab, _target);

        enemy.Instance.Died += HandleEnemyDeath;
    }

    private void HandleEnemyDeath(Enemy enemy)
    {
        enemy.Died -= HandleEnemyDeath;

        _alive.RemoveAll(entry => ReferenceEquals(entry.Instance, enemy));
    }

    private void OnDestroy()
    {
        foreach (SpawnedEnemy enemy in _alive)
        {
            if (enemy.Instance != null)
            {
                enemy.Instance.Died -= HandleEnemyDeath;
            }
        }
    }

    private void PrepareNextWave(float delay)
    {
        Wave wave = _waves[WaveNumber];
        WaveNumber++;

        foreach (SpawnGroup group in wave.Groups)
        {
            for (int i = 0; i < group.Count; i++)
                _pending.Enqueue(group.Prefab);
        }

        _nextActionTime = Time.time + delay;
        Phase = WavePhase.Waiting;
    }

    private bool HasValidSetup()
    {
        if (_target == null || _spawners == null || _spawners.Length == 0 || WaveCount == 0)
        {
            return false;
        }

        foreach (EnemySpawner spawner in _spawners)
        {
            if (spawner == null)
            {
                return false;
            }
        }

        foreach (Wave wave in _waves)
        {
            if (wave == null || !IsSpawnable(wave.Boss) || wave.Groups == null || wave.Groups.Length == 0)
            {
                return false;
            }

            foreach (SpawnGroup group in wave.Groups)
            {
                if (group == null || !IsSpawnable(group.Prefab) || group.Count < 1)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool IsSpawnable(Enemy prefab)
    {
        return prefab != null && prefab.enabled && prefab.gameObject.activeSelf;
    }
}
