using UnityEngine;

internal sealed class WeaponAim
{
    private const int AIM_CORRECTION_ITERATIONS = 3;
    private const float MAX_TWO_HANDED_CORRECTION_DEGREES = 65f;
    private const float MAX_FOREARM_YAW_DEGREES = 55f;
    private const float AIM_DIRECTION_TOLERANCE = 0.001f;

    private readonly Transform _actor;
    private readonly Transform _rightHand;
    private readonly Transform _twoHandedAimPivot;

    public WeaponAim(Transform actor, Transform rightHand, Animator animator)
    {
        _actor = actor;
        _rightHand = rightHand;

        if (animator != null && animator.isHuman)
        {
            _twoHandedAimPivot = animator.GetBoneTransform(HumanBodyBones.UpperChest)
                ?? animator.GetBoneTransform(HumanBodyBones.Chest);
        }
    }

    public void AimTwoHanded(Transform barrel, Vector3 muzzleOffset, Vector3 target, float weight)
    {
        if (barrel == null || _twoHandedAimPivot == null || weight <= 0f)
        {
            return;
        }

        Quaternion animatedPose = _twoHandedAimPivot.rotation;

        for (int i = 0; i < AIM_CORRECTION_ITERATIONS; i++)
        {
            Vector3 direction = GetAimDirection(barrel, muzzleOffset, target);
            Quaternion correction = Quaternion.FromToRotation(barrel.forward, direction);
            Quaternion aimedPose = correction * _twoHandedAimPivot.rotation;
            _twoHandedAimPivot.rotation = Quaternion.RotateTowards(animatedPose, aimedPose, MAX_TWO_HANDED_CORRECTION_DEGREES);
        }

        _twoHandedAimPivot.rotation = Quaternion.Slerp(animatedPose, _twoHandedAimPivot.rotation, weight);
    }

    public void AimAt(Transform barrel, Vector3 muzzleOffset, Vector3 target)
    {
        if (barrel == null)
        {
            return;
        }

        TurnForearm(GetAimDirection(barrel, muzzleOffset, target));

        for (int i = 0; i < AIM_CORRECTION_ITERATIONS; i++)
        {
            Vector3 direction = GetAimDirection(barrel, muzzleOffset, target);
            _rightHand.rotation = Quaternion.FromToRotation(barrel.forward, direction) * _rightHand.rotation;
        }
    }

    private Vector3 GetAimDirection(Transform barrel, Vector3 muzzleOffset, Vector3 target)
    {
        Vector3 direction = target - barrel.TransformPoint(muzzleOffset);

        return Vector3.Dot(direction, _actor.forward) <= 0f ? _actor.forward : direction;
    }

    private void TurnForearm(Vector3 direction)
    {
        Transform forearm = _rightHand.parent;

        if (forearm == null)
        {
            return;
        }

        Vector3 forearmForward = Vector3.ProjectOnPlane(_rightHand.position - forearm.position, _actor.up);
        Vector3 horizontalAim = Vector3.ProjectOnPlane(direction, _actor.up);

        if (forearmForward.IsEnoughClose(Vector3.zero, AIM_DIRECTION_TOLERANCE) ||
            horizontalAim.IsEnoughClose(Vector3.zero, AIM_DIRECTION_TOLERANCE))
        {
            return;
        }

        float yaw = Vector3.SignedAngle(forearmForward, horizontalAim, _actor.up);
        yaw = Mathf.Clamp(yaw, -MAX_FOREARM_YAW_DEGREES, MAX_FOREARM_YAW_DEGREES);
        forearm.rotation = Quaternion.AngleAxis(yaw, _actor.up) * forearm.rotation;
    }
}
