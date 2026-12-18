using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

public class WaveSpawner : MonoBehaviour
{
    [Header("Enemy")]
    [SerializeField] private GameObject _enemyPrefab;

    [Header("Spawn Points")]
    [SerializeField] private Transform _firstWavePoints;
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

    private readonly List<GameObject> _availablePoints = new();
    private int _aliveEnemies;
    private readonly List<GameObject> _corpses = new List<GameObject>();

    public int CurrentWave => _currentWave;
    public float TimeBeforeNextWave => _timeBeforeNextWave;
    public int AliveEnemies => _aliveEnemies;

    public event Action OnVictory;
    public event Action<GameObject, LifeSystem> OnEnemySpawned;
    public event Action<int, int, int> OnWaveStarted;
    public event Action<int> OnAliveEnemiesChanged;

    private void Update()
    {
        _timeBeforeNextWave = Mathf.Max(0f, _timeBeforeNextWave - Time.deltaTime);
    }

    public void RegisterReplica(GameObject enemy, LifeSystem life) => OnEnemySpawned?.Invoke(enemy, life);

    public void Replicate(int wave, int seconds, int alive)
    {
        _currentWave = wave;
        if (Mathf.CeilToInt(_timeBeforeNextWave) != seconds) _timeBeforeNextWave = seconds;
        if (_aliveEnemies == alive) return;
        _aliveEnemies = alive;
        OnAliveEnemiesChanged?.Invoke(alive);
    }

    private IEnumerator Start()
    {
        // In multiplayer only the host runs the waves.
        if (NetSession.IsReplica) yield break;

        _timeBeforeNextWave = _firstWaveDelay;
        while (_timeBeforeNextWave > 0f)
            yield return null;

        while (_currentWave < _winningWave)
        {
            _currentWave++;
            bool finalWave = _currentWave == _winningWave;
            _timeBeforeNextWave = finalWave ? 0f : _waveInterval;

            int count = GetEnemyCount(_currentWave);
            int health = GetEnemyHealth(_currentWave);
            OnWaveStarted?.Invoke(_currentWave, count, health);

            for (int i = 0; i < count; i++)
            {
                if (!SpawnEnemy(i, health)) yield break;
                if (i + 1 < count && _delayBetweenSpawns > 0f)
                    yield return new WaitForSeconds(_delayBetweenSpawns);
            }

            while (_aliveEnemies > 0 && (finalWave || _timeBeforeNextWave > 0f))
                yield return null;

            DespawnCorpses();
        }

        OnVictory?.Invoke();
    }

    public int GetEnemyCount(int wave)
    {
        return _baseEnemyCount + (wave - 1) * _enemyCountIncreasePerWave;
    }

    public int GetEnemyHealth(int wave)
    {
        return Mathf.RoundToInt(_baseEnemyHealth * (1f + (wave - 1) * _healthIncreasePerWave));
    }

    private bool SpawnEnemy(int index, int health)
    {
        if (!_enemyPrefab)
        {
            Debug.LogWarning("WaveSpawner: no enemy prefab assigned.", this);
            return false;
        }

        Vector3 position;
        if (_currentWave == 1 && _firstWavePoints && _firstWavePoints.childCount > 0)
        {
            position = _firstWavePoints.GetChild(index % _firstWavePoints.childCount).position;
        }
        else
        {
            GameObject point = GetRandomSpawnPoint();
            if (!point) return false;
            position = point.transform.position + Random.insideUnitSphere * _spawnRadius;
        }

        GameObject enemy = Instantiate(_enemyPrefab, position, Quaternion.identity);

        LifeSystem life = enemy.GetComponentInChildren<LifeSystem>();
        if (!life)
        {
            Debug.LogWarning("WaveSpawner: enemy prefab has no LifeSystem.", enemy);
            Destroy(enemy);
            return false;
        }

        life.SetMaxHealth(health);
        if (NetSession.Active) enemy.GetComponent<NetworkObject>().Spawn(true);
        TrackEnemy(enemy, life);
        return true;
    }

    private void TrackEnemy(GameObject enemy, LifeSystem life)
    {
        bool isDead = false;

        _aliveEnemies++;
        OnEnemySpawned?.Invoke(enemy, life);
        life.OnDeath += () =>
        {
            if (isDead) return;
            isDead = true;

            _corpses.Add(enemy);
            _aliveEnemies--;
            OnAliveEnemiesChanged?.Invoke(_aliveEnemies);
        };
        OnAliveEnemiesChanged?.Invoke(_aliveEnemies);
    }

    private void DespawnCorpses()
    {
        foreach (GameObject corpse in _corpses)
            if (corpse) Destroy(corpse, 0.75f);

        _corpses.Clear();
    }

    private GameObject GetRandomSpawnPoint()
    {
        if (_availablePoints.Count == 0)
        {
            foreach (var point in _spawnPoints)
                if (point) _availablePoints.Add(point);
        }

        if (_availablePoints.Count == 0)
        {
            Debug.LogWarning("WaveSpawner: no spawn points assigned.", this);
            return null;
        }

        int index = Random.Range(0, _availablePoints.Count);
        var selected = _availablePoints[index];
        _availablePoints.RemoveAt(index);
        return selected;
    }

    private void OnDrawGizmosSelected()
    {
        if (_firstWavePoints)
        {
            Gizmos.color = Color.cyan;
            foreach (Transform point in _firstWavePoints)
                Gizmos.DrawWireSphere(point.position, 1f);
        }

        Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.6f);
        foreach (GameObject point in _spawnPoints)
        {
            if (point) Gizmos.DrawWireSphere(point.transform.position, _spawnRadius);
        }
    }
}
