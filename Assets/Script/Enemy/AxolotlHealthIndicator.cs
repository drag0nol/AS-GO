using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(LifeSystem))]
public sealed class AxolotlHealthIndicator : MonoBehaviour
{
    [System.Serializable]
    private struct Antenna
    {
        public Renderer mesh;
        public Transform joint;
    }

    [SerializeField] private Antenna[] _antennae;
    [SerializeField] private ParticleSystem _burst;

    private LifeSystem _life;

    private void OnEnable()
    {
        _life = GetComponent<LifeSystem>();
        _life.OnDamage += OnHealthChanged;
        _life.OnHeal += OnHealthChanged;
        UpdateAntennae(_life.Health, false);
    }

    private void OnDisable()
    {
        _life.OnDamage -= OnHealthChanged;
        _life.OnHeal -= OnHealthChanged;
    }

    private void OnHealthChanged(int previousHealth, int newHealth)
    {
        UpdateAntennae(newHealth, newHealth < previousHealth);
    }

    private void UpdateAntennae(int health, bool damaged)
    {
        int maxHealth = _life.MaxHealth;
        int lost = maxHealth > 0
            ? (int)((long)(maxHealth - health) * _antennae.Length / maxHealth)
            : _antennae.Length;

        for (int i = 0; i < _antennae.Length; i++)
        {
            Antenna antenna = _antennae[i];
            bool visible = i >= lost;
            if (!antenna.mesh || antenna.mesh.enabled == visible) continue;

            antenna.mesh.enabled = visible;
            if (!visible && damaged && _burst && antenna.joint)
            {
                ParticleSystem burst = Instantiate(_burst, antenna.joint.position, Quaternion.identity);
                burst.transform.localScale *= transform.lossyScale.x;
                var appearance = GetComponentInParent<AxolotlColor>();
                if (appearance && appearance.Skin != null)
                {
                    foreach (var part in burst.GetComponentsInChildren<ParticleSystem>())
                    {
                        var main = part.main;
                        main.startColor = appearance.Skin.Highlight;
                    }
                }
            }
        }
    }
}
