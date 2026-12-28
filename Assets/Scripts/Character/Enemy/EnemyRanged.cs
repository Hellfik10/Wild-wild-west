using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Enemy), typeof(Mover), typeof(EnemyNavigation))]
[RequireComponent(typeof(EnemyEntrance))]
public sealed class EnemyRanged : MonoBehaviour
{
    private const float MIN_FIRE_ALIGNMENT_DOT = 0.95f;

    [SerializeField, Min(0f)] private float _detectionRange = 22f;
    [SerializeField, Min(0f)] private float _fireRange = 12f;
    [SerializeField, Min(0f)] private float _damage = 12f;
    [SerializeField, Range(0f, 1f)] private float _damageVariation = 0.1f;
    [SerializeField, Min(0.1f)] private float _shotInterval = 1.5f;
    [SerializeField, Min(0f)] private float _shotHeight = 1.35f;
    [SerializeField] private Vector3 _muzzleOffset = new Vector3(0f, 0.035f, 1.13f);

    private Enemy _enemy;
    private Mover _mover;
    private EnemyNavigation _navigation;
    private EnemyEntrance _entrance;
    private WeaponMount _mount;
    private CombatRaycaster _raycaster;
    private float _nextShotTime;
    private Health _aimTarget;
    private bool _shotRequested;
    private bool _muzzleBlocked;

    private void Awake()
    {
        _enemy = GetComponent<Enemy>();
        _mover = GetComponent<Mover>();
        _navigation = GetComponent<EnemyNavigation>();
        _entrance = GetComponent<EnemyEntrance>();
        _mount = GetComponent<WeaponMount>();
        _raycaster = new CombatRaycaster(transform);
    }

    private void OnEnable()
    {
        _nextShotTime = Time.time + _shotInterval;
        _muzzleBlocked = false;
    }

    private void Update()
    {
        _aimTarget = null;
        _shotRequested = false;

        if (!_enemy.isActiveAndEnabled || !_enemy.IsAlive)
        {
            return;
        }

        Vector3 origin = transform.TransformPoint(Vector3.up * _shotHeight);
        Health health = _enemy.Target;

        if (health == null || health.IsDead ||
            (!_enemy.PursueWithoutDetectionLimit && !origin.IsEnoughClose(health.transform.position, _detectionRange)))
        {
            _mover.Move(Vector3.zero);
            _nextShotTime = Time.time + _shotInterval;
            _muzzleBlocked = false;

            return;
        }

        if (_entrance.TryEnterArena())
        {
            return;
        }

        Transform target = health.transform;
        Vector3 targetPosition = target.position;
        Vector3 direction = Vector3.ProjectOnPlane(targetPosition - origin, Vector3.up).normalized;

        if (!origin.IsEnoughClose(targetPosition, _fireRange) || !_raycaster.HasClearPath(origin, targetPosition, target))
        {
            _navigation.Chase(targetPosition);
            _nextShotTime = Time.time + _shotInterval;
            _muzzleBlocked = false;

            return;
        }

        _aimTarget = health;

        if (_muzzleBlocked)
        {
            _navigation.Chase(targetPosition);

            return;
        }

        _mover.Move(Vector3.zero, direction);
        _shotRequested = Time.time >= _nextShotTime && Vector3.Dot(transform.forward, direction) >= MIN_FIRE_ALIGNMENT_DOT;
    }

    private void LateUpdate()
    {
        if (_aimTarget == null || _aimTarget.IsDead || !_enemy.IsAlive)
        {
            return;
        }

        Transform target = _aimTarget.transform;
        Vector3 position = target.position;

        if (_mount != null)
        {
            _mount.AimAt(_muzzleOffset, position);
        }

        Vector3 bodyOrigin = transform.TransformPoint(Vector3.up * _shotHeight);
        Vector3 muzzle = _mount != null ? _mount.GetMuzzlePosition(_muzzleOffset, bodyOrigin) : bodyOrigin;
        _muzzleBlocked = !_raycaster.HasClearPath(bodyOrigin, muzzle, target) ||
            !_raycaster.HasClearPath(muzzle, position, target);

        if (!_shotRequested || _muzzleBlocked)
        {
            return;
        }

        _nextShotTime = Time.time + _shotInterval;
        _aimTarget.TakeDamage(_damage * Random.Range(1f - _damageVariation, 1f + _damageVariation));
    }
}
