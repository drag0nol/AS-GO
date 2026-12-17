using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

public class WaveSpawner : MonoBehaviour
{
    [Header("Enemy")]
    [SerializeField] private GameObject _enemyPrefab;

    [Header("Spawn Points")]
    [SerializeField] private List<GameObject> _spawnPoints = new List<GameObject>();
    [SerializeField, Min(0f)] private float _spawnRadius = 5f;

    [Header("Waves")]
    [SerializeField, Min(1f)] private float _waveInterval = 120f;
    [SerializeField, Min(0f)] private float _firstWaveDelay = 0f;
    [SerializeField, Min(0f)] private float _delayBetweenSpawns = 0.15f;

    [Header("Difficulty")]
    [SerializeField, Min(1)] private int _baseEnemyCount = 5;
    [SerializeField, Min(0)] private int _enemyCountIncreasePerWave = 3;
    [SerializeField, Min(1)] private int _baseEnemyHealth = 100;
    [SerializeField, Min(0f)] private float _healthIncreasePerWave = 0.2f;
    [SerializeField, Min(1)] private int _winningWave = 50;

    [Header("Debug")]
    [SerializeField] private int _currentWave;
    [SerializeField] private float _timeBeforeNextWave;

    private int _aliveEnemies;

    public int CurrentWave => _currentWave;
    public float TimeBeforeNextWave => _timeBeforeNextWave;
    public int AliveEnemies => _aliveEnemies;

    public event Action<int, int, int> OnWaveStarted;
    public event Action<int> OnAliveEnemiesChanged;

    public event Action Victory;

    private bool finished = false;
    private Coroutine waveLoopCoroutine;

    private void Start()
    {
        waveLoopCoroutine = StartCoroutine(WaveLoop());
    }

    private void Update()
    {
        if (_currentWave == _winningWave)
        {
            StopCoroutine(waveLoopCoroutine);
            _timeBeforeNextWave = 0;
            if (_aliveEnemies == 0 && !finished)
            {
                finished = true;
                SceneManager.LoadScene(5); //win scene
            }
        }
    }

    private IEnumerator WaveLoop()
    {
        
        
        _timeBeforeNextWave = _firstWaveDelay;
        while (_timeBeforeNextWave > 0f)
        {
            _timeBeforeNextWave -= Time.deltaTime;
            yield return null;
        }

        while (true)
        {
            
            _currentWave++;
            StartCoroutine(SpawnWave(_currentWave));

            _timeBeforeNextWave = _waveInterval;
            while (_timeBeforeNextWave > 0f)
            {
                _timeBeforeNextWave -= Time.deltaTime;
                yield return null;
            }
        }
    }

    private IEnumerator SpawnWave(int wave)
    {
        int count = GetEnemyCount(wave);
        int health = GetEnemyHealth(wave);

        OnWaveStarted?.Invoke(wave, count, health);

        for (int i = 0; i < count; i++)
        {
            SpawnEnemy(health);

            if (_delayBetweenSpawns > 0f)
                yield return new WaitForSeconds(_delayBetweenSpawns);
        }
    }

    public int GetEnemyCount(int wave)
    {
        return _baseEnemyCount + (wave - 1) * _enemyCountIncreasePerWave;
    }

    public int GetEnemyHealth(int wave)
    {
        return Mathf.RoundToInt(_baseEnemyHealth * (1f + (wave - 1) * _healthIncreasePerWave));
    }

    private void SpawnEnemy(int health)
    {
        if (!_enemyPrefab)
        {
            Debug.LogWarning("WaveSpawner: no enemy prefab assigned.", this);
            return;
        }

        GameObject point = GetRandomSpawnPoint();
        if (!point) return;

        Vector3 position = point.transform.position + Random.insideUnitSphere * _spawnRadius;
        GameObject enemy = Instantiate(_enemyPrefab, position, Quaternion.identity);

        LifeSystem life = enemy.GetComponentInChildren<LifeSystem>();
        if (life)
        {
            life.SetMaxHealth(health);
            TrackEnemy(life);
        }
        else
            Debug.LogWarning("WaveSpawner: enemy prefab has no LifeSystem.", enemy);
    }

    private void TrackEnemy(LifeSystem life)
    {
        bool isDead = false;

        _aliveEnemies++;
        OnAliveEnemiesChanged?.Invoke(_aliveEnemies);

        life.OnDeath += () =>
        {
            if (isDead) return;
            isDead = true;

            _aliveEnemies--;
            OnAliveEnemiesChanged?.Invoke(_aliveEnemies);
        };
    }

    private GameObject GetRandomSpawnPoint()
    {
        if (_spawnPoints == null || _spawnPoints.Count == 0)
        {
            Debug.LogWarning("WaveSpawner: no spawn points assigned.", this);
            return null;
        }

        for (int attempt = 0; attempt < _spawnPoints.Count; attempt++)
        {
            GameObject point = _spawnPoints[Random.Range(0, _spawnPoints.Count)];
            if (point) return point;
        }

        return null;
    }

    private void OnDrawGizmosSelected()
    {
        if (_spawnPoints == null) return;

        Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.6f);
        foreach (GameObject point in _spawnPoints)
        {
            if (point) Gizmos.DrawWireSphere(point.transform.position, _spawnRadius);
        }
    }
}
