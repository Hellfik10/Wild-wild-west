using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(WeaponMount))]
public sealed class HitscanWeapon : MonoBehaviour
{
    private const float HIT_TOLERANCE = 0.01f;
    private const float SHOT_AIM_HOLD_SECONDS = 0.15f;

    private static readonly Vector3 WeaponAnchor = new Vector3(0.3f, 1.15f, 0.2f);
    private static readonly Vector3 ReticleViewportPoint = new Vector3(0.5f, 0.5f, 0f);

    [SerializeField] private GameObject _weaponPrefab;
    [SerializeField] private Vector3 _grip = new Vector3(0f, 0.012f, -0.035f);
    [SerializeField] private Vector3 _gripEuler = new Vector3(0f, 0f, 90f);
    [SerializeField] private Vector3 _muzzleOffset = new Vector3(0f, 0.064f, 0.282f);
    [SerializeField, Min(0f)] private float _damage = 25f;
    [SerializeField, Range(0f, 1f)] private float _damageVariation = 0.1f;
    [SerializeField, Min(1f)] private float _range = 80f;
    [SerializeField, Min(1)] private int _magazineSize = 6;
    [SerializeField, Min(0.1f)] private float _reloadDuration = 1.25f;
    [SerializeField, Min(0.05f)] private float _shotInterval = 0.3f;
    [SerializeField] private LayerMask _hitMask = Physics.DefaultRaycastLayers;

    private Camera _playerCamera;
    private int _currentAmmo;
    private float _nextShotTime;
    private Coroutine _reloadCoroutine;
    private WeaponMount _mount;
    private CombatRaycaster _raycaster;
    private float _showShotAimUntil;

    public int CurrentAmmo => _currentAmmo;
    public int MagazineSize => _magazineSize;
    public bool IsReloading => _reloadCoroutine != null;

    public event System.Action Changed;

    private void Awake()
    {
        _magazineSize = Mathf.Max(1, _magazineSize);
        _currentAmmo = _magazineSize;
        _playerCamera = Camera.main;

        if (_playerCamera == null)
        {
            Debug.LogError("HitscanWeapon requires a camera tagged MainCamera.", this);
        }

        _mount = GetComponent<WeaponMount>();
        _raycaster = new CombatRaycaster(transform);
    }

    internal bool TryMountOn(WeaponMount mount)
    {
        return mount.TryEquip(_weaponPrefab, _grip, _gripEuler);
    }

    internal bool Fire()
    {
        if (!isActiveAndEnabled || IsReloading || Time.time < _nextShotTime)
        {
            return false;
        }

        if (_currentAmmo <= 0)
        {
            Reload();

            return false;
        }

        if (_playerCamera == null)
        {
            return false;
        }

        _currentAmmo--;
        _nextShotTime = Time.time + _shotInterval;

        Ray aimRay = GetAimRay();
        Vector3 aimPoint = GetAimPoint(aimRay);
        _showShotAimUntil = Time.time + SHOT_AIM_HOLD_SECONDS;
        _mount.AimTwoHanded(_muzzleOffset, aimPoint, 1f);

        Vector3 origin = transform.TransformPoint(Vector3.up * WeaponAnchor.y);
        Vector3 muzzle = _mount.GetMuzzlePosition(_muzzleOffset, transform.TransformPoint(WeaponAnchor + _muzzleOffset));

        Vector3 muzzleOffset = muzzle - origin;
        bool hitSomething = _raycaster.TryFindHit(new Ray(origin, muzzleOffset),
            muzzleOffset.magnitude, _hitMask, out RaycastHit impact);
        Vector3 shotDirection = aimPoint - muzzle;

        if (!hitSomething && Vector3.Dot(shotDirection, aimRay.direction) > 0f)
        {
            hitSomething = _raycaster.TryFindHit(new Ray(muzzle, shotDirection),
                Mathf.Min(_range, shotDirection.magnitude + HIT_TOLERANCE), _hitMask, out impact);
        }

        if (hitSomething)
        {
            Health targetHealth = impact.collider.GetComponentInParent<Health>();

            if (targetHealth != null)
            {
                targetHealth.TakeDamage(_damage * Random.Range(1f - _damageVariation, 1f + _damageVariation));
            }
        }

        Changed?.Invoke();

        return true;
    }

    internal void UpdateAimPose(float aimWeight)
    {
        if (!isActiveAndEnabled || _playerCamera == null)
        {
            return;
        }

        if (Time.time < _showShotAimUntil)
        {
            aimWeight = Mathf.Max(aimWeight, Mathf.Clamp01((_showShotAimUntil - Time.time) / SHOT_AIM_HOLD_SECONDS));
        }

        if (aimWeight > 0f)
        {
            _mount.AimTwoHanded(_muzzleOffset, GetAimPoint(GetAimRay()), aimWeight);
        }
    }

    private Ray GetAimRay() => _playerCamera.ViewportPointToRay(ReticleViewportPoint);

    private Vector3 GetAimPoint(Ray aimRay)
    {
        return _raycaster.TryFindHit(aimRay, _range, _hitMask, out RaycastHit hit)
            ? hit.point
            : aimRay.GetPoint(_range);
    }

    internal void Reload()
    {
        if (!isActiveAndEnabled || IsReloading || _currentAmmo >= _magazineSize)
        {
            return;
        }

        _reloadCoroutine = StartCoroutine(ReloadAfterDelay());
        Changed?.Invoke();
    }

    private IEnumerator ReloadAfterDelay()
    {
        yield return new WaitForSeconds(_reloadDuration);

        _currentAmmo = _magazineSize;
        _reloadCoroutine = null;
        Changed?.Invoke();
    }

    private void OnDisable()
    {
        if (_reloadCoroutine == null)
        {
            return;
        }

        StopCoroutine(_reloadCoroutine);
        _reloadCoroutine = null;
        Changed?.Invoke();
    }
}
