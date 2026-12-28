using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(WeaponMount))]
public sealed class MeleeWeapon : MonoBehaviour
{
    private const float STRIKE_ORIGIN_HEIGHT = 0.15f;

    [SerializeField] private GameObject _weaponPrefab;
    [SerializeField] private Vector3 _grip;
    [SerializeField] private Vector3 _gripEuler = new Vector3(21f, 24f, 98f);
    [SerializeField] private Vector3 _palmOffset = new Vector3(-0.012f, 0.014f, 0.077f);
    [SerializeField, Min(0f)] private float _damage = 45f;
    [SerializeField, Min(0.1f)] private float _reach = 1.65f;
    [SerializeField, Min(0.05f)] private float _radius = 0.55f;
    [SerializeField, Min(0.05f)] private float _attackInterval = 0.55f;
    [SerializeField, Min(0f)] private float _windup = 0.22f;
    [SerializeField] private LayerMask _hitMask = Physics.DefaultRaycastLayers;

    private float _nextAttackTime;
    private float _impactTime;
    private bool _impactPending;

    public event Action Attacked;

    internal bool TryMountOn(WeaponMount mount)
    {
        return mount.TryEquip(_weaponPrefab, _grip, _gripEuler, _palmOffset);
    }

    internal void CancelStrike() => _impactPending = false;

    internal void Attack()
    {
        if (!isActiveAndEnabled || _impactPending || Time.time < _nextAttackTime)
        {
            return;
        }

        _nextAttackTime = Time.time + _attackInterval;
        _impactTime = Time.time + Mathf.Min(_windup, _attackInterval);
        _impactPending = true;
        Attacked?.Invoke();
    }

    private void LateUpdate()
    {
        if (!_impactPending || Time.time < _impactTime)
        {
            return;
        }

        _impactPending = false;
        ApplyDamage();
    }

    private void OnDisable() => CancelStrike();

    private void ApplyDamage()
    {
        RaycastHit[] hits = Physics.SphereCastAll(transform.position + Vector3.up * STRIKE_ORIGIN_HEIGHT,
            _radius, transform.forward, _reach, _hitMask, QueryTriggerInteraction.Ignore);

        Collider closest = null;
        float closestDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.IsChildOf(transform) || hit.distance >= closestDistance)
            {
                continue;
            }

            closest = hit.collider;
            closestDistance = hit.distance;
        }

        if (closest != null && closest.GetComponentInParent<Enemy>() != null)
        {
            Health health = closest.GetComponentInParent<Health>();

            if (health != null)
            {
                health.TakeDamage(_damage);
            }
        }
    }
}
