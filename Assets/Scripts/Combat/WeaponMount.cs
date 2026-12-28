using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeaponMount : MonoBehaviour
{
    [SerializeField] private Transform _rightHand;
    [SerializeField] private GameObject _startingWeapon;
    [SerializeField] private Vector3 _startingGrip;

    private Transform _socket;
    private Transform _heldWeapon;
    private WeaponAim _aim;
    private WeaponHandPose _handPose;

    private void Awake()
    {
        if (_startingWeapon != null && _heldWeapon == null)
        {
            TryEquip(_startingWeapon, _startingGrip);
        }
    }

    internal Vector3 GetMuzzlePosition(Vector3 muzzleOffset, Vector3 fallback)
    {
        return _heldWeapon != null ? _heldWeapon.TransformPoint(muzzleOffset) : fallback;
    }

    internal void AimAt(Vector3 muzzleOffset, Vector3 target)
    {
        _aim?.AimAt(_heldWeapon, muzzleOffset, target);
    }

    internal void AimTwoHanded(Vector3 muzzleOffset, Vector3 target, float weight)
    {
        _aim?.AimTwoHanded(_heldWeapon, muzzleOffset, target, weight);
    }

    internal void AlignBlade(Vector3 direction, float weight)
    {
        _handPose?.AlignBlade(_heldWeapon, direction, weight);
    }

    internal void CloseKnifeGrip() => _handPose?.CloseKnifeGrip();

    internal bool TryEquip(GameObject prefab, Vector3 grip, Vector3 gripEuler = default, Vector3 palmOffset = default)
    {
        if (prefab == null || !TryCreateSocket())
        {
            return false;
        }

        GameObject model = Instantiate(prefab, _socket, false);
        Quaternion rotation = Quaternion.Euler(gripEuler);
        model.transform.SetLocalPositionAndRotation(
            palmOffset - rotation * Vector3.Scale(grip, model.transform.localScale), rotation);

        if (_heldWeapon != null)
        {
            _heldWeapon.gameObject.SetActive(false);
            Destroy(_heldWeapon.gameObject);
        }

        _heldWeapon = model.transform;

        return true;
    }

    private bool TryCreateSocket()
    {
        if (_socket != null)
        {
            return true;
        }

        Animator animator = GetComponentInChildren<Animator>(includeInactive: true);

        if (_rightHand == null && animator != null && animator.isHuman)
        {
            _rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        }

        if (_rightHand == null)
        {
            Debug.LogError("WeaponMount requires the character's right-hand bone.", this);

            return false;
        }

        _handPose = new WeaponHandPose(transform, _rightHand, animator);
        _aim = new WeaponAim(transform, _rightHand, animator);

        Vector3 handScale = _rightHand.lossyScale;

        if (Mathf.Approximately(handScale.x, 0f) || Mathf.Approximately(handScale.y, 0f) ||
            Mathf.Approximately(handScale.z, 0f))
        {
            Debug.LogError("WeaponMount cannot attach to a hand with a zero scale.", this);

            return false;
        }

        _socket = new GameObject("WeaponSocket").transform;
        _socket.SetParent(_rightHand, false);
        _socket.localRotation = WeaponHandPose.GripRotation;

        Vector3 socketScale = Quaternion.Inverse(_socket.localRotation) * handScale;
        _socket.localScale = new Vector3(
            1f / Mathf.Abs(socketScale.x), 1f / Mathf.Abs(socketScale.y), 1f / Mathf.Abs(socketScale.z));

        return true;
    }
}
