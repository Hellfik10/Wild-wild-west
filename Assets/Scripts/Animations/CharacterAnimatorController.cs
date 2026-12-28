using System;
using UnityEngine;

public abstract class CharacterAnimatorController : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField, Min(0f)] private float _fadeDuration = 0.12f;

    private AnimationStateExitHandler[] _exitHandlers = Array.Empty<AnimationStateExitHandler>();

    public event Action<int, int> StateExited;

    protected Animator AnimatorComponent => _animator;

    protected virtual void Awake()
    {
        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>(includeInactive: true);
        }
    }

    protected virtual void Reset()
    {
        _animator = GetComponentInChildren<Animator>(includeInactive: true);
    }

    protected virtual void OnEnable()
    {
        if (_animator == null || _animator.runtimeAnimatorController == null)
        {
            return;
        }

        _exitHandlers = _animator.GetBehaviours<AnimationStateExitHandler>();

        foreach (AnimationStateExitHandler handler in _exitHandlers)
            handler.StateExited += HandleStateExit;
    }

    protected virtual void OnDisable()
    {
        foreach (AnimationStateExitHandler handler in _exitHandlers)
            handler.StateExited -= HandleStateExit;

        _exitHandlers = Array.Empty<AnimationStateExitHandler>();
    }

    protected bool TryPlay(int fullPathHash, int layerIndex)
    {
        if (_animator == null || !_animator.isActiveAndEnabled ||
            _animator.runtimeAnimatorController == null ||
            layerIndex < 0 || layerIndex >= _animator.layerCount ||
            !_animator.HasState(layerIndex, fullPathHash))
        {
            return false;
        }

        _animator.CrossFadeInFixedTime(fullPathHash, _fadeDuration, layerIndex);

        return true;
    }

    private void HandleStateExit(int fullPathHash, int layerIndex)
    {
        StateExited?.Invoke(fullPathHash, layerIndex);
    }
}
