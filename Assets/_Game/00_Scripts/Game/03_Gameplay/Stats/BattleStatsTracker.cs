using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Slafurry.Systems.Pause;

/// <summary>
/// Counts what each party member does during one battle: damage dealt
/// (bullets, EX skills, bursts — everything that goes through
/// <see cref="CombatEventBus.ReportDamage"/>), kills, damage taken, healing
/// received and time on the field. Added by <see cref="GameplayManager"/>.
///
/// When the battle ends, <see cref="Finish"/> turns the numbers into a
/// <see cref="BattleRecord"/> and stores it in <see cref="BattleHistory"/>.
/// Press Tab during a battle to see the live numbers.
/// </summary>
public class BattleStatsTracker : MonoBehaviour
{
    public static BattleStatsTracker Current { get; private set; }

    /// <summary>Raised once when the battle's record has been saved.</summary>
    public static event Action<BattleRecord> OnBattleFinished;

    private readonly Dictionary<string, BattleCharacterStat> stats = new Dictionary<string, BattleCharacterStat>();
    private readonly List<string> order = new List<string>();

    private CharacterSwitcher switcher;
    private float duration;
    private int powerUpsCollected;
    private BattleRecord finishedRecord;

    public bool IsFinished => finishedRecord != null;
    public BattleRecord FinishedRecord => finishedRecord;

    private void Awake()
    {
        Current = this;
    }

    private void OnEnable()
    {
        CombatEventBus.OnTeamDealtDamage += HandleTeamDealtDamage;
        CombatEventBus.OnEnemyKilled += HandleEnemyKilled;
        Health.OnAnyDamaged += HandleAnyDamaged;
        Health.OnAnyHealed += HandleAnyHealed;
        PowerUpPickup.OnCollected += HandlePowerUpCollected;
    }

    private void OnDisable()
    {
        CombatEventBus.OnTeamDealtDamage -= HandleTeamDealtDamage;
        CombatEventBus.OnEnemyKilled -= HandleEnemyKilled;
        Health.OnAnyDamaged -= HandleAnyDamaged;
        Health.OnAnyHealed -= HandleAnyHealed;
        PowerUpPickup.OnCollected -= HandlePowerUpCollected;
    }

    private void OnDestroy()
    {
        if (Current == this)
            Current = null;
    }

    private void Update()
    {
        if (IsFinished)
            return;

        HandleLiveStatsKey();

        duration += Time.deltaTime;

        if (switcher == null)
            switcher = FindFirstObjectByType<CharacterSwitcher>();

        Character active = switcher != null ? switcher.ActiveCharacterComponent : null;

        if (active != null)
            Get(active).fieldSeconds += Time.deltaTime;
    }

    // Tab: live stats (pauses the game). Not while another pause holder
    // (pause menu, tutorial, dialog) owns the screen.
    private void HandleLiveStatsKey()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || !keyboard.tabKey.wasPressedThisFrame)
            return;

        if (BattleHistoryUI.Open != null || BattleHistoryUI.LastClosedFrame == Time.frameCount || Pause.IsPaused || Time.timeScale <= 0f)
            return;

        BattleHistoryUI.Show(Snapshot(false), "RESUME", live: true, pauseGame: true);
    }

    // ---- event handlers ---------------------------------------------------

    private void HandleTeamDealtDamage(Character dealer, float amount)
    {
        if (IsFinished || dealer == null || amount <= 0f)
            return;

        Get(dealer).damageDealt += amount;
    }

    private void HandleEnemyKilled(Character killer, Health enemy)
    {
        if (IsFinished || killer == null)
            return;

        Get(killer).kills++;
    }

    private void HandleAnyDamaged(Health health, float amount)
    {
        if (IsFinished || amount <= 0f)
            return;

        Character character = PartyMemberOf(health);

        if (character != null)
            Get(character).damageTaken += amount;
    }

    private void HandleAnyHealed(Health health, float amount)
    {
        if (IsFinished || amount <= 0f)
            return;

        Character character = PartyMemberOf(health);

        if (character != null)
            Get(character).healingReceived += amount;
    }

    private void HandlePowerUpCollected(PowerUpType type)
    {
        if (!IsFinished)
            powerUpsCollected++;
    }

    private static Character PartyMemberOf(Health health)
    {
        if (health == null)
            return null;

        Character character = health.GetComponent<Character>();
        return character != null && SkillTargets.IsPartyMember(character) ? character : null;
    }

    private BattleCharacterStat Get(Character character)
    {
        string id = !string.IsNullOrEmpty(character.CharacterId)
            ? character.CharacterId
            : character.name;

        if (!stats.TryGetValue(id, out BattleCharacterStat stat))
        {
            stat = new BattleCharacterStat
            {
                characterId = id,
                characterName = !string.IsNullOrEmpty(character.CharacterName) ? character.CharacterName : character.name,
            };

            stats.Add(id, stat);
            order.Add(id);
        }

        return stat;
    }

    // ---- results ----------------------------------------------------------

    /// <summary>
    /// The numbers so far as a record (party slot order, then anyone who
    /// left the party mid-battle). Does not save anything.
    /// </summary>
    public BattleRecord Snapshot(bool victory)
    {
        if (finishedRecord != null)
            return finishedRecord;

        // Every current party member gets a row, even with zero damage.
        foreach (Character member in SkillTargets.Party)
            if (member != null)
                Get(member);

        var record = new BattleRecord
        {
            victory = victory,
            storyBattle = StoryBattleController.Active != null,
            durationSeconds = duration,
            finishedAtUtc = DateTime.UtcNow.ToString("o"),
            powerUpsCollected = powerUpsCollected,
        };

        LevelData level = LevelSystem.Instance != null ? LevelSystem.Instance.CurrentLevel : null;

        if (level != null)
        {
            record.levelId = level.LevelId;
            record.levelName = level.LevelName;
        }

        var partyIds = new List<string>();

        foreach (Character member in SkillTargets.Party)
            if (member != null && !string.IsNullOrEmpty(member.CharacterId))
                partyIds.Add(member.CharacterId);

        foreach (string id in partyIds)
            if (stats.TryGetValue(id, out BattleCharacterStat stat))
                record.characters.Add(Copy(stat));

        foreach (string id in order)
            if (!partyIds.Contains(id))
                record.characters.Add(Copy(stats[id]));

        return record;
    }

    /// <summary>Ends tracking, saves the record to the history and returns it. Safe to call twice.</summary>
    public BattleRecord Finish(bool victory)
    {
        if (finishedRecord != null)
            return finishedRecord;

        finishedRecord = Snapshot(victory);
        BattleHistory.Add(finishedRecord);
        OnBattleFinished?.Invoke(finishedRecord);
        return finishedRecord;
    }

    private static BattleCharacterStat Copy(BattleCharacterStat s) => new BattleCharacterStat
    {
        characterId = s.characterId,
        characterName = s.characterName,
        damageDealt = Mathf.Round(s.damageDealt),
        kills = s.kills,
        damageTaken = Mathf.Round(s.damageTaken),
        healingReceived = Mathf.Round(s.healingReceived),
        fieldSeconds = s.fieldSeconds,
    };
}
