using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public sealed class Enemy : MonoBehaviour
{
    [SerializeField] private Health _target;
    [SerializeField] private bool _pursueWithoutDetectionLimit;
    [SerializeField, Min(0f)] private float _despawnDelay = 0.8f;

    private Health _health;

    public bool IsAlive => _health != null && !_health.IsDead;
    public Health Target => _target;
    public bool PursueWithoutDetectionLimit => _pursueWithoutDetectionLimit;

    public event Action<Enemy> Died;

    public void KeepBodyFor(float seconds)
    {
        _despawnDelay = Mathf.Max(_despawnDelay, seconds);
    }

    public void Initialize(Health target)
    {
        _target = target;
        _pursueWithoutDetectionLimit = true;
    }

    private void Awake()
    {
        _health = GetComponent<Health>();

        _health.Died += HandleDeath;
    }

    private void OnDestroy()
    {
        _health.Died -= HandleDeath;
    }

    private void HandleDeath(Health health)
    {
        foreach (Collider collider in GetComponentsInChildren<Collider>())
            collider.enabled = false;

        Destroy(gameObject, _despawnDelay);
        Died?.Invoke(this);
    }
}
