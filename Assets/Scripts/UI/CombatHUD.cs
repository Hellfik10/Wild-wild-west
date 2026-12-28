using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CombatHUD : MonoBehaviour
{
    private const float RETICLE_SIZE = 30f;
    private const float AIM_RETICLE_SIZE = 20f;

    private static readonly Color LowHealthTint = new Color(0.56f, 0.2f, 0.12f);
    private static readonly Color FullHealthTint = new Color(0.91f, 0.65f, 0.3f);

    [SerializeField] private TMP_Text _healthLabel;
    [SerializeField] private RawImage _healthFill;
    [SerializeField] private TMP_Text _weaponLabel;
    [SerializeField] private TMP_Text _reloadHint;
    [SerializeField] private TMP_Text _switchHint;
    [SerializeField] private RectTransform _reticle;
    [SerializeField] private GameObject _wavePanel;
    [SerializeField] private TMP_Text _waveStatus;

    private Health _health;
    private HitscanWeapon _weapon;
    private ThirdPersonCameraController _camera;
    private WaveController _waves;
    private PlayerEquipment _equipment;
    private int? _lastWave;
    private int _lastDisplayValue;
    private WaveController.WavePhase _lastPhase;

    public void Bind(Health health, HitscanWeapon weapon, PlayerEquipment equipment, ThirdPersonCameraController camera, WaveController waves)
    {
        Unsubscribe();
        _health = health;
        _weapon = weapon;
        _equipment = equipment;
        _camera = camera;
        _waves = waves;

        if (isActiveAndEnabled)
        {
            Subscribe();
        }
    }

    private void OnEnable() => Subscribe();

    private void OnDisable() => Unsubscribe();

    private void Subscribe()
    {
        if (_health == null || _weapon == null || _equipment == null)
        {
            return;
        }

        _health.Changed += RefreshHealth;
        _weapon.Changed += RefreshWeapon;
        _equipment.Changed += RefreshWeapon;

        RefreshHealth(_health);
        RefreshWeapon();
        RefreshWaveStatus();
    }

    private void Unsubscribe()
    {
        if (_health != null)
        {
            _health.Changed -= RefreshHealth;
        }

        if (_weapon != null)
        {
            _weapon.Changed -= RefreshWeapon;
        }

        if (_equipment != null)
        {
            _equipment.Changed -= RefreshWeapon;
        }
    }

    private void Update()
    {
        if (_camera != null)
        {
            float size = _camera.IsAiming ? AIM_RETICLE_SIZE : RETICLE_SIZE;
            Vector2 dimensions = Vector2.one * size;

            if (_reticle.sizeDelta != dimensions)
            {
                _reticle.sizeDelta = dimensions;
            }
        }

        RefreshWaveStatus();
    }

    private void RefreshHealth(Health health)
    {
        float ratio = Mathf.Clamp01(health.CurrentHealth / health.MaxHealth);
        RectTransform fill = _healthFill.rectTransform;
        fill.anchorMax = new Vector2(ratio, 1f);
        _healthFill.uvRect = new Rect(0f, 0f, ratio, 1f);
        _healthFill.color = Color.Lerp(LowHealthTint, FullHealthTint, ratio);

        float displayedHealth = Mathf.Ceil(health.CurrentHealth);
        float displayedMaxHealth = Mathf.Ceil(health.MaxHealth);
        _healthLabel.SetText("HEALTH  {0:0} / {1:0}", displayedHealth, displayedMaxHealth);
    }

    private void RefreshWeapon()
    {
        bool knifeEquipped = _equipment.Selected == PlayerEquipment.Slot.Knife;
        _reloadHint.gameObject.SetActive(!knifeEquipped && !_weapon.IsReloading && _weapon.CurrentAmmo < _weapon.MagazineSize);
        _switchHint.gameObject.SetActive(_equipment.CanSwitch);
        _switchHint.text = knifeEquipped ? "Q  REVOLVER" : "Q  KNIFE";

        if (knifeEquipped)
        {
            _weaponLabel.text = "KNIFE";
        }
        else if (_weapon.IsReloading)
        {
            _weaponLabel.text = "RELOADING...";
        }
        else
        {
            _weaponLabel.SetText("REVOLVER   {0:0} / {1:0}", _weapon.CurrentAmmo, _weapon.MagazineSize);
        }
    }

    private void RefreshWaveStatus()
    {
        if (_waves == null)
        {
            return;
        }

        var phase = _waves.Phase;
        int number = _waves.WaveNumber;
        int value = phase == WaveController.WavePhase.Waiting
            ? Mathf.CeilToInt(_waves.SecondsUntilWave)
            : _waves.RemainingEnemies;

        if (number == _lastWave && value == _lastDisplayValue && phase == _lastPhase)
        {
            return;
        }

        _lastWave = number;
        _lastDisplayValue = value;
        _lastPhase = phase;
        _wavePanel.SetActive(number > 0);
        _waveStatus.text = phase switch
        {
            WaveController.WavePhase.Waiting => $"WAVE {number}/{_waves.WaveCount} IN {value}",
            WaveController.WavePhase.Boss => $"WAVE {number}/{_waves.WaveCount}   |   BOSS",
            WaveController.WavePhase.Victory => "ARENA CLEARED",
            WaveController.WavePhase.Defeat => "DEFEAT",
            _ => $"WAVE {number}/{_waves.WaveCount}   |   ENEMIES LEFT {value}"
        };
    }
}
