using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaScreens : MonoBehaviour
{
    [SerializeField] private ArenaMenuView _mainMenu;
    [SerializeField] private ArenaMenuView _pauseMenu;
    [SerializeField] private ArenaMenuView _resultMenu;
    [SerializeField] private Canvas _loadingScreen;
    [SerializeField] private CombatHUD _hud;
    [SerializeField] private SmokeOverlay _smokeOverlay;

    public ArenaMenuView MainMenu => _mainMenu;
    public ArenaMenuView PauseMenu => _pauseMenu;
    public ArenaMenuView ResultMenu => _resultMenu;
    public Canvas LoadingScreen => _loadingScreen;
    public CombatHUD HUD => _hud;
    public SmokeOverlay SmokeOverlay => _smokeOverlay;
}
