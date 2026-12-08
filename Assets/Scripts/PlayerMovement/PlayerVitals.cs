using System;
using UnityEngine;

// Health and sanity for an employee. Put on the Player prefab.
public class PlayerVitals : MonoBehaviour, IDamageable
{
    [Header("Base Stats")]
    [SerializeField] private float baseMaxHealth = 100f;
    [SerializeField] private float baseMaxSanity = 100f;

    [Header("Current (read only)")]
    [SerializeField] private float health;
    [SerializeField] private float sanity;


    private Player player;
    private PlayerGifts gifts;
    private PlayerStats stats;


    public event Action<float, float> OnHealthChanged; // current, max
    public event Action<float, float> OnSanityChanged; // current, max
    public event Action OnDied;
    public event Action OnPanicked;
    public event Action OnRevived;


    public float Health => health;
    public float Sanity => sanity;
    public float MaxHealth => baseMaxHealth + Bonus(GiftStat.MaxHealth) + (stats != null ? stats.BonusMaxHealth : 0f);
    public float MaxSanity => baseMaxSanity + Bonus(GiftStat.MaxSanity) + (stats != null ? stats.BonusMaxSanity : 0f);
    public bool IsDead => health <= 0f;
    public bool IsPanicking => sanity <= 0f && !IsDead;


    private void Awake()
    {
        player = GetComponent<Player>();
        gifts = GetComponent<PlayerGifts>();
        stats = GetComponent<PlayerStats>();

        // Every employee has stats; add them if the prefab does not have them yet.
        if (stats == null)
        {
            stats = gameObject.AddComponent<PlayerStats>();
        }

        RestoreAll();
    }


    private void Start()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnDayPrepared += HandleDayPrepared;
        }
    }


    private void OnDestroy()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnDayPrepared -= HandleDayPrepared;
        }
    }


    // Living employees are refreshed for the next day. The dead stay dead until revived at a console.
    private void HandleDayPrepared(int day)
    {
        if (!IsDead)
        {
            RestoreAll();
        }
    }


    // Brings a dead employee back with full health and sanity.
    public bool Revive()
    {
        if (!IsDead)
        {
            return false;
        }

        RestoreAll();

        Debug.Log(name + " was revived.");

        OnRevived?.Invoke();

        return true;
    }


    private float Bonus(GiftStat stat)
    {
        return gifts != null ? gifts.GetBonus(stat) : 0f;
    }


    // --------------------------------------------------
    // DAMAGE
    // --------------------------------------------------

    public void TakeDamage(DamageInfo damage)
    {
        if (IsDead || damage.amount <= 0f)
        {
            return;
        }

        switch (damage.type)
        {
            case DamageType.Physical:
                ChangeHealth(-Resist(damage.amount, GiftStat.PhysicalResistPercent));
                break;

            case DamageType.Soothing:
                if (damage.fromAlly)
                {
                    ChangeSanity(damage.amount); // heals an ally's sanity
                }
                else
                {
                    ChangeSanity(-Resist(damage.amount, GiftStat.SoothingResistPercent));
                }
                break;

            case DamageType.Corrupting:
                ChangeSanity(-Resist(damage.amount, GiftStat.CorruptingResistPercent));
                break;

            case DamageType.Percent:
                ChangeHealth(-Resist(MaxHealth * damage.amount / 100f, GiftStat.PercentResistPercent));
                break;
        }
    }


    private float Resist(float amount, GiftStat resist)
    {
        float armorMultiplier = armor != null ? armor.GetMultiplier(resist) : 1f;
        float fortitudeMultiplier = stats != null ? stats.DamageTakenMultiplier : 1f;

        return amount * armorMultiplier * fortitudeMultiplier * Mathf.Clamp01(1f - Bonus(resist) / 100f);
    }


    // --------------------------------------------------
    // ARMOR
    // --------------------------------------------------

    private ArmorItem armor;

    public ArmorItem Armor => armor;

    // Wears armor, replacing any armor already worn.
    public void EquipArmor(ArmorItem newArmor)
    {
        armor = newArmor;

        Debug.Log(name + " now wears " + (newArmor != null ? newArmor.name : "no armor") + ".");
    }


    // --------------------------------------------------
    // CHANGES
    // --------------------------------------------------

    public void ChangeHealth(float delta)
    {
        if (IsDead)
        {
            return;
        }

        health = Mathf.Clamp(health + delta, 0f, MaxHealth);

        OnHealthChanged?.Invoke(health, MaxHealth);

        if (health <= 0f)
        {
            Die();
        }
    }


    public void ChangeSanity(float delta)
    {
        if (IsDead)
        {
            return;
        }

        bool wasPanicking = IsPanicking;

        sanity = Mathf.Clamp(sanity + delta, 0f, MaxSanity);

        OnSanityChanged?.Invoke(sanity, MaxSanity);

        if (!wasPanicking && IsPanicking)
        {
            Debug.Log(name + " is panicking.");

            OnPanicked?.Invoke();
        }
    }


    public void Kill()
    {
        if (IsDead)
        {
            return;
        }

        health = 0f;

        OnHealthChanged?.Invoke(health, MaxHealth);

        Die();
    }


    private void Die()
    {
        Debug.Log(name + " died.");

        if (player != null)
        {
            player.SetStatus(PlayerStatus.Dead);
        }

        OnDied?.Invoke();
    }


    // Full health and sanity, alive again. Used at the start of each day.
    public void RestoreAll()
    {
        health = MaxHealth;
        sanity = MaxSanity;

        if (player != null)
        {
            player.SetStatus(PlayerStatus.Idle);
        }

        OnHealthChanged?.Invoke(health, MaxHealth);
        OnSanityChanged?.Invoke(sanity, MaxSanity);
    }
}
