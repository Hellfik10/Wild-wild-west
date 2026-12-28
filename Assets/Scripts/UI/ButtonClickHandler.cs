using System;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class ButtonClickHandler : MonoBehaviour
{
    private Button _button;

    public event Action Clicked;

    private void Awake() => _button = GetComponent<Button>();

    private void OnEnable() => _button.onClick.AddListener(ForwardClick);

    private void OnDisable() => _button.onClick.RemoveListener(ForwardClick);

    private void ForwardClick() => Clicked?.Invoke();
}
