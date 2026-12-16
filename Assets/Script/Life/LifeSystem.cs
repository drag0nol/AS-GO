using System;
using UnityEngine;
using NaughtyAttributes;

public class LifeSystem : MonoBehaviour
{
    [SerializeField, Min(0)] int _maxHealth = 100;
    [SerializeField, ReadOnly] int _health = 100;

    public int Health
    {
        get => _health;
        private set
        {
            if (value > _maxHealth)
            {
                value = _maxHealth;
            }
            if (value < 0)
            {
                value = 0;
            }
            _health = value;

            if (_health == 0)
            {
                Death();
            }
        }
    }
    
    public int MaxHealth => _maxHealth;
    public bool IsDead => _health == 0;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public bool DebugInvincible { get; set; }

    public void DebugSetHealth(int health)
    {
        int newHealth = Mathf.Clamp(health, 0, _maxHealth);
        if (newHealth == Health) return;
        if (newHealth > Health) OnHeal?.Invoke(Health, newHealth);
        else OnDamage?.Invoke(Health, newHealth);
        Health = newHealth;
    }
#endif

    public event Action<int, int> OnHeal;
    public event Action<int, int> OnDamage;
    public event Action OnDeath;

    private void Reset()
    {
        _maxHealth = 100;
        _health = _maxHealth;
    }

    private void Start()
    {
        _health = _maxHealth;
    }

    /// <summary>Sets max health and refills health (used by the wave spawner).</summary>
    public void SetMaxHealth(int maxHealth)
    {
        _maxHealth = Mathf.Max(1, maxHealth);
        _health = _maxHealth;
    }

    public void Heal(int amount) {
        if (IsDead) Death();

        int newHealth = Mathf.Min(Health + amount, _maxHealth);

        OnHeal?.Invoke(Health, newHealth);

        Health = newHealth;
    }

    public void TakeDamage(int amount) {
        if (IsDead) Death();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (DebugInvincible) return;
        Debug.Log($"{gameObject.name} took {amount} damage.");
#endif

        int newHealth = Mathf.Max(Health - amount, 0);

        OnDamage?.Invoke(Health, newHealth);

        Health = newHealth;
        
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"{gameObject.name} health is now {Health}.");
#endif
    }
    public void Revive()
    {
        OnHeal?.Invoke(_health, _maxHealth);
        Health = _maxHealth;
    }
    
    void Death()
    {
        Debug.Log($"{gameObject.name} is dead.");
        OnDeath?.Invoke();
    }
}
