using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class LakeMinimap : MonoBehaviour
{
    [Header("Lake corners in world space (X, Z)")]
    [SerializeField] private Vector2 _topLeft;
    [SerializeField] private Vector2 _bottomRight;

    [SerializeField] private PlayerReferences _player;
    [SerializeField] private WaveSpawner _waves;
    [SerializeField] private Image _playerDot;
    [SerializeField] private Image _enemyDot;
    [SerializeField] private Image _vision;

    private RectTransform _map;
    private readonly List<(Transform target, LifeSystem life, RectTransform dot)> _enemies = new();

    private void Awake()
    {
        _map = (RectTransform)transform;
        _playerDot.color = AxolotlPalette.Current.Player.Skin;
        _waves.OnEnemySpawned += AddEnemy;
    }

    private void OnDestroy()
    {
        if (_waves) _waves.OnEnemySpawned -= AddEnemy;
    }

    private Vector2 MapPosition(Vector3 position)
    {
        float x = Mathf.InverseLerp(_topLeft.x, _bottomRight.x, position.x);
        float y = Mathf.InverseLerp(_topLeft.y, _bottomRight.y, position.z);
        return new Vector2(x * _map.rect.width, -y * _map.rect.height);
    }

    private void AddEnemy(GameObject enemy, LifeSystem life)
    {
        if (!enemy.TryGetComponent<AxolotlColor>(out var appearance) || appearance.Skin == null) return;

        Image dot = Instantiate(_enemyDot, _map);
        dot.color = appearance.Skin.Skin;
        dot.gameObject.SetActive(true);
        _playerDot.transform.SetAsLastSibling();
        _enemies.Add((enemy.transform, life, dot.rectTransform));
    }

    private void LateUpdate()
    {
        _playerDot.rectTransform.anchoredPosition = MapPosition(_player.transform.position);

        Camera view = _player.Camera;
        float angle = Camera.VerticalToHorizontalFieldOfView(view.fieldOfView, view.aspect);
        _vision.fillAmount = angle / 360f;
        _vision.rectTransform.position = _playerDot.rectTransform.position;
        _vision.rectTransform.localRotation = Quaternion.Euler(0, 0, 180f - view.transform.eulerAngles.y + angle * .5f);

        for (int i = _enemies.Count - 1; i >= 0; i--)
        {
            var enemy = _enemies[i];
            if (!enemy.life || enemy.life.IsDead)
            {
                Destroy(enemy.dot.gameObject);
                _enemies.RemoveAt(i);
                continue;
            }

            enemy.dot.anchoredPosition = MapPosition(enemy.target.position);
        }
    }
}
