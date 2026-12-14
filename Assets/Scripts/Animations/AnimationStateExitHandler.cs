using System;
using UnityEngine;

public sealed class AnimationStateExitHandler : StateMachineBehaviour
{
    public event Action<int, int> StateExited;

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        StateExited?.Invoke(stateInfo.fullPathHash, layerIndex);
    }
}
