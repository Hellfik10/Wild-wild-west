using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerInputHandler : MonoBehaviour
{
    private UnityInputSystem _inputActions;
    private UnityInputSystem.PlayerActions _playerActions;
    private UnityInputSystem.UIActions _uiActions;

    public event Action<Vector2> MoveInputChanged;
    public event Action<Vector2> LookInputChanged;
    public event Action<bool> SprintChanged;
    public event Action JumpPressed;
    public event Action FirePressed;
    public event Action SwitchWeaponPressed;
    public event Action<bool> AimChanged;
    public event Action ReloadPressed;
    public event Action CancelPressed;
    public event Action PointerPressed;

    private void Awake()
    {
        _inputActions = new UnityInputSystem();
        _playerActions = _inputActions.Player;
        _uiActions = _inputActions.UI;
    }

    private void OnEnable()
    {
        _playerActions.Move.performed += HandleMove;
        _playerActions.Move.canceled += HandleMove;
        _playerActions.Look.performed += HandleLook;
        _playerActions.Look.canceled += HandleLook;
        _playerActions.Sprint.performed += HandleSprint;
        _playerActions.Sprint.canceled += HandleSprint;
        _playerActions.Jump.performed += HandleJump;
        _playerActions.Attack.performed += HandleFire;
        _uiActions.Cancel.performed += HandleCancel;
        _uiActions.Click.performed += HandlePointer;
        _uiActions.RightClick.performed += HandleAim;
        _uiActions.RightClick.canceled += HandleAim;
        _playerActions.Reload.performed += HandleReload;
        _playerActions.SwitchWeapon.performed += HandleWeaponSwitch;

        _playerActions.Enable();
        _uiActions.Enable();
    }

    private void OnDisable()
    {
        _playerActions.Move.performed -= HandleMove;
        _playerActions.Move.canceled -= HandleMove;
        _playerActions.Look.performed -= HandleLook;
        _playerActions.Look.canceled -= HandleLook;
        _playerActions.Sprint.performed -= HandleSprint;
        _playerActions.Sprint.canceled -= HandleSprint;
        _playerActions.Jump.performed -= HandleJump;
        _playerActions.Attack.performed -= HandleFire;
        _uiActions.Cancel.performed -= HandleCancel;
        _uiActions.Click.performed -= HandlePointer;
        _uiActions.RightClick.performed -= HandleAim;
        _uiActions.RightClick.canceled -= HandleAim;
        _playerActions.Reload.performed -= HandleReload;
        _playerActions.SwitchWeapon.performed -= HandleWeaponSwitch;

        _playerActions.Disable();
        _uiActions.Disable();
    }

    private void OnDestroy()
    {
        _inputActions.Dispose();
    }

    internal void SetGameplayEnabled(bool enabled)
    {
        if (enabled)
        {
            _playerActions.Enable();
        }
        else
        {
            _playerActions.Disable();
        }
    }

    private void HandleMove(InputAction.CallbackContext context)
    {
        MoveInputChanged?.Invoke(context.canceled ? Vector2.zero : context.ReadValue<Vector2>());
    }

    private void HandleLook(InputAction.CallbackContext context)
    {
        LookInputChanged?.Invoke(context.canceled ? Vector2.zero : context.ReadValue<Vector2>());
    }

    private void HandleSprint(InputAction.CallbackContext context)
    {
        SprintChanged?.Invoke(context.ReadValueAsButton());
    }

    private void HandleJump(InputAction.CallbackContext context)
    {
        JumpPressed?.Invoke();
    }

    private void HandleCancel(InputAction.CallbackContext context)
    {
        CancelPressed?.Invoke();
    }

    private void HandleFire(InputAction.CallbackContext context)
    {
        FirePressed?.Invoke();
    }

    private void HandleAim(InputAction.CallbackContext context)
    {
        AimChanged?.Invoke(context.ReadValueAsButton());
    }

    private void HandleReload(InputAction.CallbackContext context)
    {
        ReloadPressed?.Invoke();
    }

    private void HandleWeaponSwitch(InputAction.CallbackContext context)
    {
        SwitchWeaponPressed?.Invoke();
    }

    private void HandlePointer(InputAction.CallbackContext context)
    {
        PointerPressed?.Invoke();
    }
}
