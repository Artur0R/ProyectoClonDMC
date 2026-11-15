using UnityEngine;

[CreateAssetMenu(fileName = "PlayerStatsData", menuName = "Game/Player Stats Data")]
public class PlayerStatsData : ScriptableObject
{
    [Header("Vida")]
    [SerializeField] private int baseMaxHealth = 100;
    [SerializeField] private int healthUpgradeAmount = 20;
    [SerializeField] private int maxHealthUpgrades = 5;

    [Header("Monedas")]
    [SerializeField] private int startingOrbs = 0;

    public int BaseMaxHealth => baseMaxHealth;
    public int HealthUpgradeAmount => healthUpgradeAmount;
    public int MaxHealthUpgrades => maxHealthUpgrades;
    public int StartingOrbs => startingOrbs;
    public int HealthPerSegment => healthUpgradeAmount;


    public int MaxHealthAtUpgradeLevel(int upgradeCount)
    {
        int clamped = Mathf.Clamp(upgradeCount, 0, maxHealthUpgrades);
        return baseMaxHealth + healthUpgradeAmount * clamped;
    }

    [Header("Daño")]
    [SerializeField] private int baseDamage = 10;
    [SerializeField] private float comboDamageMultiplier = 1f;
    [SerializeField] private float stabDamageMultiplier = 1.2f;
    [SerializeField] private float uppercutDamageMultiplier = 2f;
    [SerializeField] private float diveDamageMultiplier = 1.6f;
    [SerializeField] private int fireDamage = 2;

    public int BaseDamage => baseDamage;
    public int FireDamage => fireDamage;

    public int GetDamage(PlayerCombat.AttackState state, int comboIndex = 1)
    {
        float mult = state switch
        {
            PlayerCombat.AttackState.NormalCombo => comboDamageMultiplier * ComboScale(comboIndex),
            PlayerCombat.AttackState.Stab => stabDamageMultiplier,
            PlayerCombat.AttackState.Uppercut => uppercutDamageMultiplier,
            PlayerCombat.AttackState.DiveAttack => diveDamageMultiplier,
            _ => 1f
        };
        return Mathf.RoundToInt(baseDamage * mult);
    }

    private float ComboScale(int comboIndex)
    {
        return comboIndex switch
        {
            1 => 1f,
            2 => 1.2f,
            3 => 1.4f,
            _ => 1f
        };
    }
}