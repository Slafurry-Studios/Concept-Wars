
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Slafurry.Core.Abstract;
using Slafurry.Systems.Scene;
using Slafurry.Systems.Pause;
using Slafurry.Systems.Audio;

public class GameplayManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyWaveManager enemyWaveManager;

    [Header("Level Completion")]
    [SerializeField] private SceneReference stageScene;
    [SerializeField, Min(0f)] private float returnToMenuDelay = 2f;

    [Header("Battle History / Power-ups")]
    [SerializeField, Tooltip("Show the damage-per-character summary after a regular stage is cleared.")]
    private bool showBattleSummary = true;

    [Header("Music")]
    [SerializeField, Min(0f), Tooltip("Crossfade from the level music to LevelData.BossMusic when the first boss appears.")]
    private float bossMusicFade = 1.2f;

    public bool IsLevelCompleted { get; private set; }

    private Coroutine returnToMenuCoroutine;

    private void Awake()
    {
        // Story battles: StoryBattleController handles toasts, scripted losses and the result.
        if (StorySystem.Instance != null && StorySystem.Instance.IsInStoryBattle &&
            GetComponent<StoryBattleController>() == null)
        {
            gameObject.AddComponent<StoryBattleController>();
        }

        // Line the playable column up with the gap between the HUD side
        // panels at any screen aspect (WebGL / itch.io window sizes).
        PlayAreaCameraFit.Ensure();

        // Damage per character for the battle history panel (Tab = live).
        if (GetComponent<BattleStatsTracker>() == null)
            gameObject.AddComponent<BattleStatsTracker>();

        // ATK / DEF / Heal pickups dropped by defeated enemies.
        if (GetComponent<PowerUpDropper>() == null)
            gameObject.AddComponent<PowerUpDropper>();
    }

    private bool bossIntroShown;
    private bool bossMusicStarted;

    private void Start()
    {
        // Regular stages: optional speaker tips during the battle.
        LevelData level = LevelSystem.Instance != null ? LevelSystem.Instance.CurrentLevel : null;

        // A restart reloads this scene without PrepareLevel: bring the level music back if the
        // previous attempt ended on the boss track (no-op when it is already playing).
        if (level != null && level.LevelMusic != null && AudioSystem.Instance != null)
            Audio.PlayMusic(level.LevelMusic);

        if (StoryBattleController.Active == null && level != null &&
            level.BattleToasts != null && level.BattleToasts.Length > 0)
        {
            StartCoroutine(PlayBattleToasts(level.BattleToasts));
        }
    }

    private IEnumerator PlayBattleToasts(StoryToastLine[] toasts)
    {
        StoryToastLine[] ordered = (StoryToastLine[])toasts.Clone();
        System.Array.Sort(ordered, (a, b) => a.time.CompareTo(b.time));

        float clock = 0f;

        foreach (StoryToastLine toast in ordered)
        {
            if (toast == null)
                continue;

            while (clock < toast.time && !IsLevelCompleted)
            {
                clock += Time.deltaTime;
                yield return null;
            }

            if (IsLevelCompleted)
                yield break;

            StorySystem.Instance?.Toasts?.Show(toast);
        }
    }

    private void HandleBossAppeared(EnemyBoss boss)
    {
        if (IsLevelCompleted)
            return;

        LevelData level = LevelSystem.Instance != null ? LevelSystem.Instance.CurrentLevel : null;

        if (!bossMusicStarted && level != null && level.BossMusic != null && AudioSystem.Instance != null)
        {
            bossMusicStarted = true;
            Audio.PlayMusic(level.BossMusic, bossMusicFade);
        }

        if (bossIntroShown)
            return;

        if (level == null || level.BossIntroToasts == null || level.BossIntroToasts.Length == 0)
            return;

        bossIntroShown = true;
        StorySystem.Instance?.Toasts?.PlaySequence(level.BossIntroToasts);
    }

    private void OnEnable()
    {
        EnemyBoss.OnBossAppeared += HandleBossAppeared;

        if (enemyWaveManager != null)
        {
            enemyWaveManager.OnLevelWon += HandleLevelWon;
        }
    }

    private void OnDisable()
    {
        EnemyBoss.OnBossAppeared -= HandleBossAppeared;

        if (enemyWaveManager != null)
        {
            enemyWaveManager.OnLevelWon -= HandleLevelWon;
        }

        if (returnToMenuCoroutine != null)
        {
            StopCoroutine(returnToMenuCoroutine);
            returnToMenuCoroutine = null;
        }
    }

    private void HandleLevelWon()
    {
        if (IsLevelCompleted)
            return;

        LevelSystem levelSystem = LevelSystem.Instance;

        if (levelSystem == null || levelSystem.CurrentLevel == null)
        {
            Debug.LogError(
                "[GameplayManager] Current level data is unavailable.",
                this);
            return;
        }

        IsLevelCompleted = true;

        // Player EXP (first clear doubles) — granted before CompleteLevel so
        // the first-clear check still sees the level as uncleared.
        GrantPlayerExp(levelSystem.CurrentLevel);

        // Saved to the battle history for story battles too.
        BattleRecord battleRecord = BattleStatsTracker.Current != null
            ? BattleStatsTracker.Current.Finish(true)
            : null;

        if (StoryBattleController.Active != null)
        {
            StoryBattleController.Active.HandleVictory();
            return;
        }

        LevelData completedLevel = levelSystem.CurrentLevel;
        RewardData[] levelRewards = completedLevel.LevelRewards;

        Debug.Log(
            $"[GameplayManager] Level '{completedLevel.LevelName}' completed.",
            this);

        // Unlocks the next stage (LevelData.previousLevel chain).
        if (PlayerSystem.Instance != null)
            PlayerSystem.Instance.CompleteLevel(completedLevel.LevelId);

        Objectives.Report(ObjectiveType.ClearStages, 1);

        // Rewards are granted (and saved) now; only their popup waits for the summary.
        GrantLevelRewards(levelRewards, completedLevel.RewardEntries,
            out List<RewardData> grantedRewards, out List<int> grantedAmounts);

        returnToMenuCoroutine = StartCoroutine(VictorySequence(battleRecord, grantedRewards, grantedAmounts));
    }

    // Battle summary (damage per character) -> reward popup -> stage select.
    private IEnumerator VictorySequence(BattleRecord battleRecord, List<RewardData> grantedRewards, List<int> grantedAmounts)
    {
        if (showBattleSummary && battleRecord != null)
        {
            // Let the last enemy's death effect read before covering the field.
            yield return new WaitForSeconds(0.6f);

            // Paused while open, so stray enemy bullets can't end the run behind it.
            BattleHistoryUI summary = BattleHistoryUI.Show(battleRecord, "CONTINUE", pauseGame: true);

            while (summary != null)
                yield return null;

            Pause.Off(BattleHistoryUI.PauseKey);
        }

        RewardSystem rewardSystem = RewardSystem.Instance;

        if (rewardSystem != null && grantedRewards.Count > 0)
        {
            rewardSystem.ShowRewardPopup(grantedRewards, grantedAmounts);
        }
        // A level with no item rewards still shows the popup for its EXP bar.
        else if (rewardSystem != null && !rewardSystem.IsPopupOpen &&
                 PlayerSystem.Instance != null && PlayerSystem.Instance.HasPendingExpGain)
        {
            rewardSystem.ShowRewardPopup(System.Array.Empty<RewardData>(), System.Array.Empty<int>());
        }

        yield return ReturnToMainMenu();
    }

    // Grants the clear EXP. The reward popup's profile EXP bar
    // (ExpGainBarUI) animates the gain, level-ups included.
    private void GrantPlayerExp(LevelData level)
    {
        if (PlayerSystem.Instance != null && level != null)
            PlayerSystem.Instance.GrantLevelExp(level);
    }

    private void GrantLevelRewards(RewardData[] levelRewards, StoryRewardEntry[] rewardEntries,
        out List<RewardData> grantedRewards, out List<int> grantedAmounts)
    {
        grantedRewards = new List<RewardData>();
        grantedAmounts = new List<int>();

        bool hasEntries = rewardEntries != null && rewardEntries.Length > 0;

        if ((levelRewards == null || levelRewards.Length == 0) && !hasEntries)
        {
            Debug.Log(
                "[GameplayManager] This level has no rewards.",
                this);
            return;
        }

        RewardSystem rewardSystem = RewardSystem.Instance;

        if (rewardSystem == null)
        {
            Debug.LogError(
                "[GameplayManager] RewardSystem is unavailable. " +
                "Level rewards could not be granted.",
                this);
            return;
        }

        List<RewardGrantRequest> requests = new();

        if (hasEntries)
        {
            foreach (StoryRewardEntry entry in rewardEntries)
            {
                if (entry != null && entry.reward != null)
                    requests.Add(new RewardGrantRequest(entry.reward, Mathf.Max(1, entry.amount)));
            }
        }

        foreach (RewardData reward in levelRewards ?? new RewardData[0])
        {
            if (reward == null)
            {
                Debug.LogWarning(
                    "[GameplayManager] A level reward is null.",
                    this);
                continue;
            }

            requests.Add(new RewardGrantRequest(reward, 1));
        }

        if (requests.Count == 0)
        {
            Debug.LogWarning(
                "[GameplayManager] No valid level rewards were found.",
                this);
            return;
        }

        List<RewardGrantResult> results = rewardSystem.GrantRewards(requests);

        bool allGranted = true;

        foreach (RewardGrantResult result in results)
        {
            if (result == null)
            {
                allGranted = false;
                continue;
            }

            if (!result.Success)
            {
                allGranted = false;

                Debug.LogWarning(
                    $"[GameplayManager] Failed to grant reward: " +
                    $"{result.Message}",
                    this);

                continue;
            }

            Debug.Log(
                $"[GameplayManager] Granted reward: " +
                $"{result.Reward.name} x{result.GrantedAmount}.",
                this);

            grantedRewards.Add(result.Reward);
            grantedAmounts.Add(result.GrantedAmount);
        }

        if (!allGranted)
        {
            Debug.LogWarning(
                "[GameplayManager] Some level rewards could not be granted.",
                this);
        }
    }

    private IEnumerator ReturnToMainMenu()
    {
        if (returnToMenuDelay > 0f)
        {
            yield return new WaitForSeconds(returnToMenuDelay);
        }

        if (stageScene == null)
        {
            Debug.LogError(
                "[GameplayManager] Main Menu scene name is empty.",
                this);

            returnToMenuCoroutine = null;
            yield break;
        }

        Debug.Log(
            "[GameplayManager] Returning to Main Menu.",
            this);

        SceneSystem.Load(stageScene);
        returnToMenuCoroutine = null;
    }
}
