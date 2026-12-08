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


    public event Action<float, float> OnHealthChanged; // current, max
    public event Action<float, float> OnSanityChanged; // current, max
    public event Action OnDied;
    public event Action OnPanicked;


    public float Health => health;
    public float Sanity => sanity;
    public float MaxHealth => baseMaxHealth + Bonus(GiftStat.MaxHealth);
    public float MaxSanity => baseMaxSanity + Bonus(GiftStat.MaxSanity);
    public bool IsDead => health <= 0f;
    public bool IsPanicking => sanity <= 0f && !IsDead;


    private void Awake()
    {
        player = GetComponent<Player>();
        gifts = GetComponent<PlayerGifts>();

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


    // Dead or panicking employees come back for the next day.
    private void HandleDayPrepared(int day)
    {
        RestoreAll();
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
        return amount * Mathf.Clamp01(1f - Bonus(resist) / 100f);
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
