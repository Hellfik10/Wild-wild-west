using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeaponMount : MonoBehaviour
{
    private const int AIM_CORRECTION_ITERATIONS = 3;
    private const float MAX_BLADE_CORRECTION_DEGREES = 25f;
    private const float MAX_TWO_HANDED_CORRECTION_DEGREES = 65f;
    private const float MAX_FOREARM_YAW_DEGREES = 55f;
    private const float AIM_DIRECTION_TOLERANCE = 0.001f;

    [SerializeField] private Transform _rightHand;
    [SerializeField] private GameObject _startingWeapon;
    [SerializeField] private Vector3 _startingGrip;

    // On the Western Frontier rig, the hand's +X follows the fingers and -Y points up.
    private static readonly Quaternion GripRotation = Quaternion.LookRotation(Vector3.right, Vector3.down);
    private static readonly Vector3 UnanimatedUpperArmDirection = new Vector3(0.18f, -0.75f, 0.62f);
    private static readonly float[] KnifeFingerCurlDegrees = { 42f, 55f, 30f };
    private static readonly HumanBodyBones[] RightFingerBases =
    {
        HumanBodyBones.RightIndexProximal, HumanBodyBones.RightMiddleProximal,
        HumanBodyBones.RightRingProximal, HumanBodyBones.RightLittleProximal
    };
    private Transform _socket;
    private Transform _twoHandedAimPivot;
    private GameObject _heldWeapon;
    private readonly List<(Transform Joint, Quaternion Closed)> _fingerGrip = new();

    internal void CloseKnifeGrip()
    {
        foreach (var (joint, closed) in _fingerGrip)
            joint.localRotation = closed;
    }

    internal void AlignBlade(Vector3 direction, float weight)
    {
        if (_heldWeapon == null || weight <= 0f)
            return;

        Quaternion adjustment = Quaternion.FromToRotation(_heldWeapon.transform.up, direction);
        adjustment = Quaternion.RotateTowards(Quaternion.identity, adjustment, MAX_BLADE_CORRECTION_DEGREES);
        _rightHand.rotation = Quaternion.Slerp(Quaternion.identity, adjustment, weight) * _rightHand.rotation;
    }

    private void Awake()
    {
        if (_startingWeapon != null && _heldWeapon == null)
            TryEquip(_startingWeapon, _startingGrip);
    }

    internal Vector3 GetMuzzlePosition(Vector3 muzzleOffset, Vector3 fallback)
    {
        return _heldWeapon != null ? _heldWeapon.transform.TransformPoint(muzzleOffset) : fallback;
    }

    internal void AimTwoHanded(Vector3 muzzleOffset, Vector3 target, float weight)
    {
        if (_heldWeapon == null || _twoHandedAimPivot == null || weight <= 0f)
            return;

        Transform barrel = _heldWeapon.transform;
        Quaternion animatedPose = _twoHandedAimPivot.rotation;
        for (int i = 0; i < AIM_CORRECTION_ITERATIONS; i++)
        {
            Vector3 direction = target - barrel.TransformPoint(muzzleOffset);
            if (Vector3.Dot(direction, transform.forward) <= 0f)
                direction = transform.forward;

            Quaternion correction = Quaternion.FromToRotation(barrel.forward, direction);
            Quaternion aimedPose = correction * _twoHandedAimPivot.rotation;
            _twoHandedAimPivot.rotation = Quaternion.RotateTowards(animatedPose, aimedPose, MAX_TWO_HANDED_CORRECTION_DEGREES);
        }

        _twoHandedAimPivot.rotation = Quaternion.Slerp(animatedPose, _twoHandedAimPivot.rotation, weight);
    }

    internal void AimAt(Vector3 muzzleOffset, Vector3 target)
    {
        if (_heldWeapon == null)
            return;

        Transform barrel = _heldWeapon.transform;
        Vector3 direction = target - barrel.TransformPoint(muzzleOffset);
        if (Vector3.Dot(direction, transform.forward) <= 0f)
            direction = transform.forward;

        Transform forearm = _rightHand.parent;
        if (forearm != null)
        {
            Vector3 forearmForward = Vector3.ProjectOnPlane(_rightHand.position - forearm.position, transform.up);
            Vector3 horizontalAim = Vector3.ProjectOnPlane(direction, transform.up);
            if (!forearmForward.IsEnoughClose(Vector3.zero, AIM_DIRECTION_TOLERANCE) &&
                !horizontalAim.IsEnoughClose(Vector3.zero, AIM_DIRECTION_TOLERANCE))
            {
                float yaw = Vector3.SignedAngle(forearmForward, horizontalAim, transform.up);
                yaw = Mathf.Clamp(yaw, -MAX_FOREARM_YAW_DEGREES, MAX_FOREARM_YAW_DEGREES);
                forearm.rotation = Quaternion.AngleAxis(yaw, transform.up) * forearm.rotation;
            }
        }

        for (int i = 0; i < AIM_CORRECTION_ITERATIONS; i++)
        {
            direction = target - barrel.TransformPoint(muzzleOffset);
            if (Vector3.Dot(direction, transform.forward) <= 0f)
                direction = transform.forward;

            _rightHand.rotation = Quaternion.FromToRotation(barrel.forward, direction) * _rightHand.rotation;
        }
    }

    internal bool TryEquip(GameObject prefab, Vector3 grip, Vector3 gripEuler = default, Vector3 palmOffset = default)
    {
        if (prefab == null || !TryCreateSocket())
            return false;

        GameObject model = Instantiate(prefab, _socket, false);
        Quaternion rotation = Quaternion.Euler(gripEuler);
        model.transform.SetLocalPositionAndRotation(
            palmOffset - rotation * Vector3.Scale(grip, model.transform.localScale), rotation);
        if (_heldWeapon != null)
        {
            _heldWeapon.SetActive(false);
            Destroy(_heldWeapon);
        }
        _heldWeapon = model;
        return true;
    }

    private bool TryCreateSocket()
    {
        if (_socket != null)
            return true;

        Animator animator = GetComponentInChildren<Animator>(includeInactive: true);
        if (_rightHand == null && animator != null && animator.isHuman)
            _rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (animator != null && animator.isHuman)
            _twoHandedAimPivot = animator.GetBoneTransform(HumanBodyBones.UpperChest)
                ?? animator.GetBoneTransform(HumanBodyBones.Chest);

        if (_rightHand == null)
        {
            Debug.LogError("WeaponMount requires the character's right-hand bone.", this);
            return false;
        }

        if (animator == null || animator.runtimeAnimatorController == null)
            PoseUnanimatedArm();
        if (animator != null && animator.isHuman)
            CacheFingerGrip(animator);

        Vector3 handScale = _rightHand.lossyScale;
        if (Mathf.Approximately(handScale.x, 0f) || Mathf.Approximately(handScale.y, 0f) ||
            Mathf.Approximately(handScale.z, 0f))
        {
            Debug.LogError("WeaponMount cannot attach to a hand with a zero scale.", this);
            return false;
        }

        _socket = new GameObject("WeaponSocket").transform;
        _socket.SetParent(_rightHand, false);
        _socket.localRotation = GripRotation;
        Vector3 socketScale = Quaternion.Inverse(GripRotation) * handScale;
        _socket.localScale = new Vector3(
            1f / Mathf.Abs(socketScale.x), 1f / Mathf.Abs(socketScale.y), 1f / Mathf.Abs(socketScale.z));
        return true;
    }

    private void CacheFingerGrip(Animator animator)
    {
        Vector3 curlAxis = -_rightHand.forward;
        foreach (HumanBodyBones first in RightFingerBases)
        {
            for (int segment = 0; segment < KnifeFingerCurlDegrees.Length; segment++)
            {
                Transform joint = animator.GetBoneTransform(first + segment);
                if (joint == null)
                    continue;

                float curl = KnifeFingerCurlDegrees[segment];
                Quaternion rotation = Quaternion.AngleAxis(curl, joint.InverseTransformDirection(curlAxis));
                _fingerGrip.Add((joint, joint.localRotation * rotation));
            }
        }
    }

    private void PoseUnanimatedArm()
    {
        Transform forearm = _rightHand.parent;
        if (forearm == null || forearm.parent == null)
            return;

        Transform upperArm = forearm.parent;
        Vector3 upperDirection = transform.TransformDirection(UnanimatedUpperArmDirection);
        upperArm.rotation = Quaternion.FromToRotation(forearm.position - upperArm.position, upperDirection)
            * upperArm.rotation;
        forearm.rotation = Quaternion.FromToRotation(_rightHand.position - forearm.position, transform.forward)
            * forearm.rotation;
        _rightHand.rotation = transform.rotation * Quaternion.Inverse(GripRotation);
    }
}
