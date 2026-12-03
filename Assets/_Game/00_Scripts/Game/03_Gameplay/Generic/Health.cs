
using System;
using UnityEngine;
using Slafurry.Systems.Audio;

public class Health : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    [SerializeField, Min(1f)]
    private float maxHealth = 100f;

    [SerializeField]
    private bool startAtFullHealth = true;

    [Header("Death SFX")]
    [SerializeField] private SFXReference deathSfx;

    [Header("Death VFX")]
    [SerializeField] private GameObject deathVfxPrefab;

    [Header("Defense Settings")]
    [SerializeField, Min(0f)]
    private float defensePower = 0f;

    private float currentHealth;
    private bool isDead;
    private Shield shield;

    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public float DefensePower => defensePower;

    public float IncomingDamageMultiplier { get; set; } = 1f;

    // Player defense: percentage reduction (armor / (armor + ArmorScale)),
    // pushed by Character from its EffectiveDefensePower. Enemies keep the
    // flat defensePower subtraction above (set by EnemyDataBinder).
    public const float ArmorScale = 100f;
    private float armor;
    public float Armor => armor;
    public void SetArmor(float value) => armor = Mathf.Max(0f, value);

    // Temporary i-frames (forced swap after a defeat, etc.).
    private float invulnerableUntil = -1f;
    public bool IsInvulnerable => Time.time < invulnerableUntil;
    public void SetInvulnerable(float seconds) =>
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + Mathf.Max(0f, seconds));

    public Shield Shield => shield;

    /// <summary>
    /// Story battles: HP never drops below this (0 = off). The entity stays
    /// alive at the floor and <see cref="OnFloorReached"/> fires, so a scripted
    /// event can take over (a boss rising again, a party that can't lose).
    /// </summary>
    public float MinHealth { get; set; }

    public bool IsAtFloor => MinHealth > 0f && !isDead && currentHealth <= MinHealth + 0.01f;

    public event Action OnFloorReached;

    public float HealthPercentage => maxHealth > 0f
        ? currentHealth / maxHealth
        : 0f;

    public bool IsDead => isDead;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;
    public event Action OnDeath;

    // Set by consumers that want to play their own death sequence first
    // (EnemyLifecycle: spin+shrink, then SpawnDeathVFX()). Default false.
    public bool DeferDeathVFX { get; set; }

    // Static: fires for ANY Health in the scene with the actual HP loss
    // (after shield/defense). Fires with 0 when a hit is fully blocked —
    // consumers: damage popup systems, analytics.
    public static event Action<Health, float> OnAnyDamaged;

    // Static: fires for ANY Health on actual HP gain (popup systems).
    public static event Action<Health, float> OnAnyHealed;

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        defensePower = Mathf.Max(0f, defensePower);

        currentHealth = startAtFullHealth
            ? maxHealth
            : Mathf.Clamp(currentHealth, 0f, maxHealth);

        isDead = currentHealth <= 0f;
    }

    public void SetDefensePower(float newDefensePower)
    {
        defensePower = Mathf.Max(0f, newDefensePower);
    }

    public void AssignShield(Shield newShield) => shield = newShield;

    public void RemoveShield() => shield = null;

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f || IsInvulnerable)
            return;

        if (shield != null)
            shield.Absorb(ref amount);

        if (amount <= 0f)
        {
            // Fully blocked by shield — HP unchanged, but show a "0".
            OnAnyDamaged?.Invoke(this, 0f);
            return;
        }

        amount *= Mathf.Max(0f, IncomingDamageMultiplier);

        if (armor > 0f)
            amount *= ArmorScale / (ArmorScale + armor);

        float finalDamage = Mathf.Max(0f, amount - defensePower);

        if (finalDamage <= 0f)
        {
            // Fully blocked by defense — HP unchanged, but show a "0".
            OnAnyDamaged?.Invoke(this, 0f);
            return;
        }

        bool floored = false;

        if (MinHealth > 0f && currentHealth - finalDamage <= MinHealth)
        {
            finalDamage = Mathf.Max(0f, currentHealth - MinHealth);
            floored = true;
        }

        currentHealth = Mathf.Max(0f, currentHealth - finalDamage);

        OnDamaged?.Invoke();
        OnAnyDamaged?.Invoke(this, finalDamage);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (floored)
        {
            OnFloorReached?.Invoke();
            return;
        }

        if (currentHealth <= 0f)
            Die();
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        float previousHealth = currentHealth;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);

        if (!Mathf.Approximately(previousHealth, currentHealth))
        {
            OnAnyHealed?.Invoke(this, currentHealth - previousHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }
    }

    public void SetMaxHealth(
        float newMaxHealth,
        bool refillHealth = true)
    {
        maxHealth = Mathf.Max(1f, newMaxHealth);

        if (refillHealth)
            currentHealth = maxHealth;
        else
            currentHealth = Mathf.Min(currentHealth, maxHealth);

        isDead = currentHealth <= 0f;

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (isDead)
            OnDeath?.Invoke();
    }

    // Brings a defeated entity back (Cashino's Jackpot). Death listeners stay
    // subscribed, so a second death fires OnDeath again as usual.
    public void Revive(float healthFraction = 1f)
    {
        if (!isDead)
            return;

        isDead = false;
        currentHealth = Mathf.Clamp(maxHealth * Mathf.Clamp01(healthFraction), 1f, maxHealth);

        OnAnyHealed?.Invoke(this, currentHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    /// <summary>Story battles: defeats a living entity outright (ignores shield, defense and the HP floor).</summary>
    public void Kill()
    {
        if (isDead)
            return;

        float previous = currentHealth;
        MinHealth = 0f;
        currentHealth = 0f;

        OnDamaged?.Invoke();
        OnAnyDamaged?.Invoke(this, previous);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        Die();
    }

    /// <summary>Story battles: sets HP to a fraction of max on a living entity.</summary>
    public void SetHealthFraction(float fraction)
    {
        if (isDead)
            return;

        float previous = currentHealth;
        currentHealth = Mathf.Clamp(maxHealth * Mathf.Clamp01(fraction), 1f, maxHealth);

        if (currentHealth > previous)
            OnAnyHealed?.Invoke(this, currentHealth - previous);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void RestoreFullHealth()
    {
        if (isDead)
            return;

        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        if (deathSfx != null)
            Audio.PlaySFX2D(deathSfx);

        if (!DeferDeathVFX)
            SpawnDeathVFX();

        OnDeath?.Invoke();

        Debug.Log($"[{gameObject.name}] has been defeated.", this);
    }

    // Spawns the death VFX at the entity's current position. Safe to call
    // once even when DeferDeathVFX is on (callers decide the timing).
    public void SpawnDeathVFX()
    {
        if (deathVfxPrefab != null)
            Instantiate(deathVfxPrefab, transform.position, Quaternion.identity);
    }
}
