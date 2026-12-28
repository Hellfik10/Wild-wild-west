using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class Mover : MonoBehaviour
{
    private const float GROUNDED_VERTICAL_SPEED = -2f;

    [SerializeField, Min(0f)] private float _moveSpeed = 5f;
    [SerializeField, Min(0f)] private float _turnSpeed = 720f;

    private CharacterController _characterController;
    private float _verticalSpeed;

    public Vector3 Velocity => _characterController.velocity;
    public bool IsGrounded => _characterController.isGrounded;
    public float WalkSpeed => _moveSpeed;

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
    }

    public void Move(Vector3 direction)
    {
        Move(direction, direction);
    }

    public void Move(Vector3 direction, Vector3 facingDirection)
    {
        Move(direction, facingDirection, snapRotation: false);
    }

    public void Move(Vector3 direction, Vector3 facingDirection, bool snapRotation)
    {
        Face(facingDirection, snapRotation);
        _characterController.SimpleMove(HorizontalVelocity(direction));
    }

    public void MoveWithJump(Vector3 direction, Vector3 facingDirection, float speedMultiplier, float jumpHeight)
    {
        Face(facingDirection, snapRotation: true);

        float gravity = Physics.gravity.y;

        if (_characterController.isGrounded && _verticalSpeed <= 0f)
        {
            _verticalSpeed = jumpHeight > 0f && gravity < 0f
                ? Mathf.Sqrt(-2f * gravity * jumpHeight)
                : GROUNDED_VERTICAL_SPEED;
        }

        float deltaTime = Time.deltaTime;
        float verticalDistance = (_verticalSpeed + 0.5f * gravity * deltaTime) * deltaTime;
        _verticalSpeed += gravity * deltaTime;

        Vector3 displacement = HorizontalVelocity(direction) * (speedMultiplier * deltaTime)
            + Vector3.up * verticalDistance;
        CollisionFlags collisions = _characterController.Move(displacement);

        if ((collisions & CollisionFlags.Above) != 0 && _verticalSpeed > 0f)
        {
            _verticalSpeed = 0f;
        }

        if ((collisions & CollisionFlags.Below) != 0 && _verticalSpeed <= 0f)
        {
            _verticalSpeed = GROUNDED_VERTICAL_SPEED;
        }
    }

    private Vector3 HorizontalVelocity(Vector3 direction)
    {
        return Vector3.ClampMagnitude(Vector3.ProjectOnPlane(direction, Vector3.up), 1f) * _moveSpeed;
    }

    private void Face(Vector3 direction, bool snapRotation)
    {
        direction = Vector3.ProjectOnPlane(direction, Vector3.up);

        if (direction.Equals(Vector3.zero))
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = snapRotation ? targetRotation : Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            _turnSpeed * Time.deltaTime);
    }
}
