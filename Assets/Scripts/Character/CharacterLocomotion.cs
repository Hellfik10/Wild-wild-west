using UnityEngine;

internal sealed class CharacterLocomotion
{
    private const float MOVE_START_SPEED = 0.24f;
    private const float MOVE_STOP_SPEED = 0.1f;
    private const float SPRINT_SPEED_RATIO = 1.15f;
    private const float FALL_CONFIRMATION_TIME = 0.1f;
    private const float JUMP_ASCENT_SPEED = 0.5f;

    private float _airborneTime;

    public Vector3 HorizontalVelocity { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsAirborne { get; private set; }
    public bool TookOff { get; private set; }
    public bool Landed { get; private set; }

    public void Update(Vector3 velocity, float walkSpeed, bool grounded, bool canJump, float deltaTime)
    {
        HorizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        IsMoving = !HorizontalVelocity.IsEnoughClose(Vector3.zero, IsMoving ? MOVE_STOP_SPEED : MOVE_START_SPEED);
        IsSprinting = !HorizontalVelocity.IsEnoughClose(Vector3.zero, walkSpeed * SPRINT_SPEED_RATIO);

        bool wasAirborne = IsAirborne;
        _airborneTime = canJump && !grounded ? _airborneTime + deltaTime : 0f;
        IsAirborne = _airborneTime >= FALL_CONFIRMATION_TIME || (_airborneTime > 0f && velocity.y > JUMP_ASCENT_SPEED);
        TookOff = IsAirborne && !wasAirborne;
        Landed = wasAirborne && grounded;
    }
}
