using UnityEngine;

[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Mover), typeof(Health))]
public sealed class LocomotionAnimatorController : CharacterAnimatorController
{
    public const string ControllerResource = "CharacterMotion";
    public const string MotionParameter = "Motion";
    public const string PistolParameter = "PistolEquipped";
    public const string ForwardJumpParameter = "ForwardJump";
    public const string LateralParameter = "Lateral";
    public const string ForwardParameter = "Forward";
    public const string GaitSpeedParameter = "GaitSpeed";
    public const string LandTrigger = "Land";
    public const string MovingLandTrigger = "MovingLand";
    public const string AttackTrigger = "Attack";
    public const string KnifeAttackTrigger = "KnifeAttack";
    public const string HeavyAttackTrigger = "HeavyAttack";
    public const string HitTrigger = "Hit";
    public const string DeathTrigger = "Death";
    public const string BackwardDeathTrigger = "BackwardDeath";
    public const string ForwardDeathClip = "standing death forward 01";

    private const int BASE_LAYER = 0;
    private const float DEATH_POSE_HOLD = 0.15f;
    private const float MIN_WALK_SPEED_FOR_BLEND = 0.1f;
    private const float MIN_GAIT_PLAYBACK = 0.45f;
    private const float MAX_GAIT_PLAYBACK = 1.65f;
    private const float GAIT_SPEED_DAMPING = 0.12f;
    private const float DIRECTION_DAMPING = 0.09f;
    private const float FORWARD_JUMP_BLEND_THRESHOLD = 0.6f;

    // Times are fractions of the authored attack clips.
    private static readonly (float Start, float Contact, float Release, float End) KnifeStrike = (0.1f, 0.17f, 0.49f, 0.59f);
    private static readonly (float Start, float Contact, float Release, float End) PunchStrike = (0.23f, 0.29f, 0.34f, 0.42f);
    private static readonly (float Start, float Contact, float Release, float End) KickStrike = (0.25f, 0.34f, 0.55f, 0.65f);

    private static readonly int IdleStateHash = Animator.StringToHash("Idle");
    private static readonly int PistolIdleStateHash = Animator.StringToHash("PistolIdle");
    private static readonly int MoveStateHash = Animator.StringToHash("Move");
    private static readonly int RunStateHash = Animator.StringToHash("Run");
    private static readonly int PistolMoveStateHash = Animator.StringToHash("PistolMove");
    private static readonly int PistolRunStateHash = Animator.StringToHash("PistolRun");

    public enum Motion
    {
        Idle,
        Move,
        Airborne,
        Run
    }

    [SerializeField] private bool _canJump;
    [SerializeField] private bool _heavyAttack;
    [SerializeField] private RuntimeAnimatorController _motionController;
    [SerializeField] private float _activeModelYawOffset = -39f;
    [SerializeField] private float _gaitModelYawOffset = 12f;
    [SerializeField] private float _knifeGaitYawOffset = 24f;
    [SerializeField] private float _knifeIdleYawOffset = -39f;
    [SerializeField] private bool _forwardOnlyGait;
    [SerializeField, Min(0.1f)] private float _forwardStrideSpeed = 2.15f;

    private CharacterLocomotion _locomotion;
    private Motion? _appliedMotion;
    private Mover _mover;
    private Health _health;
    private MeleeWeapon _knife;
    private PlayerEquipment _equipment;
    private EnemyMelee _enemyMelee;
    private bool _isReady;
    private float _previousHealth;
    private HumanoidFacing _facing;

    protected override void Awake()
    {
        base.Awake();
        _mover = GetComponent<Mover>();
        _health = GetComponent<Health>();
        _knife = GetComponent<MeleeWeapon>();
        _equipment = GetComponent<PlayerEquipment>();
        _enemyMelee = GetComponent<EnemyMelee>();

        Animator animator = AnimatorComponent;

        if (animator == null || !animator.isHuman || !animator.avatar.isValid)
        {
            Debug.LogWarning("LocomotionAnimatorController requires a valid Humanoid Avatar.", this);

            return;
        }

        _facing = new HumanoidFacing(animator, transform);

        if (_motionController != null)
        {
            animator.runtimeAnimatorController = _motionController;
        }
        else if (animator.runtimeAnimatorController == null)
        {
            animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(ControllerResource);
        }

        if (animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning("LocomotionAnimatorController requires CharacterMotion.", this);

            return;
        }

        animator.applyRootMotion = false;

        if (GetComponent<Enemy>() is Enemy enemy && enemy != null)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == ForwardDeathClip)
                {
                    enemy.KeepBodyFor(clip.length + DEATH_POSE_HOLD);
                }
            }
        }

        _isReady = true;
    }

    private void Start()
    {
        _previousHealth = _health.CurrentHealth;
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        if (!_isReady)
        {
            return;
        }

        _locomotion = new CharacterLocomotion();
        _appliedMotion = null;

        if (_equipment != null)
        {
            _equipment.Changed += UpdateWeaponPose;
        }

        UpdateWeaponPose();
        _previousHealth = _health.CurrentHealth;

        _health.Changed += HandleHealthChanged;
        _health.Died += HandleDeath;

        if (_knife != null)
        {
            _knife.Attacked += HandleKnifeAttack;
        }

        if (_enemyMelee != null)
        {
            _enemyMelee.Attacked += HandleAttack;
        }
    }

    protected override void OnDisable()
    {
        if (_isReady)
        {
            _health.Changed -= HandleHealthChanged;
            _health.Died -= HandleDeath;

            if (_equipment != null)
            {
                _equipment.Changed -= UpdateWeaponPose;
            }

            if (_knife != null)
            {
                _knife.Attacked -= HandleKnifeAttack;
            }

            if (_enemyMelee != null)
            {
                _enemyMelee.Attacked -= HandleAttack;
            }

            _facing.ApplyModelYaw(0f);
        }

        base.OnDisable();
    }

    private void LateUpdate()
    {
        if (!_isReady)
        {
            return;
        }

        Animator animator = AnimatorComponent;
        ApplyModelYaw(animator);

        if (_health.IsDead)
        {
            return;
        }

        _locomotion.Update(_mover.Velocity, _mover.WalkSpeed, _mover.IsGrounded, _canJump, Time.deltaTime);

        Vector3 horizontal = _locomotion.HorizontalVelocity;
        bool moving = _locomotion.IsMoving;
        Vector3 localVelocity = transform.InverseTransformDirection(horizontal);
        Vector2 direction = Vector2.ClampMagnitude(
            new Vector2(localVelocity.x, localVelocity.z) / Mathf.Max(MIN_WALK_SPEED_FOR_BLEND, _mover.WalkSpeed), 1f);

        if (_forwardOnlyGait)
        {
            direction = moving ? Vector2.up : Vector2.zero;
            float gaitSpeed = moving
                ? Mathf.Clamp(horizontal.magnitude / _forwardStrideSpeed, MIN_GAIT_PLAYBACK, MAX_GAIT_PLAYBACK)
                : 1f;
            animator.SetFloat(GaitSpeedParameter, gaitSpeed, GAIT_SPEED_DAMPING, Time.deltaTime);
        }

        animator.SetFloat(LateralParameter, direction.x, DIRECTION_DAMPING, Time.deltaTime);
        animator.SetFloat(ForwardParameter, direction.y, DIRECTION_DAMPING, Time.deltaTime);

        if (_locomotion.TookOff)
        {
            animator.SetFloat(ForwardJumpParameter, moving && direction.y > FORWARD_JUMP_BLEND_THRESHOLD ? 1f : 0f);
        }

        Motion motion = SelectMotion();

        if (_appliedMotion != motion)
        {
            animator.SetInteger(MotionParameter, (int)motion);
            _appliedMotion = motion;
        }

        if (_locomotion.Landed && !HasRevolver)
        {
            if (!moving)
            {
                animator.SetTrigger(LandTrigger);
            }
            else if (_locomotion.IsSprinting && direction.y > FORWARD_JUMP_BLEND_THRESHOLD)
            {
                animator.SetTrigger(MovingLandTrigger);
            }
        }

        AlignStrike(animator);
    }

    private bool HasRevolver => _equipment != null && _equipment.Selected == PlayerEquipment.Slot.Revolver;

    private void UpdateWeaponPose() => AnimatorComponent.SetBool(PistolParameter, HasRevolver);

    private Motion SelectMotion()
    {
        if (_locomotion.IsAirborne)
        {
            return Motion.Airborne;
        }

        if (!_locomotion.IsMoving)
        {
            return Motion.Idle;
        }

        return _locomotion.IsSprinting || _forwardOnlyGait ? Motion.Run : Motion.Move;
    }

    private void ApplyModelYaw(Animator animator)
    {
        float yaw = ModelYawOffset(animator.GetCurrentAnimatorStateInfo(BASE_LAYER));

        if (animator.IsInTransition(BASE_LAYER))
        {
            float nextYaw = ModelYawOffset(animator.GetNextAnimatorStateInfo(BASE_LAYER));
            float progress = animator.GetAnimatorTransitionInfo(BASE_LAYER).normalizedTime;
            yaw = Mathf.SmoothStep(yaw, nextYaw, progress);
        }

        _facing.ApplyModelYaw(yaw);
    }

    private float ModelYawOffset(AnimatorStateInfo state)
    {
        int hash = state.shortNameHash;

        if (hash == IdleStateHash)
        {
            return _knife != null ? _knifeIdleYawOffset : 0f;
        }

        if (hash == 0 || hash == PistolIdleStateHash)
        {
            return 0f;
        }

        if (hash == MoveStateHash || hash == RunStateHash)
        {
            return _activeModelYawOffset + (_knife != null ? _knifeGaitYawOffset : _gaitModelYawOffset);
        }

        if (hash == PistolMoveStateHash || hash == PistolRunStateHash)
        {
            return _activeModelYawOffset + _gaitModelYawOffset;
        }

        return _activeModelYawOffset;
    }

    private void AlignStrike(Animator animator)
    {
        AnimatorStateInfo state = animator.IsInTransition(BASE_LAYER)
            ? animator.GetNextAnimatorStateInfo(BASE_LAYER)
            : animator.GetCurrentAnimatorStateInfo(BASE_LAYER);

        float progress = state.normalizedTime;

        if (state.IsName(KnifeAttackTrigger))
        {
            float weight = StrikeWeight(progress, KnifeStrike);
            _facing.ApplyStrike(HumanBodyBones.RightUpperArm, HumanBodyBones.RightHand, weight);

            if (_equipment != null)
            {
                _equipment.AlignKnifeStrike(weight);
            }
        }
        else if (state.IsName(AttackTrigger))
        {
            _facing.ApplyStrike(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftHand,
                StrikeWeight(progress, PunchStrike));
        }
        else if (state.IsName(HeavyAttackTrigger))
        {
            _facing.ApplyStrike(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightFoot,
                StrikeWeight(progress, KickStrike));
        }
    }

    private static float StrikeWeight(float progress, (float Start, float Contact, float Release, float End) timing)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(timing.Start, timing.Contact, progress)) *
            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(timing.Release, timing.End, progress));
    }

    private void HandleHealthChanged(Health health)
    {
        if (!health.IsDead && health.CurrentHealth < _previousHealth)
        {
            AnimatorComponent.SetTrigger(HitTrigger);
        }

        _previousHealth = health.CurrentHealth;
    }

    private void HandleAttack()
    {
        if (!_health.IsDead)
        {
            AnimatorComponent.SetTrigger(_heavyAttack ? HeavyAttackTrigger : AttackTrigger);
        }
    }

    private void HandleKnifeAttack()
    {
        if (!_health.IsDead)
        {
            AnimatorComponent.SetTrigger(KnifeAttackTrigger);
        }
    }

    private void HandleDeath(Health health)
    {
        Animator animator = AnimatorComponent;
        animator.ResetTrigger(LandTrigger);
        animator.ResetTrigger(MovingLandTrigger);
        animator.ResetTrigger(AttackTrigger);
        animator.ResetTrigger(KnifeAttackTrigger);
        animator.ResetTrigger(HeavyAttackTrigger);
        animator.ResetTrigger(HitTrigger);
        animator.SetTrigger(_canJump ? BackwardDeathTrigger : DeathTrigger);
    }
}
