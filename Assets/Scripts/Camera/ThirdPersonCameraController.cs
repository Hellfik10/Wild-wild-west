using System;
using UnityEngine;

public sealed class ThirdPersonCameraController : MonoBehaviour
{
    private const float MIN_DISTANCE_FROM_WALL = 0.15f;
    private const float MIN_CAMERA_OFFSET = 0.1f;
    private const float CAMERA_COLLISION_RADIUS = 0.2f;
    private const float INITIAL_PITCH_DEGREES = 15f;
    private const float AIM_HUD_BLEND_THRESHOLD = 0.5f;

    [SerializeField, Min(0.1f)] private float _cameraDistance = 4f;
    [SerializeField, Min(0f)] private float _cameraHeight = 1.5f;
    [SerializeField, Min(0f)] private float _shoulderOffset = 0.65f;
    [SerializeField, Min(0f)] private float _mouseSensitivity = 0.12f;
    [SerializeField] private float _minPitch = -75f;
    [SerializeField] private float _maxPitch = 35f;
    [SerializeField, Min(0.1f)] private float _aimCameraDistance = 2.5f;
    [SerializeField, Min(0f)] private float _aimCameraHeight = 1.55f;
    [SerializeField, Min(0f)] private float _aimShoulderOffset = 0.45f;
    [SerializeField, Range(20f, 90f)] private float _aimFieldOfView = 45f;
    [SerializeField, Min(0.1f)] private float _aimTransitionSpeed = 8f;

    private Camera _playerCamera;
    private float _yaw;
    private float _pitch = INITIAL_PITCH_DEGREES;
    private Vector2 _lookDelta;
    private float _aimBlend;
    private bool _isAiming;
    private float _defaultFieldOfView;

    public float Yaw => _yaw;
    public Vector3 FlatForward => Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
    public bool IsAiming => _aimBlend > AIM_HUD_BLEND_THRESHOLD;
    public float AimBlend => _aimBlend;

    public event Action ViewUpdated;

    private void Awake()
    {
        _playerCamera = Camera.main;

        if (_playerCamera == null)
        {
            Debug.LogError("Third-person camera requires a camera tagged MainCamera.", this);
        }
        else
        {
            _defaultFieldOfView = _playerCamera.fieldOfView;
        }

        _yaw = transform.eulerAngles.y;
    }

    public void AddLookDelta(Vector2 lookDelta)
    {
        _lookDelta += lookDelta;
    }

    public void SetAiming(bool isAiming)
    {
        _isAiming = isAiming;
    }

    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _lookDelta = Vector2.zero;
    }

    public void UpdateLook()
    {
        if (_playerCamera == null)
        {
            return;
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            _yaw += _lookDelta.x * _mouseSensitivity;
            _pitch = Mathf.Clamp(
                _pitch - _lookDelta.y * _mouseSensitivity,
                _minPitch,
                _maxPitch);
        }

        _lookDelta = Vector2.zero;
    }

    private void LateUpdate()
    {
        UpdateView();
        ViewUpdated?.Invoke();
    }

    private void UpdateView()
    {
        if (_playerCamera == null)
        {
            return;
        }

        UpdateLook();

        _aimBlend = Mathf.MoveTowards(
            _aimBlend,
            _isAiming && Cursor.lockState == CursorLockMode.Locked ? 1f : 0f,
            _aimTransitionSpeed * Time.deltaTime);

        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 target = transform.position + Vector3.up *
            Mathf.Lerp(_cameraHeight, _aimCameraHeight, _aimBlend);
        float shoulderOffset = Mathf.Lerp(_shoulderOffset, _aimShoulderOffset, _aimBlend);
        float distance = Mathf.Lerp(_cameraDistance, _aimCameraDistance, _aimBlend);
        Vector3 offset = rotation * new Vector3(shoulderOffset, 0f, -distance);
        Vector3 desiredPosition = target + offset;

        if (Physics.SphereCast(
                target,
                CAMERA_COLLISION_RADIUS,
                offset.normalized,
                out RaycastHit hit,
                offset.magnitude,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
        {
            desiredPosition = target + offset.normalized *
                Mathf.Max(hit.distance - MIN_DISTANCE_FROM_WALL, MIN_CAMERA_OFFSET);
        }

        _playerCamera.transform.SetPositionAndRotation(desiredPosition, rotation);
        _playerCamera.fieldOfView = Mathf.Lerp(
            _defaultFieldOfView,
            _aimFieldOfView,
            _aimBlend);
    }
}
