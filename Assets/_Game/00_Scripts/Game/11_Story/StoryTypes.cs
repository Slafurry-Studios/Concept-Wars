using System;
using UnityEngine;

public enum StoryLineStyle
{
    /// <summary>Speaker name + text in the dialogue box, with the speaker's portrait.</summary>
    Dialogue,
    /// <summary>Centered narration over the background, no speaker.</summary>
    Narration,
    /// <summary>Big rule card: Label ("RULE 01"), Heading and body Text.</summary>
    Rule,
    /// <summary>Chapter title card: Label ("CHAPTER 3") + Heading.</summary>
    Title
}

public enum StoryLineEffect
{
    None,
    /// <summary>White screen flash when the line appears.</summary>
    Flash,
    /// <summary>Screen shake when the line appears.</summary>
    Shake
}

public enum StorySegmentType
{
    Dialogue,
    Battle
}

/// <summary>When a battle toast appears.</summary>
public enum StoryToastTrigger
{
    /// <summary>At Time seconds after the battle starts.</summary>
    Time,
    /// <summary>Scripted perfect-switch drill: once an enemy bullet nears the active unit (after Not Before), slow-mo + a guaranteed perfect-switch window.</summary>
    SwitchDrill,
    /// <summary>The player performed a Perfect Switch.</summary>
    PerfectSwitch,
    /// <summary>The player performed a Counter Tag-In.</summary>
    CounterTagIn,
    /// <summary>Switching is (or becomes) available.</summary>
    SwitchReady,
    /// <summary>A manual switch started (the switching window: the whole party is on the field).</summary>
    SwitchingWindow,
    /// <summary>The Annihilator hierarchy choice opened.</summary>
    AnnihilatorChoice,
    /// <summary>The Annihilator manifested.</summary>
    Annihilator
}

/// <summary>Onboarding: what the player must do in a chapter's After Scene before its follow-up dialogue plays.</summary>
public enum StoryAfterAction
{
    None,
    ShopPurchase,
    GachaPull,
    ObjectiveClaim
}

[Serializable]
public class StoryLine
{
    public StoryLineStyle style = StoryLineStyle.Dialogue;

    [Tooltip("Speaking character (portrait + name). Leave empty for non-character speakers.")]
    public CharacterData speaker;

    [Tooltip("Name shown when there is no speaker character (e.g. Fajar, Council), or to override it.")]
    public string speakerName;

    [Tooltip("Show the speaker's portrait on the right instead of the left.")]
    public bool rightSide;

    [Tooltip("Rule / Title: small label above the heading (e.g. RULE 01, CHAPTER 3).")]
    public string label;

    [Tooltip("Rule / Title: big heading.")]
    public string heading;

    [TextArea(2, 6)] public string text;

    [Tooltip("Black background for this line (prologue voice, fades).")]
    public bool blackScreen;

    [Tooltip("Switch the story background from this line on (scene change). Empty = keep the current one.")]
    public Sprite background;

    public StoryLineEffect effect = StoryLineEffect.None;

    public string DisplayName =>
        !string.IsNullOrWhiteSpace(speakerName) ? speakerName :
        speaker != null ? speaker.CharacterName : string.Empty;
}

/// <summary>A speaker line shown as a small toast during battles or after a story redirects to a menu.</summary>
[Serializable]
public class StoryToastLine
{
    [Tooltip("Battle (Time trigger): seconds after the battle starts. Battle (event triggers): delay after the event. After-scene toasts: delay after the previous one.")]
    [Min(0f)] public float time;

    [Tooltip("Battle only. Event triggers fire in list order: a group (consecutive lines with the same trigger) waits until the previous group has played.")]
    public StoryToastTrigger trigger = StoryToastTrigger.Time;

    [Tooltip("Battle event triggers: ignore the event before this many seconds into the battle.")]
    [Min(0f)] public float notBefore;
    public CharacterData speaker;
    public string speakerName;
    [TextArea(1, 3)] public string text;
    [Min(0.5f)] public float duration = 4.5f;

    public string DisplayName =>
        !string.IsNullOrWhiteSpace(speakerName) ? speakerName :
        speaker != null ? speaker.CharacterName : string.Empty;
}

[Serializable]
public class StorySegment
{
    public StorySegmentType type = StorySegmentType.Dialogue;

    [Header("Dialogue")]
    public StoryLine[] lines = new StoryLine[0];

    [Header("Battle")]
    public LevelData level;

    [Tooltip("Fixed party for this battle (1-3). Ownership is not required.")]
    public CharacterData[] team = new CharacterData[0];

    [Tooltip("Scripted loss: the story continues when the party falls or the timer runs out.")]
    public bool scriptedLoss;

    [Min(5f), Tooltip("Scripted loss: seconds survived before the battle ends as a loss.")]
    public float scriptedLossSeconds = 45f;

    [Tooltip("Tutorial / banter toasts shown during the battle.")]
    public StoryToastLine[] battleToasts = new StoryToastLine[0];

    [Tooltip("Battle script: events run in order, each waiting for its trigger after the previous one finished.")]
    public BattleEvent[] events = new BattleEvent[0];
}

/// <summary>What starts a battle event (checked only after the previous event finished).</summary>
public enum BattleEventTrigger
{
    /// <summary>Right away.</summary>
    Immediately,
    /// <summary>Value seconds (game time) after the previous event finished.</summary>
    AfterSeconds,
    /// <summary>The Enemy is held at its HP floor (it would have died).</summary>
    EnemyAtFloor,
    /// <summary>The Enemy's HP is at or under Value (0-1).</summary>
    EnemyHpBelow,
    /// <summary>The Enemy is on the field.</summary>
    EnemyAppears,
    /// <summary>Every Enemy of this kind seen so far is gone.</summary>
    EnemyDefeated,
    /// <summary>The fielded teammate's HP is at or under Value (0-1).</summary>
    ActiveHpBelow,
    /// <summary>The player's Annihilator manifestation is on the field.</summary>
    AnnihilatorActive
}

public enum BattleActionType
{
    /// <summary>Shows Toast and waits until it has been read.</summary>
    Toast,
    /// <summary>Tutorial guide (pause, darken, blink the target). Waits until the player does it.</summary>
    Guide,
    /// <summary>Unlocks Feature for good.</summary>
    Unlock,
    /// <summary>The Enemy can't drop below Value (0-1) of its max HP. 0 = off.</summary>
    EnemyFloor,
    /// <summary>The Enemy gets back up with Value (0-1) of its max HP.</summary>
    ReviveEnemy,
    /// <summary>The Enemy takes 1/Value damage (Value 2 = twice as tough).</summary>
    BuffEnemy,
    /// <summary>The party can't drop below Value (0-1) of max HP. 0 = off.</summary>
    PartyFloor,
    /// <summary>Every fielded teammate's HP becomes Value (0-1); fallen ones get up.</summary>
    PartyHealth,
    /// <summary>Character is kept off the field (and out of the HUD) until Join.</summary>
    Bench,
    /// <summary>Benched Character arrives with full HP.</summary>
    Join,
    /// <summary>Replacement takes over Character's slot, on the field if Character was.</summary>
    Replace,
    /// <summary>Waits Value seconds (game time).</summary>
    Wait,
    /// <summary>The Enemy is defeated for real (HP to 0, death animation), then a fresh one spawns in its place with Value (0-1) of its max HP (0 = full). Toast, if set, is said in between.</summary>
    RespawnEnemy,
    /// <summary>The Enemy is defeated outright (HP to 0).</summary>
    KillEnemy
}

/// <summary>Which control a Guide action teaches.</summary>
public enum BattleGuide
{
    /// <summary>Move with WASD / arrows. No pause; done after the player moves.</summary>
    Move,
    ExSkill,
    /// <summary>Switch to Character.</summary>
    Switch,
    Annihilator,
    /// <summary>In the Annihilator choice, pick Hierarchy.</summary>
    AnnihilatorType
}

[Serializable]
public class BattleAction
{
    public BattleActionType type = BattleActionType.Toast;

    [Tooltip("Toast")]
    public StoryToastLine toast = new StoryToastLine();

    [Tooltip("Guide")]
    public BattleGuide guide = BattleGuide.ExSkill;
    public string guideSpeaker;
    [TextArea(1, 3)] public string guideMessage;
    [Tooltip("Guide (AnnihilatorType): the hierarchy to pick.")]
    public CharacterType hierarchy = CharacterType.ABSTRACT;

    [Tooltip("Unlock")]
    public GameFeature feature = GameFeature.ExSkill;

    [Tooltip("EnemyFloor, ReviveEnemy, BuffEnemy")]
    public EnemyData enemy;

    [Tooltip("Bench, Join, Replace, Guide (Switch)")]
    public CharacterData character;
    [Tooltip("Replace: who takes the slot")]
    public CharacterData replacement;

    [Tooltip("EnemyFloor / ReviveEnemy / PartyFloor / PartyHealth: share of max HP (0-1). BuffEnemy: toughness. Wait: seconds.")]
    public float value;
}

[Serializable]
public class BattleEvent
{
    [Tooltip("Your own label, e.g. \"1c Anon rises and flees\".")]
    public string note;

    public BattleEventTrigger trigger = BattleEventTrigger.Immediately;

    [Tooltip("EnemyAtFloor / EnemyHpBelow / EnemyAppears / EnemyDefeated")]
    public EnemyData enemy;

    [Tooltip("AfterSeconds: seconds. EnemyHpBelow / ActiveHpBelow: share of max HP (0-1).")]
    public float value;

    [Min(0f), Tooltip("Fire anyway after this many seconds of waiting (0 = never), so a battle can't get stuck when the player plays too well.")]
    public float fallbackSeconds;

    [Tooltip("Run in order. A Guide or Wait holds the next action until it finishes.")]
    public BattleAction[] actions = new BattleAction[0];
}

[Serializable]
public class StoryRewardEntry
{
    public RewardData reward;
    [Min(1)] public int amount = 1;
}
