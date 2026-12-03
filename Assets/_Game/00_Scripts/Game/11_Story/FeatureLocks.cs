using UnityEngine;

/// <summary>Features the tutorial hands out one by one.</summary>
public enum GameFeature
{
    ExSkill,
    Switch,
    Annihilator,
    Combat,
    Units,
    Gacha,
    Shop,
    Objectives,
    Bundle,
    Story
}

/// <summary>
/// Which features the player may use yet. A feature stays locked until the
/// tutorial unlocks it, or the tutorial is finished or skipped. Unlocks live in
/// PlayerSystem's completed set ("unlock_gacha", ...), so they save and sync to
/// the cloud with the rest of the progress.
///
/// Off unless StorySystem's Feature Locks switch is on, so players on the
/// current onboarding are never locked out.
/// </summary>
public static class FeatureLocks
{
    public const string TutorialDoneId = "tutorial_done";

    // Players who finished the old onboarding keep everything.
    private static readonly string[] LegacyDoneIds = { "story_main_09", "tutorial_stage_select" };

    public static bool Enabled => StorySystem.Instance != null && StorySystem.Instance.FeatureLocksEnabled;

    public static string IdFor(GameFeature feature) => "unlock_" + feature.ToString().ToLowerInvariant();

    public static bool IsUnlocked(GameFeature feature)
    {
        if (!Enabled)
            return true;

        PlayerSystem player = PlayerSystem.Instance;

        if (player == null || !player.IsPlayerDataLoaded)
            return true;

        if (player.IsLevelCompleted(TutorialDoneId))
            return true;

        foreach (string id in LegacyDoneIds)
        {
            if (player.IsLevelCompleted(id))
                return true;
        }

        return player.IsLevelCompleted(IdFor(feature));
    }

    public static void Unlock(GameFeature feature)
    {
        PlayerSystem player = PlayerSystem.Instance;

        if (player != null && player.IsPlayerDataLoaded && !player.IsLevelCompleted(IdFor(feature)))
            player.CompleteLevel(IdFor(feature));
    }

    /// <summary>The tutorial is over (finished or skipped): everything opens.</summary>
    public static void UnlockAll()
    {
        PlayerSystem player = PlayerSystem.Instance;

        if (player != null && player.IsPlayerDataLoaded && !player.IsLevelCompleted(TutorialDoneId))
            player.CompleteLevel(TutorialDoneId);
    }

    /// <summary>Tells the player a feature isn't open yet. Returns true when it is locked.</summary>
    public static bool BlockIfLocked(GameFeature feature)
    {
        if (IsUnlocked(feature))
            return false;

        StorySystem.Instance?.Toasts?.Interrupt(new StoryToastLine
        {
            speakerName = "Noz",
            text = "Not yet, Your Majesty. I will show you that soon.",
            duration = 2.5f
        });

        return true;
    }
}
