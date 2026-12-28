using System.Collections.Generic;
using UnityEngine;

internal sealed class WeaponHandPose
{
    private const float MAX_BLADE_CORRECTION_DEGREES = 25f;

    // On the Western Frontier rig, the hand's +X follows the fingers and -Y points up.
    public static readonly Quaternion GripRotation = Quaternion.LookRotation(Vector3.right, Vector3.down);

    private static readonly Vector3 UnanimatedUpperArmDirection = new Vector3(0.18f, -0.75f, 0.62f);
    private static readonly float[] KnifeFingerCurlDegrees = { 42f, 55f, 30f };
    private static readonly HumanBodyBones[] RightFingerBases =
    {
        HumanBodyBones.RightIndexProximal, HumanBodyBones.RightMiddleProximal,
        HumanBodyBones.RightRingProximal, HumanBodyBones.RightLittleProximal
    };

    private readonly Transform _rightHand;
    private readonly List<(Transform Joint, Quaternion Closed)> _fingerGrip = new();

    public WeaponHandPose(Transform actor, Transform rightHand, Animator animator)
    {
        _rightHand = rightHand;

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            PoseUnanimatedArm(actor);
        }

        if (animator != null && animator.isHuman)
        {
            CacheFingerGrip(animator);
        }
    }

    public void CloseKnifeGrip()
    {
        foreach (var (joint, closed) in _fingerGrip)
        {
            joint.localRotation = closed;
        }
    }

    public void AlignBlade(Transform blade, Vector3 direction, float weight)
    {
        if (blade == null || weight <= 0f)
        {
            return;
        }

        Quaternion adjustment = Quaternion.FromToRotation(blade.up, direction);
        adjustment = Quaternion.RotateTowards(Quaternion.identity, adjustment, MAX_BLADE_CORRECTION_DEGREES);
        _rightHand.rotation = Quaternion.Slerp(Quaternion.identity, adjustment, weight) * _rightHand.rotation;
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
                {
                    continue;
                }

                float curl = KnifeFingerCurlDegrees[segment];
                Quaternion rotation = Quaternion.AngleAxis(curl, joint.InverseTransformDirection(curlAxis));
                _fingerGrip.Add((joint, joint.localRotation * rotation));
            }
        }
    }

    private void PoseUnanimatedArm(Transform actor)
    {
        Transform forearm = _rightHand.parent;

        if (forearm == null || forearm.parent == null)
        {
            return;
        }

        Transform upperArm = forearm.parent;
        Vector3 upperDirection = actor.TransformDirection(UnanimatedUpperArmDirection);
        upperArm.rotation = Quaternion.FromToRotation(forearm.position - upperArm.position, upperDirection)
            * upperArm.rotation;
        forearm.rotation = Quaternion.FromToRotation(_rightHand.position - forearm.position, actor.forward)
            * forearm.rotation;
        _rightHand.rotation = actor.rotation * Quaternion.Inverse(GripRotation);
    }
}
