using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class LoadingState : State
{
    private readonly Canvas _view;
    private readonly string _sceneName;

    public LoadingState(StateMachine machine, Canvas view, string sceneName) : base(machine)
    {
        _view = view;
        _sceneName = sceneName;
    }

    public override void Enter()
    {
        _view.gameObject.SetActive(true);
        SceneManager.LoadSceneAsync(_sceneName);
    }

    public override void Exit()
    {
        if (_view != null)
        {
            _view.gameObject.SetActive(false);
        }
    }
}
