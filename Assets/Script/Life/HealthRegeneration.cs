using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(LifeSystem))]
public sealed class HealthRegeneration : MonoBehaviour
{
    [SerializeField, Min(0f)] private float _healthPerSecond = 2.5f;

    private LifeSystem _life;
    private float _pending;

    private void Awake()
    {
        _life = GetComponent<LifeSystem>();
    }

    private void Update()
    {
        if (_life.IsDead || _life.Health >= _life.MaxHealth || _healthPerSecond <= 0f)
        {
            _pending = 0f;
            return;
        }

        _pending += _healthPerSecond * Time.deltaTime;
        int points = Mathf.FloorToInt(_pending);
        if (points == 0) return;

        _pending -= points;
        _life.Heal(Mathf.Min(points, _life.MaxHealth - _life.Health));
    }
}
