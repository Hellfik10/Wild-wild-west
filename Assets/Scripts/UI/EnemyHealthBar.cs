using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public sealed class EnemyHealthBar : MonoBehaviour
{
    [SerializeField, Min(0f)] private float _height = 2.05f;
    [SerializeField] private EnemyHealthBarView _viewPrefab;

    private Health _health;
    private EnemyEntrance _entrance;
    private Camera _camera;
    private EnemyHealthBarView _view;

    private void Awake()
    {
        _health = GetComponent<Health>();
        _entrance = GetComponent<EnemyEntrance>();
        _camera = Camera.main;

        if (_viewPrefab != null)
        {
            _view = Instantiate(_viewPrefab);
        }
    }

    private void OnEnable()
    {
        _health.Changed += RefreshHealth;

        RefreshHealth(_health);
    }

    private void Start() => RefreshHealth(_health);

    private void OnDisable()
    {
        _health.Changed -= RefreshHealth;

        if (_view != null)
        {
            _view.SetVisible(false);
        }
    }

    private void OnDestroy()
    {
        if (_view != null)
        {
            Destroy(_view.gameObject);
        }
    }

    private void LateUpdate()
    {
        if (_view == null)
        {
            return;
        }

        if (_camera == null || _health.IsDead || (_entrance != null && _entrance.IsConcealed))
        {
            _view.SetVisible(false);

            return;
        }

        Vector3 anchor = transform.position + Vector3.up * _height;
        Vector3 viewport = _camera.WorldToViewportPoint(anchor);
        bool inView = viewport.z >= _camera.nearClipPlane && viewport.z <= _camera.farClipPlane &&
            viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
        bool occluded = inView && Physics.Linecast(_camera.transform.position, anchor, out RaycastHit hit,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(transform);

        _view.SetVisible(inView && !occluded);

        if (inView && !occluded)
        {
            _view.Position(anchor, _camera, viewport.z);
        }
    }

    private void RefreshHealth(Health health)
    {
        if (_view != null)
        {
            _view.SetHealth(Mathf.Clamp01(health.CurrentHealth / health.MaxHealth));
        }
    }
}
