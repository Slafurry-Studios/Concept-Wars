using UnityEngine;

/// <summary>
/// Rolls a pickup drop for every enemy that dies (<see cref="EnemyLifecycle.OnAnyEnemyDied"/>)
/// and spawns it where the enemy fell. Bosses always drop a set. Heal gets
/// more likely while the character on the field is hurt. Added by
/// <see cref="GameplayManager"/>; tune the numbers here in the Inspector.
/// </summary>
[RequireComponent(typeof(PowerUpBuffs))]
public class PowerUpDropper : MonoBehaviour
{
    [Header("Drop Chance")]
    [SerializeField, Range(0f, 1f), Tooltip("Chance a regular enemy drops a pickup.")]
    private float dropChance = 0.14f;

    [SerializeField, Min(0), Tooltip("Pickups a boss always drops (one of each type first, then random).")]
    private int bossDrops = 3;

    [SerializeField, Min(0f), Tooltip("Minimum seconds between regular drops, so a wave wipe doesn't flood the field.")]
    private float dropCooldown = 1.5f;

    [SerializeField, Min(1), Tooltip("Most pickups on the field at once.")]
    private int maxOnField = 5;

    [SerializeField, Tooltip("Story battles are scripted; drops are off there unless this is on.")]
    private bool dropInStoryBattles = false;

    [Header("Weights")]
    [SerializeField, Min(0f)] private float attackWeight = 1f;
    [SerializeField, Min(0f)] private float defenseWeight = 1f;
    [SerializeField, Min(0f)] private float healWeight = 1f;

    [SerializeField, Range(0f, 1f), Tooltip("Below this HP share on the field character, heal weight is doubled.")]
    private float hurtThreshold = 0.5f;

    [Header("Pickup")]
    [SerializeField, Min(0.1f)] private float pickupRadius = 0.32f;
    [SerializeField, Min(1f)] private float pickupLifetime = 9f;
    [SerializeField, Min(0f), Tooltip("Downward drift speed (world units / s).")]
    private float fallSpeed = 1.1f;
    [SerializeField, Min(0f), Tooltip("Pickups inside this range fly to the character on the field.")]
    private float magnetRadius = 1.6f;

    private PowerUpBuffs buffs;
    private CharacterSwitcher switcher;
    private float nextDropTime;
    private bool stopped;

    private void Awake()
    {
        buffs = GetComponent<PowerUpBuffs>();
    }

    private void OnEnable()
    {
        EnemyLifecycle.OnAnyEnemyDied += HandleEnemyDied;
        BattleStatsTracker.OnBattleFinished += HandleBattleFinished;
    }

    private void OnDisable()
    {
        EnemyLifecycle.OnAnyEnemyDied -= HandleEnemyDied;
        BattleStatsTracker.OnBattleFinished -= HandleBattleFinished;
    }

    private void HandleBattleFinished(BattleRecord record)
    {
        stopped = true;
        PowerUpPickup.ClearAll();

        if (buffs != null)
            buffs.ClearAll();
    }

    private void HandleEnemyDied(EnemyLifecycle enemy)
    {
        if (stopped || enemy == null)
            return;

        if (!dropInStoryBattles && StoryBattleController.Active != null)
            return;

        if (switcher == null)
            switcher = FindFirstObjectByType<CharacterSwitcher>();

        Vector3 position = enemy.transform.position;

        if (enemy.GetComponent<EnemyBoss>() != null)
        {
            for (int i = 0; i < bossDrops; i++)
            {
                PowerUpType type = i < 3 ? (PowerUpType)i : RollType();
                Spawn(type, position);
            }

            return;
        }

        if (Time.time < nextDropTime || PowerUpPickup.ActiveCount >= maxOnField)
            return;

        if (Random.value > dropChance)
            return;

        nextDropTime = Time.time + dropCooldown;
        Spawn(RollType(), position);
    }

    private PowerUpType RollType()
    {
        float heal = healWeight;
        Health active = switcher != null && switcher.ActiveCharacter != null
            ? switcher.ActiveCharacter.GetComponent<Health>()
            : null;

        if (active != null && active.HealthPercentage < hurtThreshold)
            heal *= 2f;

        float total = attackWeight + defenseWeight + heal;
        if (total <= 0f)
            return PowerUpType.Heal;

        float roll = Random.value * total;
        if (roll < attackWeight) return PowerUpType.AttackUp;
        if (roll < attackWeight + defenseWeight) return PowerUpType.DefenseUp;
        return PowerUpType.Heal;
    }

    private void Spawn(PowerUpType type, Vector3 position)
    {
        PowerUpPickup.Spawn(type, position, buffs, switcher, pickupRadius, pickupLifetime, fallSpeed, magnetRadius);
    }
}
