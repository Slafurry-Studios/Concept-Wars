using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Plays a story battle's script (<see cref="StorySegment.events"/>): each
/// event waits for its trigger after the previous one finished, then runs its
/// actions in order. Used by the tutorial chapters for enemies that get back
/// up, teammates who arrive or swap in mid-fight, and the control guides.
/// Added by <see cref="StoryBattleController"/> when the segment has events.
/// </summary>
public class BattleEventRunner : MonoBehaviour
{
    private BattleEvent[] events;
    private CharacterSwitcher switcher;
    private readonly Dictionary<EnemyData, float> enemyFloors = new();
    private readonly HashSet<EnemyData> seenEnemies = new();

    public static BattleEventRunner Active { get; private set; }

    /// <summary>The event currently waiting or running (for debugging and tests).</summary>
    public int CurrentIndex { get; private set; } = -1;
    public bool IsFinished { get; private set; }

    public static BattleEventRunner Run(GameObject host, BattleEvent[] script)
    {
        var runner = host.AddComponent<BattleEventRunner>();
        runner.events = script ?? new BattleEvent[0];
        return runner;
    }

    private void Awake() => Active = this;

    private void OnDestroy()
    {
        if (Active == this)
            Active = null;
    }

    private IEnumerator Start()
    {
        while ((switcher = FindFirstObjectByType<CharacterSwitcher>()) == null || !switcher.IsReady)
            yield return null;

        for (int i = 0; i < events.Length; i++)
        {
            CurrentIndex = i;
            BattleEvent e = events[i];

            if (e == null)
                continue;

            float since = 0f;

            while (!Triggered(e, since))
            {
                since += Time.deltaTime;
                yield return null;
            }

            if (!string.IsNullOrWhiteSpace(e.note))
                Debug.Log($"[BattleEventRunner] Event {i}: {e.note}");

            foreach (BattleAction action in e.actions)
            {
                if (action != null)
                    yield return Do(action);
            }
        }

        IsFinished = true;
    }

    private void Update()
    {
        // Floors also apply to enemies that spawn after the rule was set.
        foreach (EnemyDataBinder binder in FindObjectsByType<EnemyDataBinder>(FindObjectsSortMode.None))
        {
            if (binder.Data == null)
                continue;

            Health health = binder.GetComponentInChildren<Health>();

            if (health != null && !health.IsDead)
                seenEnemies.Add(binder.Data);

            if (health != null && enemyFloors.TryGetValue(binder.Data, out float fraction))
                health.MinHealth = fraction > 0f ? Mathf.Max(1f, health.MaxHealth * fraction) : 0f;
        }
    }

    // ---- triggers ------------------------------------------------------------

    private bool Triggered(BattleEvent e, float since)
    {
        if (e.fallbackSeconds > 0f && since >= e.fallbackSeconds)
            return true;

        switch (e.trigger)
        {
            case BattleEventTrigger.Immediately:
                return true;

            case BattleEventTrigger.AfterSeconds:
                return since >= e.value;

            case BattleEventTrigger.EnemyAtFloor:
                foreach (Health h in EnemyHealths(e.enemy))
                    if (h.IsAtFloor) return true;
                return false;

            case BattleEventTrigger.EnemyHpBelow:
                foreach (Health h in EnemyHealths(e.enemy))
                    if (h.HealthPercentage <= e.value) return true;
                return false;

            case BattleEventTrigger.EnemyAppears:
                return EnemyHealths(e.enemy).Count > 0;

            case BattleEventTrigger.EnemyDefeated:
                return e.enemy != null && seenEnemies.Contains(e.enemy) && EnemyHealths(e.enemy).Count == 0;

            case BattleEventTrigger.ActiveHpBelow:
                Health active = switcher.ActiveCharacter != null ? switcher.ActiveCharacter.GetComponent<Health>() : null;
                return active != null && active.HealthPercentage <= e.value;
        }

        return true;
    }

    private static List<Health> EnemyHealths(EnemyData enemy)
    {
        var list = new List<Health>();

        if (enemy == null)
            return list;

        foreach (EnemyDataBinder binder in FindObjectsByType<EnemyDataBinder>(FindObjectsSortMode.None))
        {
            if (binder.Data != enemy || !binder.isActiveAndEnabled)
                continue;

            Health health = binder.GetComponentInChildren<Health>();

            if (health != null && !health.IsDead)
                list.Add(health);
        }

        return list;
    }

    // ---- actions -------------------------------------------------------------

    private IEnumerator Do(BattleAction a)
    {
        // Party changes wait for a running switch to settle (the formation is spread out mid-switch).
        if (a.type == BattleActionType.Bench || a.type == BattleActionType.Join || a.type == BattleActionType.Replace)
        {
            while (switcher.IsSwitching)
                yield return null;
        }

        switch (a.type)
        {
            case BattleActionType.Toast:
                StorySystem.Instance?.Toasts?.Show(a.toast);
                // The next action waits until the speaker has finished the line.
                yield return WaitForToasts();
                break;

            case BattleActionType.Guide:
                yield return Guide(a);
                break;

            case BattleActionType.Unlock:
                FeatureLocks.Unlock(a.feature);
                break;

            case BattleActionType.EnemyFloor:
                if (a.enemy != null)
                    enemyFloors[a.enemy] = a.value;
                break;

            case BattleActionType.ReviveEnemy:
                foreach (Health h in EnemyHealths(a.enemy))
                    h.SetHealthFraction(a.value > 0f ? a.value : 1f);
                break;

            case BattleActionType.BuffEnemy:
                foreach (Health h in EnemyHealths(a.enemy))
                    h.IncomingDamageMultiplier /= Mathf.Max(0.01f, a.value);
                break;

            case BattleActionType.PartyFloor:
                switcher.SetPartyFloor(a.value);
                break;

            case BattleActionType.PartyHealth:
                switcher.SetPartyHealth(a.value);
                break;

            case BattleActionType.Bench:
                switcher.Bench(switcher.SlotOf(a.character));
                break;

            case BattleActionType.Join:
                switcher.Join(switcher.SlotOf(a.character));
                break;

            case BattleActionType.Replace:
                switcher.Replace(switcher.SlotOf(a.character), a.replacement);
                break;

            case BattleActionType.Wait:
                yield return new WaitForSeconds(Mathf.Max(0f, a.value));
                break;
        }
    }

    private IEnumerator Guide(BattleAction a)
    {
        // A guide right after a switch guide must wait for the newcomer to be on the field,
        // and never cuts into a line someone is still saying.
        while (switcher.IsSwitching)
            yield return null;

        yield return WaitForToasts();

        // One guide per control and character: Bokusu's shield gets its own EX guide after Ei-Pi's.
        CharacterData who = a.guide == BattleGuide.ExSkill
            ? switcher.ActiveCharacterComponent?.Data
            : a.guide == BattleGuide.Switch ? a.character : null;
        string suffix = who != null ? "_" + who.name.ToLowerInvariant() : string.Empty;
        var step = new GuideStep { Speaker = a.guideSpeaker, Message = a.guideMessage, Id = "battle_" + a.guide.ToString().ToLowerInvariant() + suffix };

        switch (a.guide)
        {
            case BattleGuide.Move:
            {
                Transform mover = FindFirstObjectByType<PlayerMovement>()?.transform;
                Vector3 start = mover != null ? mover.position : Vector3.zero;
                step.PauseGame = false;
                step.DoneWhen = () => mover == null || (mover.position - start).sqrMagnitude > 0.5f;
                break;
            }

            case BattleGuide.ExSkill:
                FeatureLocks.Unlock(GameFeature.ExSkill);
                FindFirstObjectByType<ExSkillController>()?.ResetCooldown(switcher.ActiveCharacterComponent);
                step.Target = ButtonRect("ExSkillBtn");
                step.Key = Key.K;
                break;

            case BattleGuide.Switch:
            {
                FeatureLocks.Unlock(GameFeature.Switch);
                switcher.ResetCooldown();
                int slot = switcher.SlotOf(a.character);
                step.Target = switcher.SwitchButtonRect(slot);
                step.Key = slot == 0 ? Key.Digit1 : slot == 1 ? Key.Digit2 : Key.Digit3;
                break;
            }

            case BattleGuide.Annihilator:
                FeatureLocks.Unlock(GameFeature.Annihilator);
                FindFirstObjectByType<AnnihilatorManifestation>()?.ReadyNow();
                step.Target = ButtonRect("ManifestationBtn");
                step.Key = Key.L;
                break;

            case BattleGuide.AnnihilatorType:
            {
                string name = "Choice_" + a.hierarchy;
                RectTransform choice = null;

                for (float t = 0f; t < 10f && (choice = ButtonRect(name)) == null; t += Time.unscaledDeltaTime)
                    yield return null;

                step.Target = choice;
                step.PauseGame = false; // the choice already holds the game
                step.Id += "_" + a.hierarchy.ToString().ToLowerInvariant();
                break;
            }
        }

        yield return TutorialGuideUI.Run(step);
    }

    private static IEnumerator WaitForToasts()
    {
        StoryToastUI toasts = StorySystem.Instance != null ? StorySystem.Instance.Toasts : null;

        while (toasts != null && toasts.IsBusy)
            yield return null;
    }

    private static RectTransform ButtonRect(string name)
    {
        foreach (Button b in FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (b.name == name && b.isActiveAndEnabled)
                return (RectTransform)b.transform;
        }

        return null;
    }
}
