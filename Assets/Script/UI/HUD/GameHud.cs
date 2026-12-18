using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameHud : MonoBehaviour
{
    [SerializeField] private WaveSpawner _waveSpawner;

    [SerializeField] private TMP_Text _waveCount;
    [SerializeField] private TMP_Text _timeRemaining;
    [SerializeField] private TMP_Text _enemyCount;

    [SerializeField] private Slider _lifeBar;

    [SerializeField] private Transform _activeWeapon;

    private LifeSystem _playerLife;
    private WeaponBrain _weaponBrain;
    private int _shownWave = -1;
    private int _shownSeconds = -1;

    private void Start()
    {
        BindPlayerLife();
        BindWeapons();

        if (!_waveSpawner)
            _waveSpawner = FindFirstObjectByType<WaveSpawner>();

        if (!_waveSpawner) return;

        _waveSpawner.OnAliveEnemiesChanged += SetEnemyCount;
        SetEnemyCount(_waveSpawner.AliveEnemies);
    }

    private void OnDestroy()
    {
        if (_waveSpawner)
            _waveSpawner.OnAliveEnemiesChanged -= SetEnemyCount;

        if (_weaponBrain)
            _weaponBrain.OnWeaponChanged -= SetActiveWeapon;

        if (_playerLife)
        {
            _playerLife.OnDamage -= SetLife;
            _playerLife.OnHeal -= SetLife;
        }
    }

    private void BindPlayerLife()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (!player || !_lifeBar) return;

        PlayerReferences references = player.GetComponentInChildren<PlayerReferences>();
        if (!references) return;

        _playerLife = references.LifeSystem;
        _lifeBar.minValue = 0f;
        _lifeBar.maxValue = _playerLife.MaxHealth;
        _lifeBar.value = _playerLife.Health;

        _playerLife.OnDamage += SetLife;
        _playerLife.OnHeal += SetLife;
    }

    private void BindWeapons()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (!player || !_activeWeapon) return;

        _weaponBrain = player.GetComponentInChildren<WeaponBrain>();
        SetActiveWeapon(_weaponBrain ? _weaponBrain.CurrentWeaponIndex : -1);

        if (_weaponBrain)
            _weaponBrain.OnWeaponChanged += SetActiveWeapon;
    }

    private void SetActiveWeapon(int index)
    {
        for (int i = 0; i < _activeWeapon.childCount; i++)
            _activeWeapon.GetChild(i).gameObject.SetActive(i == index);
    }

    private void SetLife(int previous, int current)
    {
        _lifeBar.maxValue = _playerLife.MaxHealth;
        _lifeBar.value = current;
    }

    private void Update()
    {
        if (!_waveSpawner) return;

        int wave = _waveSpawner.CurrentWave;
        if (wave != _shownWave)
        {
            _shownWave = wave;
            _waveCount.text = wave > 0 ? $"Wave : {wave}" : string.Empty;
        }

        int seconds = Mathf.CeilToInt(Mathf.Max(0f, _waveSpawner.TimeBeforeNextWave));
        if (seconds != _shownSeconds)
        {
            _shownSeconds = seconds;
            _timeRemaining.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }

    private void SetEnemyCount(int count)
    {
        _enemyCount.text = count.ToString();
    }
}
