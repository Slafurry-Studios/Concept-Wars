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
    private readonly Dictionary<Health, float> atFloorFor = new();

    // A clean copy of each enemy, taken the frame it first appears, for RespawnEnemy.
    // (Copying a living enemy later would also copy its hit flash and the damage
    // numbers parented to it, frozen mid-animation.)
    private readonly Dictionary<EnemyData, GameObject> templates = new();
    private GameObject templateHolder;

    // An enemy held at its floor shows "0" on every hit. After this long it gets
    // some HP back, so the player keeps seeing damage and has to beat it down again.
    private const float FloorRecoverAfter = 4f;
    private const float FloorRecoverAmount = 0.25f;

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

            if (health != null && !health.IsDead && seenEnemies.Add(binder.Data))
                SaveTemplate(binder);

            if (health != null && enemyFloors.TryGetValue(binder.Data, out float fraction))
            {
                health.MinHealth = fraction > 0f ? Mathf.Max(1f, health.MaxHealth * fraction) : 0f;
                RecoverIfStuck(health, fraction);
            }
        }
    }

    private void SaveTemplate(EnemyDataBinder binder)
    {
        if (templates.ContainsKey(binder.Data))
            return;

        if (templateHolder == null)
        {
            // Inactive, so the copies never wake up (Awake/OnEnable) until they're used.
            templateHolder = new GameObject("EnemyTemplates");
            templateHolder.SetActive(false);
            templateHolder.transform.SetParent(transform, false);
        }

        templates[binder.Data] = Instantiate(binder.gameObject, templateHolder.transform);
    }

    private void RecoverIfStuck(Health health, float floor)
    {
        if (!health.IsAtFloor)
        {
            atFloorFor.Remove(health);
            return;
        }

        float stuck = (atFloorFor.TryGetValue(health, out float t) ? t : 0f) + Time.deltaTime;

        // The event waiting on this enemy's fall fires the moment it lands on the floor;
        // anything later means nothing is about to happen to it.
        if (stuck >= FloorRecoverAfter)
        {
            health.SetHealthFraction(floor + FloorRecoverAmount);
            stuck = 0f;
        }

        atFloorFor[health] = stuck;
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

            case BattleEventTrigger.AnnihilatorActive:
                AnnihilatorManifestation m = FindFirstObjectByType<AnnihilatorManifestation>();
                return m != null && m.IsManifesting;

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

            case BattleActionType.KillEnemy:
                foreach (Health h in EnemyHealths(a.enemy))
                    h.Kill();
                break;

            case BattleActionType.RespawnEnemy:
                yield return Respawn(a.enemy, a.value, a.toast);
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

        while (switcher.IsSwitching)
            yield return null;

        // One guide per control and character: Bokusu's shield gets its own EX guide after Ei-Pi's.
        CharacterData who = a.guide == BattleGuide.ExSkill
            ? switcher.ActiveCharacterComponent?.Data
            : a.guide == BattleGuide.Switch ? a.character : null;
        string suffix = who != null ? "_" + who.name.ToLowerInvariant() : string.Empty;
        var step = new GuideStep { Speaker = a.guideSpeaker, Message = a.guideMessage, Id = "battle_" + a.guide.ToString().ToLowerInvariant() + suffix };
        AnnihilatorManifestation manifestation = FindFirstObjectByType<AnnihilatorManifestation>();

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

                // The player already switched to them: nothing left to teach.
                if (IsActive(a.character))
                {
                    TutorialGuideUI.MarkSeen(step.Id);
                    yield break;
                }

                switcher.ResetCooldown();
                int slot = switcher.SlotOf(a.character);

                if (slot < 0)
                    yield break;

                step.Target = switcher.SwitchButtonRect(slot);
                step.Key = slot == 0 ? Key.Digit1 : slot == 1 ? Key.Digit2 : Key.Digit3;
                break;
            }

            case BattleGuide.Annihilator:
                FeatureLocks.Unlock(GameFeature.Annihilator);

                // Already manifesting or choosing a hierarchy: the button has been found.
                // (A manifestation that already ended is asked for again: the finale happens inside it.)
                if (manifestation != null && (manifestation.IsManifesting || manifestation.IsChoosing))
                {
                    TutorialGuideUI.MarkSeen(step.Id);
                    yield break;
                }

                manifestation?.ReadyNow();
                step.Target = ButtonRect("ManifestationBtn");
                step.Key = Key.L;
                step.DoneWhen = () => manifestation != null && (manifestation.IsChoosing || manifestation.IsManifesting);
                break;

            case BattleGuide.AnnihilatorType:
            {
                step.Id += "_" + a.hierarchy.ToString().ToLowerInvariant();
                string name = "Choice_" + a.hierarchy;
                RectTransform choice = null;


                for (float t = 0f; t < 10f && (choice = ButtonRect(name)) == null; t += Time.unscaledDeltaTime)
                {
                    // Chosen before the guide could point at it.
                    if (manifestation != null && !manifestation.IsChoosing && manifestation.IsManifesting)
                        break;

                    yield return null;
                }

                if (choice == null)
                {
                    TutorialGuideUI.MarkSeen(step.Id);
                    yield break;
                }

                step.Target = choice;
                step.PauseGame = false; // the choice already holds the game
                step.DoneWhen = () => manifestation == null || !manifestation.IsChoosing;
                break;
            }
        }

        // Nothing to point at (the button isn't on screen): skip rather than block the battle.
        if (a.guide != BattleGuide.Move && step.Target == null)
            yield break;

        yield return TutorialGuideUI.Run(step);
    }

    private bool IsActive(CharacterData character) =>
        character != null && switcher.ActiveCharacterComponent != null && switcher.ActiveCharacterComponent.Data == character;

    // The enemy is defeated for real, then a fresh one takes its place.
    // A line on the action (e.g. "GET UP!") is said between the fall and the return.
    private IEnumerator Respawn(EnemyData enemy, float fraction, StoryToastLine line)
    {
        var spots = new List<(Transform parent, Vector3 position)>();

        foreach (Health health in EnemyHealths(enemy))
        {
            EnemyDataBinder binder = health.GetComponentInParent<EnemyDataBinder>();
            Transform body = binder != null ? binder.transform : health.transform;
            spots.Add((body.parent, body.localPosition));
            health.Kill();
        }

        if (spots.Count == 0 || !templates.TryGetValue(enemy, out GameObject template) || template == null)
            yield break;

        // Let the death animation play out.
        yield return new WaitForSeconds(1.3f);

        if (line != null && !string.IsNullOrWhiteSpace(line.text))
        {
            StorySystem.Instance?.Toasts?.Show(line);
            yield return WaitForToasts();
        }

        var spawned = new List<GameObject>();

        foreach (var spot in spots)
        {
            if (spot.parent == null)
                continue;

            // Instantiating under an active parent wakes it up as a fresh enemy.
            GameObject copy = Instantiate(template, spot.parent, false);
            copy.name = template.name.Replace("(Clone)", string.Empty);
            copy.transform.localPosition = spot.position;
            spawned.Add(copy);
        }

        yield return null;

        foreach (GameObject copy in spawned)
        {
            if (copy == null)
                continue;

            Health health = copy.GetComponentInChildren<Health>();
            copy.GetComponentInParent<EnemyCollection>()?.Add(health);

            if (health != null && fraction > 0f && fraction < 1f)
                health.SetHealthFraction(fraction);
        }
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
