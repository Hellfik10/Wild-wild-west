using UnityEngine;

[RequireComponent(typeof(Mover), typeof(PlayerInputHandler), typeof(ThirdPersonCameraController))]
[RequireComponent(typeof(PlayerEquipment), typeof(Health))]
public class Player : MonoBehaviour
{
    private const int NO_CURSOR_CAPTURE_FRAME = -1;

    [SerializeField, Min(1f)] private float _sprintMultiplier = 1.5f;
    [SerializeField, Min(0f)] private float _jumpHeight = 1.2f;

    private Mover _mover;
    private PlayerInputHandler _inputHandler;
    private ThirdPersonCameraController _cameraController;
    private PlayerEquipment _equipment;
    private Health _health;
    private Vector2 _moveInput;
    private bool _isSprinting;
    private bool _jumpRequested;
    private bool _aimHeld;
    private bool _attackRequested;
    private int _cursorCapturedFrame = NO_CURSOR_CAPTURE_FRAME;

    private void Awake()
    {
        _mover = GetComponent<Mover>();
        _inputHandler = GetComponent<PlayerInputHandler>();
        _cameraController = GetComponent<ThirdPersonCameraController>();
        _equipment = GetComponent<PlayerEquipment>();
        _health = GetComponent<Health>();
    }

    private void Start() => _cameraController.LockCursor();

    public void SuspendControl()
    {
        enabled = false;

        if (_inputHandler.isActiveAndEnabled)
        {
            _inputHandler.SetGameplayEnabled(false);
        }

        _cameraController.UnlockCursor();
    }

    public void ResumeControl()
    {
        if (_health.IsDead)
        {
            return;
        }

        enabled = true;

        if (_inputHandler.isActiveAndEnabled)
        {
            _inputHandler.SetGameplayEnabled(true);
        }

        _cameraController.LockCursor();
    }

    private void OnEnable()
    {
        _inputHandler.MoveInputChanged += HandleMoveInputChanged;
        _inputHandler.LookInputChanged += _cameraController.AddLookDelta;
        _inputHandler.SprintChanged += HandleSprintChanged;
        _inputHandler.JumpPressed += HandleJumpPressed;
        _inputHandler.FirePressed += RequestAttack;
        _cameraController.ViewUpdated += ResolveAttack;
        _inputHandler.SwitchWeaponPressed += _equipment.SwitchWeapon;
        _equipment.Changed += UpdateAiming;
        _inputHandler.AimChanged += HandleAimChanged;
        _inputHandler.ReloadPressed += _equipment.Reload;
        _inputHandler.CancelPressed += _cameraController.UnlockCursor;
        _inputHandler.PointerPressed += CaptureCursor;
        _health.Died += HandleDeath;
    }

    private void OnDisable()
    {
        _inputHandler.MoveInputChanged -= HandleMoveInputChanged;
        _inputHandler.LookInputChanged -= _cameraController.AddLookDelta;
        _inputHandler.SprintChanged -= HandleSprintChanged;
        _inputHandler.JumpPressed -= HandleJumpPressed;
        _inputHandler.FirePressed -= RequestAttack;
        _cameraController.ViewUpdated -= ResolveAttack;
        _inputHandler.SwitchWeaponPressed -= _equipment.SwitchWeapon;
        _equipment.Changed -= UpdateAiming;
        _inputHandler.AimChanged -= HandleAimChanged;
        _inputHandler.ReloadPressed -= _equipment.Reload;
        _inputHandler.CancelPressed -= _cameraController.UnlockCursor;
        _inputHandler.PointerPressed -= CaptureCursor;
        _health.Died -= HandleDeath;

        _moveInput = Vector2.zero;
        _isSprinting = false;
        _jumpRequested = false;
        _aimHeld = false;
        _attackRequested = false;
        _cameraController.SetAiming(false);
    }

    private void Update()
    {
        if (_health.IsDead)
        {
            _mover.MoveWithJump(Vector3.zero, Vector3.zero, 1f, 0f);

            return;
        }

        _cameraController.UpdateLook();

        Vector3 localDirection = new Vector3(_moveInput.x, 0f, _moveInput.y);
        Vector3 worldDirection = Quaternion.Euler(0f, _cameraController.Yaw, 0f) * localDirection;
        float speedMultiplier = _isSprinting ? _sprintMultiplier : 1f;
        float jumpHeight = _jumpRequested ? _jumpHeight : 0f;
        _jumpRequested = false;
        _mover.MoveWithJump(worldDirection, _cameraController.FlatForward, speedMultiplier, jumpHeight);
    }

    private void HandleMoveInputChanged(Vector2 input)
    {
        _moveInput = Vector2.ClampMagnitude(input, 1f);
    }

    private void HandleAimChanged(bool isAiming)
    {
        _aimHeld = isAiming;
        UpdateAiming();
    }

    private void UpdateAiming() => _cameraController.SetAiming(_aimHeld && _equipment.Selected == PlayerEquipment.Slot.Revolver);

    private void RequestAttack()
    {
        if (Cursor.lockState == CursorLockMode.Locked && _cursorCapturedFrame != Time.frameCount)
        {
            _attackRequested = true;
        }
    }

    private void ResolveAttack()
    {
        bool attack = _attackRequested && Cursor.lockState == CursorLockMode.Locked &&
            _cursorCapturedFrame != Time.frameCount;
        _attackRequested = false;

        if (_health.IsDead)
        {
            return;
        }

        _equipment.ResolveAttack(attack, _cameraController.AimBlend);
    }

    private void CaptureCursor()
    {
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            return;
        }

        _cursorCapturedFrame = Time.frameCount;
        _cameraController.LockCursor();
    }

    private void HandleSprintChanged(bool isSprinting)
    {
        _isSprinting = isSprinting;
    }

    private void HandleJumpPressed()
    {
        _jumpRequested = true;
    }

    private void HandleDeath(Health health)
    {
        _moveInput = Vector2.zero;
        _cameraController.SetAiming(false);
        _inputHandler.enabled = false;
        _equipment.StopCombat();
    }
}
