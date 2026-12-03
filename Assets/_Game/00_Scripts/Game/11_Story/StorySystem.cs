using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Slafurry.Core.Abstract;
using Slafurry.Systems.Audio;
using Slafurry.Systems.Pause;
using Slafurry.Systems.Scene;

/// <summary>
/// Runs story chapters across scenes: dialogue segments play in the story scene,
/// battle segments in the gameplay scene with a fixed party. Also drives the
/// first-time onboarding (the opening chapters, in order) and the toasts that
/// guide the player after a chapter sends them to the Shop or Gacha.
/// </summary>
public class StorySystem : GameSystem<StorySystem>
{
    [Header("Scenes")]
    [SerializeField] private SceneReference storyScene;
    [SerializeField] private SceneReference gameplayScene;
    [SerializeField] private SceneReference mainMenuScene;
    [SerializeField] private SceneReference storyMenuScene;

    [Header("Onboarding")]
    [Tooltip("Opening chapters in order. New players play these automatically until all are completed.")]
    [SerializeField] private StoryData[] onboardingChapters = new StoryData[0];

    [Tooltip("Lock features (EX, Switch, Annihilator, menus) until the tutorial unlocks them. Keep off until the new tutorial chapters are in.")]
    [SerializeField] private bool featureLocks = false;

    public bool FeatureLocksEnabled => featureLocks;

    [Header("UI")]
    [SerializeField] private StoryToastUI toastUI;

    [Header("Named Speakers")]
    [Tooltip("Non-playable speakers (e.g. Fajar, the King of All Concepts). Lines with only a speaker name " +
             "matching one of these use its portrait (_0) and face icon (_1). Not part of the CharacterDatabase.")]
    [SerializeField] private CharacterData[] namedSpeakers = new CharacterData[0];

    [Tooltip("The player's avatar in battle (talks when the Annihilator manifests).")]
    [SerializeField] private CharacterData playerAvatar;

    public CharacterData PlayerAvatar => playerAvatar;

    /// <summary>The speaker for a line: its CharacterData, or a named speaker matched by name.</summary>
    public CharacterData ResolveSpeaker(CharacterData speaker, string speakerName)
    {
        if (speaker != null || string.IsNullOrWhiteSpace(speakerName))
            return speaker;

        // Story-only speakers first, then every playable character (tutorial guides name them).
        return FindByName(namedSpeakers, speakerName) ??
               FindByName(PlayerSystem.Instance != null && PlayerSystem.Instance.CharacterDatabase != null
                   ? PlayerSystem.Instance.CharacterDatabase.Characters : null, speakerName);
    }

    private static CharacterData FindByName(CharacterData[] list, string speakerName)
    {
        if (list == null)
            return null;

        foreach (CharacterData named in list)
        {
            if (named != null &&
                string.Equals(named.CharacterName, speakerName.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                return named;
            }
        }

        return null;
    }

    private bool battleInProgress;
    private bool completing;
    private string pendingToastScene;
    private StoryToastLine[] pendingSceneToasts;
    private StoryToastLine[] pendingGachaToasts;

    // Onboarding after-scene action (buy / pull / claim) and its follow-up dialogue.
    private StoryAfterAction pendingAfterAction;
    private StoryToastLine[] pendingActionToasts;
    private StoryData pendingFollowUp;
    private string pendingFollowUpScene;
    private bool followUpReady;
    private bool followUpLoading;

    /// <summary>The chapter whose follow-up dialogue the story scene is playing (null otherwise).</summary>
    public StoryData FollowUpStory { get; private set; }

    /// <summary>A story, or a chapter's follow-up dialogue, is running or about to.</summary>
    public bool IsBusy => CurrentStory != null || FollowUpStory != null || followUpLoading;

    public StoryData CurrentStory { get; private set; }
    public int SegmentIndex { get; private set; }
    public bool IsOnboardingRun { get; private set; }

    public StorySegment CurrentSegment =>
        CurrentStory != null && CurrentStory.HasSegments &&
        SegmentIndex >= 0 && SegmentIndex < CurrentStory.Segments.Length
            ? CurrentStory.Segments[SegmentIndex]
            : null;

    /// <summary>True while the gameplay scene is running a story battle.</summary>
    public bool IsInStoryBattle =>
        battleInProgress && CurrentSegment != null &&
        CurrentSegment.type == StorySegmentType.Battle;

    public StoryToastUI Toasts => toastUI;
    public IReadOnlyList<StoryData> OnboardingChapters => onboardingChapters;

    /// <summary>Raised when the next dialogue segment is ready while the story scene is open.</summary>
    public event Action OnDialogueSegmentReady;
    public event Action<StoryData> OnStoryCompleted;

    public override IEnumerator Initialize()
    {
        yield return null;
    }

    public override void PostInitialize()
    {
        if (GetComponent<MenuTutorial>() == null)
            gameObject.AddComponent<MenuTutorial>();

        if (SceneLoader.Instance != null)
            SceneLoader.Instance.OnSceneLoadCompleted += HandleSceneLoaded;

        if (GachaSystem.Instance != null)
            GachaSystem.Instance.OnPullCompleted += HandleGachaPull;

        if (ShopSystem.Instance != null)
            ShopSystem.Instance.OnItemPurchased += HandleShopPurchase;

        if (ObjectiveSystem.Instance != null)
            ObjectiveSystem.Instance.OnObjectiveClaimed += HandleObjectiveClaimed;
    }

    protected override void OnSingletonDestroyed()
    {
        if (SceneLoader.Instance != null)
            SceneLoader.Instance.OnSceneLoadCompleted -= HandleSceneLoaded;

        if (GachaSystem.Instance != null)
            GachaSystem.Instance.OnPullCompleted -= HandleGachaPull;

        if (ShopSystem.Instance != null)
            ShopSystem.Instance.OnItemPurchased -= HandleShopPurchase;

        if (ObjectiveSystem.Instance != null)
            ObjectiveSystem.Instance.OnObjectiveClaimed -= HandleObjectiveClaimed;
    }

    #region Onboarding

    public bool IsChapterCompleted(StoryData story)
    {
        PlayerSystem player = PlayerSystem.Instance;

        if (story == null || player == null || !player.IsPlayerDataLoaded)
            return false;

        if (player.IsLevelCompleted(story.StoryId))
            return true;

        // Players who finished the old onboarding (Prologue to Chapter 9, now
        // replaced) count the new tutorial chapters as done: no replaying the
        // tutorial and no second set of starter rewards.
        return IsOnboardingChapter(story) && FinishedLegacyOnboarding(player);
    }

    private bool IsOnboardingChapter(StoryData story)
    {
        if (onboardingChapters == null)
            return false;

        foreach (StoryData chapter in onboardingChapters)
        {
            if (chapter == story)
                return true;
        }

        return false;
    }

    private static bool FinishedLegacyOnboarding(PlayerSystem player) =>
        player.IsLevelCompleted("story_main_09") || player.IsLevelCompleted(StageSelectTutorial.TutorialId);

    /// <summary>First onboarding chapter the player hasn't completed, or null when onboarding is done.</summary>
    public StoryData NextOnboardingChapter
    {
        get
        {
            if (onboardingChapters == null)
                return null;

            foreach (StoryData chapter in onboardingChapters)
            {
                if (chapter != null && !IsChapterCompleted(chapter))
                    return chapter;
            }

            return null;
        }
    }

    public bool IsOnboardingComplete => NextOnboardingChapter == null;

    #endregion

    #region Flow

    public void StartStory(StoryData story, bool onboarding)
    {
        if (story == null)
        {
            Debug.LogWarning("[StorySystem] Cannot start a null story.");
            return;
        }

        CurrentStory = story;
        SegmentIndex = 0;
        IsOnboardingRun = onboarding;
        battleInProgress = false;
        completing = false;
        StorySession.Selected = story;

        ResetTime();

        Debug.Log($"[StorySystem] Starting '{story.StoryName}' (onboarding: {onboarding}).");

        EnterCurrentSegment();
    }

    /// <summary>Called by the story scene when the current dialogue segment has finished.</summary>
    public void CompleteDialogueSegment()
    {
        StorySegment segment = CurrentSegment;

        if (segment == null || segment.type != StorySegmentType.Dialogue)
        {
            // Legacy prefab stories (no segments) complete through here too.
            if (CurrentStory != null && !CurrentStory.HasSegments)
                CompleteCurrentStory();

            return;
        }

        SegmentIndex++;
        EnterCurrentSegment();
    }

    /// <summary>Called by the gameplay scene when a story battle ends (win or scripted loss).</summary>
    public void ReportBattleResult(bool won)
    {
        if (!battleInProgress)
            return;

        battleInProgress = false;

        if (LevelSystem.Instance != null)
            LevelSystem.Instance.ClearSession();

        ResetTime();

        Debug.Log($"[StorySystem] Battle {(won ? "won" : "lost")}; continuing '{CurrentStory?.StoryName}'.");

        SegmentIndex++;
        EnterCurrentSegment();
    }

    /// <summary>Leaves the current story without completing it.</summary>
    public void AbortStory()
    {
        if (CurrentStory != null)
            Debug.Log($"[StorySystem] Story '{CurrentStory.StoryName}' left before completion.");

        ClearCurrentStory();
    }

    private void ClearCurrentStory()
    {

        CurrentStory = null;
        SegmentIndex = 0;
        battleInProgress = false;
        completing = false;
        StorySession.Clear();
    }

    public bool IsStoryScene(string sceneName) =>
        storyScene != null && sceneName == storyScene.SceneName;

    private void EnterCurrentSegment()
    {
        if (CurrentStory == null)
            return;

        if (!CurrentStory.HasSegments)
        {
            // Legacy: the story prefab handles itself in the story scene.
            LoadScene(storyScene);
            return;
        }

        StorySegment segment = CurrentSegment;

        if (segment == null)
        {
            CompleteCurrentStory();
            return;
        }

        if (segment.type == StorySegmentType.Battle)
        {
            StartBattle(segment);
            return;
        }

        // Dialogue: continue in place when the story scene is already open.
        if (IsStoryScene(SceneManager.GetActiveScene().name) && OnDialogueSegmentReady != null)
            OnDialogueSegmentReady.Invoke();
        else
            LoadScene(storyScene);
    }

    private void StartBattle(StorySegment segment)
    {
        LevelSystem levelSystem = LevelSystem.Instance;

        if (segment.level == null || levelSystem == null ||
            !levelSystem.PrepareLevel(segment.level, segment.team))
        {
            Debug.LogError(
                $"[StorySystem] Battle segment {SegmentIndex} of '{CurrentStory.StoryName}' " +
                "could not start (missing level, team or LevelSystem). Skipping it.");

            SegmentIndex++;
            EnterCurrentSegment();
            return;
        }

        battleInProgress = true;
        LoadScene(gameplayScene);
    }

    private void CompleteCurrentStory()
    {
        if (completing || CurrentStory == null)
            return;

        completing = true;
        StartCoroutine(CompleteRoutine(CurrentStory));
    }

    private IEnumerator CompleteRoutine(StoryData story)
    {
        bool firstClear = !IsChapterCompleted(story);

        if (firstClear)
            GrantRewards(story);

        if (PlayerSystem.Instance != null && !string.IsNullOrWhiteSpace(story.StoryId))
            PlayerSystem.Instance.CompleteLevel(story.StoryId);

        OnStoryCompleted?.Invoke(story);

        // Let the player read the reward popup before moving on.
        yield return null;

        while (RewardSystem.Instance != null && RewardSystem.Instance.IsPopupOpen)
            yield return null;

        bool onboarding = IsOnboardingRun;
        completing = false;

        if (onboarding && story.AfterScene != null)
        {
            pendingToastScene = story.AfterScene.SceneName;
            pendingSceneToasts = story.AfterSceneToasts;

            if (story.AfterGachaPullToasts != null && story.AfterGachaPullToasts.Length > 0)
                pendingGachaToasts = story.AfterGachaPullToasts;

            pendingAfterAction = story.AfterAction;
            pendingActionToasts = story.AfterActionToasts;
            pendingFollowUp = story.HasFollowUp ? story : null;
            pendingFollowUpScene = story.AfterScene.SceneName;
            followUpReady = story.AfterAction == StoryAfterAction.None;

            ClearCurrentStory();
            LoadScene(story.AfterScene);
            yield break;
        }

        if (onboarding)
        {
            StoryData next = NextOnboardingChapter;

            if (next != null)
            {
                StartStory(next, true);
                yield break;
            }

            ClearCurrentStory();
            LoadScene(mainMenuScene);
            yield break;
        }

        // Replay from the story menu: offer the next chapter when it's unlocked.
        StoryData nextChapter = story.NextStory;

        if (nextChapter != null && StoryProgress.IsUnlocked(nextChapter, PlayerSystem.Instance))
        {
            bool? goNext = null;
            StoryEndPopupUI.Show(story, nextChapter, choice => goNext = choice);

            while (goNext == null)
                yield return null;

            if (goNext.Value)
            {
                StartStory(nextChapter, false);
                yield break;
            }
        }

        ClearCurrentStory();
        LoadScene(storyMenuScene != null ? storyMenuScene : mainMenuScene);
    }

    private static void GrantRewards(StoryData story)
    {
        GrantAndShow(BuildRewardRequests(story));
    }

    private static List<RewardGrantRequest> BuildRewardRequests(StoryData story)
    {
        List<RewardGrantRequest> requests = new();

        if (story.RewardEntries != null)
        {
            foreach (StoryRewardEntry entry in story.RewardEntries)
            {
                if (entry != null && entry.reward != null)
                    requests.Add(new RewardGrantRequest(entry.reward, Mathf.Max(1, entry.amount)));
            }
        }

        if (story.StoryRewards != null)
        {
            foreach (RewardData reward in story.StoryRewards)
            {
                if (reward != null)
                    requests.Add(new RewardGrantRequest(reward, 1));
            }
        }

        return requests;
    }

    /// <summary>Grants the rewards and shows them in one popup (now, or after the next scene load).</summary>
    private static void GrantAndShow(List<RewardGrantRequest> requests, Action<List<RewardData>, List<int>> showLater = null)
    {
        RewardSystem rewardSystem = RewardSystem.Instance;

        if (rewardSystem == null)
        {
            Debug.LogError("[StorySystem] RewardSystem is unavailable; story rewards not granted.");
            return;
        }

        if (requests == null || requests.Count == 0)
            return;

        List<RewardData> granted = new();
        List<int> amounts = new();

        foreach (RewardGrantResult result in rewardSystem.GrantRewards(requests))
        {
            if (result == null || !result.Success)
            {
                Debug.LogWarning($"[StorySystem] Story reward failed: {result?.Message}");
                continue;
            }

            granted.Add(result.Reward);
            amounts.Add(result.GrantedAmount);
        }

        if (granted.Count == 0)
            return;

        if (showLater != null)
            showLater(granted, amounts);
        else
            rewardSystem.ShowRewardPopup(granted, amounts);
    }

    #endregion

    #region Skip Tutorial

    private List<RewardData> pendingSkipRewards;
    private List<int> pendingSkipAmounts;

    /// <summary>Onboarding can be skipped right now (an onboarding chapter or its follow-up is playing).</summary>
    public bool CanSkipOnboarding =>
        !IsOnboardingComplete && !completing && !battleInProgress &&
        ((CurrentStory != null && IsOnboardingRun) || FollowUpStory != null);

    /// <summary>
    /// The player chose to skip the tutorial: every unfinished onboarding chapter
    /// (and the stage select tutorial) is marked done, their first-clear rewards
    /// are granted so the player keeps the starter characters and currency, and
    /// the game returns to the main menu, where the rewards are shown.
    /// </summary>
    public void SkipOnboarding()
    {
        PlayerSystem player = PlayerSystem.Instance;

        if (player == null || !player.IsPlayerDataLoaded || onboardingChapters == null)
            return;

        var totals = new Dictionary<RewardData, int>();
        var order = new List<RewardData>();
        var skipped = new List<StoryData>();

        foreach (StoryData chapter in onboardingChapters)
        {
            if (chapter == null || skipped.Contains(chapter) || IsChapterCompleted(chapter))
                continue;

            skipped.Add(chapter);

            foreach (RewardGrantRequest request in BuildRewardRequests(chapter))
            {
                if (!totals.ContainsKey(request.reward))
                {
                    totals[request.reward] = 0;
                    order.Add(request.reward);
                }

                totals[request.reward] += request.amount;
            }
        }

        var requests = new List<RewardGrantRequest>();
        foreach (RewardData reward in order)
            requests.Add(new RewardGrantRequest(reward, totals[reward]));

        GrantAndShow(requests, (granted, amounts) =>
        {
            pendingSkipRewards = granted;
            pendingSkipAmounts = amounts;
        });

        foreach (StoryData chapter in skipped)
        {
            if (!string.IsNullOrWhiteSpace(chapter.StoryId))
                player.CompleteLevel(chapter.StoryId);

            OnStoryCompleted?.Invoke(chapter);
        }

        if (!player.IsLevelCompleted(StageSelectTutorial.TutorialId))
            player.CompleteLevel(StageSelectTutorial.TutorialId);

        FeatureLocks.UnlockAll();
        MenuTutorial.MarkAllDone();

        // Drop everything the onboarding run was waiting for.
        ClearCurrentStory();
        ClearAfterAction();
        IsOnboardingRun = false;
        FollowUpStory = null;
        followUpLoading = false;
        pendingToastScene = null;
        pendingSceneToasts = null;
        pendingGachaToasts = null;

        if (toastUI != null)
            toastUI.HideAll();

        if (LevelSystem.Instance != null)
            LevelSystem.Instance.ClearSession();

        ResetTime();

        Debug.Log($"[StorySystem] Tutorial skipped: {skipped.Count} chapter(s) completed, {requests.Count} reward(s) granted.");
        LoadScene(mainMenuScene);
    }

    private void ShowPendingSkipRewards()
    {
        if (pendingSkipRewards == null)
            return;

        List<RewardData> rewards = pendingSkipRewards;
        List<int> amounts = pendingSkipAmounts;
        pendingSkipRewards = null;
        pendingSkipAmounts = null;

        if (RewardSystem.Instance != null)
            RewardSystem.Instance.ShowRewardPopup(rewards, amounts);
    }

    #endregion

    #region Flow Events

    private void HandleSceneLoaded(string sceneName)
    {
        if (pendingSkipRewards != null && mainMenuScene != null && sceneName == mainMenuScene.SceneName)
            ShowPendingSkipRewards();

        if (followUpLoading && IsStoryScene(sceneName))
            followUpLoading = false;

        // Left the onboarding after-scene: play its follow-up dialogue if
        // the player did what the chapter asked (bought / pulled / claimed).
        if (pendingFollowUpScene != null && sceneName != pendingFollowUpScene && !IsStoryScene(sceneName))
        {
            StoryData followUp = followUpReady ? pendingFollowUp : null;
            ClearAfterAction();

            if (followUp != null)
            {
                StartFollowUp(followUp);
                return;
            }
        }

        // Leaving a story battle any other way (pause menu, game over exit) abandons the story.
        if (battleInProgress && (gameplayScene == null || sceneName != gameplayScene.SceneName))
            AbortStory();
        else if (CurrentStory != null && !battleInProgress && !completing && !IsStoryScene(sceneName))
            AbortStory();

        if (!string.IsNullOrEmpty(pendingToastScene) && sceneName == pendingToastScene)
        {
            StoryToastLine[] toasts = pendingSceneToasts;
            pendingToastScene = null;
            pendingSceneToasts = null;

            if (toastUI != null && toasts != null)
                toastUI.PlaySequence(toasts);
        }
    }

    private void HandleShopPurchase(ShopItemEntry entry) => HandleAfterAction(StoryAfterAction.ShopPurchase);

    private void HandleObjectiveClaimed() => HandleAfterAction(StoryAfterAction.ObjectiveClaim);

    private void HandleAfterAction(StoryAfterAction action)
    {
        if (action == StoryAfterAction.None || pendingAfterAction != action)
            return;

        pendingAfterAction = StoryAfterAction.None;
        followUpReady = true;

        StoryToastLine[] toasts = pendingActionToasts;
        pendingActionToasts = null;

        if (toastUI != null && toasts != null && toasts.Length > 0)
        {
            // The how-to tips are done with once the player has acted.
            toastUI.HideAll();
            toastUI.PlaySequence(toasts);
        }
    }

    private void ClearAfterAction()
    {
        pendingAfterAction = StoryAfterAction.None;
        pendingActionToasts = null;
        pendingFollowUp = null;
        pendingFollowUpScene = null;
        followUpReady = false;
    }

    private void StartFollowUp(StoryData story)
    {
        FollowUpStory = story;
        followUpLoading = true;
        StorySession.Selected = story;
        ResetTime();

        Debug.Log($"[StorySystem] Playing the follow-up of '{story.StoryName}'.");
        LoadScene(storyScene);
    }

    /// <summary>Called by the story scene when a follow-up dialogue has finished.</summary>
    public void CompleteFollowUp()
    {
        FollowUpStory = null;
        followUpLoading = false;
        StorySession.Clear();

        StoryData next = NextOnboardingChapter;

        if (next != null)
        {
            StartStory(next, true);
            return;
        }

        LoadScene(mainMenuScene);
    }

    private void HandleGachaPull(GachaData gacha, GachaPullResult[] results)
    {
        HandleAfterAction(StoryAfterAction.GachaPull);

        if (pendingGachaToasts == null)
            return;

        StoryToastLine[] toasts = pendingGachaToasts;
        pendingGachaToasts = null;

        if (toastUI != null)
            toastUI.PlaySequence(toasts);
    }

    private static void LoadScene(SceneReference scene)
    {
        if (scene == null)
        {
            Debug.LogError("[StorySystem] A scene reference is missing.");
            return;
        }

        SceneSystem.Load(scene);
    }

    private static void ResetTime()
    {
        Time.timeScale = 1f;

        if (PauseSystem.Instance != null)
            Pause.ForceResume();
    }

    #endregion
}
