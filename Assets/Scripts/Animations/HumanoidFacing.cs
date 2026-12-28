using UnityEngine;

internal sealed class HumanoidFacing
{
    private const float MIN_STRIKE_DIRECTION_LENGTH = 0.001f;

    private readonly Animator _animator;
    private readonly Transform _actor;
    private readonly Transform _model;
    private readonly Quaternion _idleRotation;

    public HumanoidFacing(Animator animator, Transform actor)
    {
        _animator = animator;
        _actor = actor;
        _model = animator.transform;
        _idleRotation = _model.localRotation;
    }

    public void ApplyModelYaw(float degrees)
    {
        if (_model != _actor)
        {
            _model.localRotation = Quaternion.AngleAxis(degrees, Vector3.up) * _idleRotation;
        }
    }

    public void ApplyStrike(HumanBodyBones limbBone, HumanBodyBones endBone, float weight)
    {
        if (weight <= 0f)
        {
            return;
        }

        Transform limb = _animator.GetBoneTransform(limbBone);
        Transform end = _animator.GetBoneTransform(endBone);

        if (limb != null && end != null)
        {
            TurnTowardActor(limb, end.position - limb.position, weight);
        }
    }

    private void TurnTowardActor(Transform bone, Vector3 forward, float weight)
    {
        Vector3 horizontal = Vector3.ProjectOnPlane(forward, _actor.up);

        if (horizontal.IsEnoughClose(Vector3.zero, MIN_STRIKE_DIRECTION_LENGTH))
        {
            return;
        }

        float yaw = Vector3.SignedAngle(horizontal, _actor.forward, _actor.up);
        bone.rotation = Quaternion.AngleAxis(yaw * weight, _actor.up) * bone.rotation;
    }
}
