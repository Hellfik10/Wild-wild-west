using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Enemy), typeof(Mover), typeof(EnemyNavigation))]
[RequireComponent(typeof(EnemyEntrance))]
public sealed class EnemyMelee : MonoBehaviour
{
    [SerializeField, Min(0f)] private float _detectionRange = 15f;
    [SerializeField, Min(0f)] private float _attackRange = 1.5f;
    [SerializeField, Min(0f)] private float _damage = 10f;
    [SerializeField, Min(0.1f)] private float _attackInterval = 1f;
    [SerializeField, Min(0f)] private float _windup = 0.3f;

    private Enemy _enemy;
    private Mover _mover;
    private EnemyNavigation _navigation;
    private EnemyEntrance _entrance;
    private CharacterController _body;
    private CombatRaycaster _raycaster;
    private float _nextAttackTime;
    private float _impactTime;
    private Health _attackTarget;

    public event Action Attacked;

    private void Awake()
    {
        _enemy = GetComponent<Enemy>();
        _mover = GetComponent<Mover>();
        _navigation = GetComponent<EnemyNavigation>();
        _entrance = GetComponent<EnemyEntrance>();
        _body = GetComponent<CharacterController>();
        _raycaster = new CombatRaycaster(transform);
    }

    private void Update()
    {
        if (!_enemy.isActiveAndEnabled || !_enemy.IsAlive)
        {
            _attackTarget = null;

            return;
        }

        Health target = _enemy.Target;

        if (target == null || target.IsDead)
        {
            _attackTarget = null;
            _mover.Move(Vector3.zero);

            return;
        }

        if (_entrance.TryEnterArena())
        {
            return;
        }

        Transform targetTransform = target.transform;
        Vector3 origin = transform.TransformPoint(_body.center);
        Vector3 targetPosition = targetTransform.position;
        Vector3 toTarget = targetPosition - origin;
        bool inRange = origin.IsEnoughClose(targetPosition, _attackRange) &&
            _raycaster.HasClearPath(origin, targetPosition, targetTransform);

        if (_attackTarget != null)
        {
            _mover.Move(Vector3.zero, toTarget);

            if (Time.time >= _impactTime)
            {
                if (_attackTarget == target && inRange)
                {
                    target.TakeDamage(_damage);
                }

                _attackTarget = null;
            }

            return;
        }

        if (!_enemy.PursueWithoutDetectionLimit && !origin.IsEnoughClose(targetPosition, _detectionRange))
        {
            _mover.Move(Vector3.zero);

            return;
        }

        if (!inRange)
        {
            _navigation.Chase(targetPosition);

            return;
        }

        _mover.Move(Vector3.zero, toTarget);

        if (Time.time >= _nextAttackTime)
        {
            _nextAttackTime = Time.time + _attackInterval;
            _impactTime = Time.time + Mathf.Min(_windup, _attackInterval);
            _attackTarget = target;
            Attacked?.Invoke();
        }
    }

    private void OnDisable()
    {
        _attackTarget = null;
    }
}
