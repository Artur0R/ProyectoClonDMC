using System;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Habilidades Desbloqueadas")]
    public bool hasUpperCut = false;
    public bool hasTargetDash = false;
    public bool hasStab = false;
    
    [Header("Datos")]
    [SerializeField] private PlayerStatsData data;

    [Header("Runtime")]
    [SerializeField] private int currentHealth;
    [SerializeField] private int currentCoins;
    [SerializeField] private int healthUpgradeLevel = 0;

    public int CurrentHealth => currentHealth;
    public int CurrentCoins => currentCoins;
    public int HealthUpgradeLevel => healthUpgradeLevel;
    public int MaxHealth => data != null
        ? data.MaxHealthAtUpgradeLevel(healthUpgradeLevel)
        : 0;
    public bool IsMaxHealthUpgradeReached => data != null
        && healthUpgradeLevel >= data.MaxHealthUpgrades;
    public bool IsDead => currentHealth <= 0;
    public int HealthPerSegment => data != null ? data.HealthPerSegment : 20;

    public event Action<int, int> OnHealthChanged;
    public event Action<int> OnCoinsChanged;      
    public event Action OnDied;
    public event Action OnHealthUpgraded;         

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (data == null)
        {
            Debug.LogError($"[PlayerStats] Falta asignar PlayerStatsData en {name}");
            return;
        }

        healthUpgradeLevel = 0;
        currentHealth = data.MaxHealthAtUpgradeLevel(0);
        currentCoins = data.StartingOrbs;

        OnHealthChanged?.Invoke(currentHealth, MaxHealth);
        OnCoinsChanged?.Invoke(currentCoins);
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        OnHealthChanged?.Invoke(currentHealth, MaxHealth);

        if (currentHealth == 0)
            OnDied?.Invoke();
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead) return;

        currentHealth = Mathf.Min(MaxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, MaxHealth);
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        currentCoins += amount;
        OnCoinsChanged?.Invoke(currentCoins);
    }

    public bool TrySpendCoins(int amount)
    {
        if (amount <= 0) return true;
        if (currentCoins < amount) return false;
        currentCoins -= amount;
        OnCoinsChanged?.Invoke(currentCoins);
        return true;
    }

    public bool SpendCoins(int amount)
    {
        if (CurrentCoins < amount) return false;
        currentCoins -= amount;
        OnCoinsChanged?.Invoke(currentCoins);
        return true;
    }

    public bool TryUpgradeMaxHealth()
    {
        if (data == null) return false;
        if (healthUpgradeLevel >= data.MaxHealthUpgrades) return false;

        int previousMax = MaxHealth;
        healthUpgradeLevel++;

        int delta = MaxHealth - previousMax;
        currentHealth += delta;

        OnHealthChanged?.Invoke(currentHealth, MaxHealth);
        OnHealthUpgraded?.Invoke();
        return true;
    }

    public int GetAttackDamage(PlayerCombat.AttackState state, int comboIndex = 1)
    => data != null ? data.GetDamage(state, comboIndex) : 0;

    public int GetFireDamage() => data != null ? data.FireDamage : 0;

    public void ResetStats()
    {
        Initialize();
    }
    
    public void UnlockUppercut()
    {
        hasUpperCut = true;
    }
    public void UnlockTargetDash()
    {
        hasTargetDash = true;
    }
    public void UnlockStab()
    {
        hasStab = true;
    }
}