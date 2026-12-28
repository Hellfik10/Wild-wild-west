using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Canvas))]
public sealed class ArenaMenuView : MonoBehaviour
{
    [SerializeField] private TMP_Text _title;
    [SerializeField] private ButtonClickHandler _primary;
    [SerializeField] private ButtonClickHandler _restart;
    [SerializeField] private ButtonClickHandler _mainMenu;
    [SerializeField] private ButtonClickHandler _quit;

    public event Action Primary;
    public event Action Restart;
    public event Action MainMenu;
    public event Action Quit;

    public void Show()
    {
        gameObject.SetActive(true);

        ButtonClickHandler first = _primary != null ? _primary : _restart;

        if (first != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
    }

    public void Hide()
    {
        if (this != null)
        {
            gameObject.SetActive(false);
        }
    }

    public void SetTitle(string title) => _title.text = title;

    private void OnEnable()
    {
        if (_primary != null)
        {
            _primary.Clicked += OnPrimary;
        }

        if (_restart != null)
        {
            _restart.Clicked += OnRestart;
        }

        if (_mainMenu != null)
        {
            _mainMenu.Clicked += OnMainMenu;
        }

        if (_quit != null)
        {
            _quit.Clicked += OnQuit;
        }
    }

    private void OnDisable()
    {
        if (_primary != null)
        {
            _primary.Clicked -= OnPrimary;
        }

        if (_restart != null)
        {
            _restart.Clicked -= OnRestart;
        }

        if (_mainMenu != null)
        {
            _mainMenu.Clicked -= OnMainMenu;
        }

        if (_quit != null)
        {
            _quit.Clicked -= OnQuit;
        }
    }

    private void OnPrimary() => Primary?.Invoke();

    private void OnRestart() => Restart?.Invoke();

    private void OnMainMenu() => MainMenu?.Invoke();

    private void OnQuit() => Quit?.Invoke();
}
