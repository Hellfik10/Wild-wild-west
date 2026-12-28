using System;
using UnityEngine;

public sealed class Health : MonoBehaviour
{
    [SerializeField, Min(1f)] private float _maxHealth = 100f;

    public event Action<Health> Changed;
    public event Action<Health> Died;

    public float MaxHealth => _maxHealth;
    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    private void Awake()
    {
        _maxHealth = Mathf.Max(1f, _maxHealth);
        CurrentHealth = _maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f || float.IsNaN(amount))
        {
            return;
        }

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        bool hasDied = CurrentHealth <= 0f;

        if (hasDied)
        {
            IsDead = true;
        }

        Changed?.Invoke(this);

        if (hasDied)
        {
            Died?.Invoke(this);
        }
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f || float.IsNaN(amount))
        {
            return;
        }

        float healedHealth = Mathf.Min(_maxHealth, CurrentHealth + amount);

        if (Mathf.Approximately(healedHealth, CurrentHealth))
        {
            return;
        }

        CurrentHealth = healedHealth;
        Changed?.Invoke(this);
    }
}
