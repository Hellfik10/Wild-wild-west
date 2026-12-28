using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(HitscanWeapon), typeof(WeaponMount))]
public sealed class PlayerEquipment : MonoBehaviour
{
    public enum Slot { Revolver, Knife }

    private HitscanWeapon _revolver;
    private MeleeWeapon _knife;
    private WeaponMount _mount;

    public Slot Selected { get; private set; } = Slot.Revolver;
    public bool CanSwitch => _knife != null;

    public event Action Changed;

    private void Awake()
    {
        _revolver = GetComponent<HitscanWeapon>();
        _knife = GetComponent<MeleeWeapon>();
        _mount = GetComponent<WeaponMount>();
        _revolver.TryMountOn(_mount);
    }

    public void SwitchWeapon()
    {
        if (!CanSwitch || !_revolver.isActiveAndEnabled)
        {
            return;
        }

        if (Selected == Slot.Revolver)
        {
            if (!_knife.TryMountOn(_mount))
            {
                return;
            }

            Selected = Slot.Knife;
        }
        else
        {
            if (!_revolver.TryMountOn(_mount))
            {
                return;
            }

            _knife.CancelStrike();
            Selected = Slot.Revolver;
        }

        Changed?.Invoke();
    }

    internal void ResolveAttack(bool requested, float aimWeight)
    {
        if (Selected == Slot.Knife)
        {
            if (requested)
            {
                _knife.Attack();
            }
        }
        else if (!requested || !_revolver.Fire())
        {
            _revolver.UpdateAimPose(aimWeight);
        }
    }

    internal void Reload()
    {
        if (Selected == Slot.Revolver)
        {
            _revolver.Reload();
        }
    }

    internal void AlignKnifeStrike(float weight)
    {
        if (Selected == Slot.Knife)
        {
            _mount.AlignBlade(transform.forward, weight);
        }
    }

    private void LateUpdate()
    {
        if (Selected == Slot.Knife && _knife.isActiveAndEnabled)
        {
            _mount.CloseKnifeGrip();
        }
    }

    internal void StopCombat()
    {
        _revolver.enabled = false;

        if (_knife != null)
        {
            _knife.enabled = false;
        }
    }
}
