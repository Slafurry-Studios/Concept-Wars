using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Slafurry.Systems.Scene;

/// <summary>
/// The menu part of the tutorial, after the tutorial chapters: walks the player
/// through one Gacha pull, one Shop purchase and one Objective claim, then to
/// COMBAT. Each step opens its feature and points at the button to press with a
/// <see cref="TutorialGuideUI"/>. Progress is saved as "menu_*_done" flags; the
/// end of the walk unlocks everything (<see cref="FeatureLocks.UnlockAll"/>).
///
/// After the first main stage is cleared, Bokusu walks the player through
/// upgrading a unit and finding the inventory on the profile screen
/// ("menu_upgrade_done", "menu_inventory_done").
///
/// Runs only with feature locks on. Lives on the StorySystem object.
/// </summary>
public class MenuTutorial : MonoBehaviour
{
    private const string GachaDone = "menu_gacha_done";
    private const string ShopDone = "menu_shop_done";
    private const string ObjectivesDone = "menu_objectives_done";
    private const string UpgradeDone = "menu_upgrade_done";
    private const string InventoryDone = "menu_inventory_done";
    private const string BokusuName = "Bokusu";

    private Coroutine running;

    private void Start()
    {
        if (SceneLoader.Instance != null)
            SceneLoader.Instance.OnSceneLoadCompleted += OnSceneLoaded;

        if (GachaSystem.Instance != null)
            GachaSystem.Instance.OnPullCompleted += (_, _) => MarkIfActive(GachaDone);

        if (ShopSystem.Instance != null)
            ShopSystem.Instance.OnItemPurchased += _ => MarkIfActive(ShopDone);

        if (ObjectiveSystem.Instance != null)
            ObjectiveSystem.Instance.OnObjectiveClaimed += () => MarkIfActive(ObjectivesDone);
    }

    private void OnDestroy()
    {
        if (SceneLoader.Instance != null)
            SceneLoader.Instance.OnSceneLoadCompleted -= OnSceneLoaded;
    }

    private static PlayerSystem Player => PlayerSystem.Instance;

    private static bool Flag(string id) => Player != null && Player.IsPlayerDataLoaded && Player.IsLevelCompleted(id);

    private static void Mark(string id)
    {
        if (Player != null && Player.IsPlayerDataLoaded && !Player.IsLevelCompleted(id))
            Player.CompleteLevel(id);
    }

    private static bool Active =>
        FeatureLocks.Enabled &&
        StorySystem.Instance != null && !StorySystem.Instance.IsBusy && StorySystem.Instance.IsOnboardingComplete &&
        !Flag(FeatureLocks.TutorialDoneId);

    // The second part: after the first main stage clear, upgrade and inventory.
    private static bool AfterCombatActive =>
        FeatureLocks.Enabled &&
        StorySystem.Instance != null && !StorySystem.Instance.IsBusy &&
        Flag(FeatureLocks.TutorialDoneId) && Player.ClearedStageCount > 0 &&
        !(Flag(UpgradeDone) && Flag(InventoryDone));

    /// <summary>Skip Tutorial skips these lessons too.</summary>
    public static void MarkAllDone()
    {
        foreach (string id in new[] { GachaDone, ShopDone, ObjectivesDone, UpgradeDone, InventoryDone })
            Mark(id);
    }

    private static void MarkIfActive(string id)
    {
        if (Active)
            Mark(id);
    }

    private void OnSceneLoaded(string sceneName)
    {
        if (running != null)
            StopCoroutine(running);

        running = StartCoroutine(Run(sceneName));
    }

    private IEnumerator Run(string scene)
    {
        // Let the scene's UI build and any reward popup from the last chapter show first.
        yield return new WaitForSecondsRealtime(0.6f);
        yield return WaitForPopups();

        if (Active)
        {
            if (scene.Contains("MainMenu"))
                yield return MainMenu();
            else if (scene.Contains("Gacha") && !Flag(GachaDone))
                yield return Gacha();
            else if (scene.Contains("Shop") && !Flag(ShopDone))
                yield return Shop();
            else if (scene.Contains("Objective") && !Flag(ObjectivesDone))
                yield return Objectives();
        }
        else if (AfterCombatActive)
        {
            if (scene.Contains("StageSelect"))
                yield return Guide(BokusuName, "...Nice work. Before the next fight, let's make your team stronger. Back to the menu.", Button("03_BackToMainBtn"));
            else if (scene.Contains("MainMenu") && !Flag(UpgradeDone))
                yield return Guide(BokusuName, "Units. Everyone who fights for you is kept in here.", Button("UnitBtn"));
            else if (scene.Contains("MainMenu"))
                yield return Guide(BokusuName, "One more thing. Open your profile.", Button("03_Player"));
            else if (scene.Contains("Character") && !Flag(UpgradeDone))
                yield return Upgrade();
            else if (scene.Contains("Profile") && Flag(UpgradeDone) && !Flag(InventoryDone))
                yield return Inventory();
        }

        running = null;
    }

    private IEnumerator MainMenu()
    {
        if (!Flag(GachaDone))
        {
            FeatureLocks.Unlock(GameFeature.Gacha);
            yield return Guide("Cashino", "THE GACHA!!! NEW FRIENDS!!! NEW TEAMMATES!!! PULL 10 TIMES, IT'S ON ME!!!", Button("GachaBtn"));
        }
        else if (!Flag(ShopDone))
        {
            FeatureLocks.Unlock(GameFeature.Shop);
            yield return Guide("Trady", "Some Coins and samples on the house. Go try buying something!", Button("ShopBtn"));
        }
        else if (!Flag(ObjectivesDone))
        {
            FeatureLocks.Unlock(GameFeature.Objectives);
            yield return Guide("Noz", "Your daily assignments, Your Majesty.", Button("ObjectiveBtn"));
        }
        else
        {
            FeatureLocks.UnlockAll();
            yield return Guide("Ei-Pi", "READY FOR REAL FIGHTS??? HIT COMBAT!!!", Button("01_StartBtn"));
        }
    }

    private IEnumerator Gacha()
    {
        // Each step also ends if the player already got ahead of it.
        yield return Guide("Cashino", "Pull 10 times!!!", Button("Gacha10xBtn"), () => Button("ConfirmBtn") != null || Flag(GachaDone));
        yield return WaitFor(() => Button("ConfirmBtn") != null, 3f);
        yield return Guide("Cashino", "CONFIRM IT!!! DON'T BE SHY!!!", Button("ConfirmBtn"), () => Flag(GachaDone));
        yield return WaitFor(() => Flag(GachaDone), 30f);
        yield return WaitForPopups();

        StorySystem.Instance?.Toasts?.Show(new StoryToastLine
        {
            speakerName = "Cashino",
            text = "DUPLICATES TURN INTO ENGRAMS!!! NOTHING IS WASTED!!!",
            duration = 4f
        });

        yield return GuideBack();
    }

    private IEnumerator Shop()
    {
        yield return Guide("Trady", "Coin items are on this tab.", Button("Shop_2"), () => ConfirmBuyButton() != null || Flag(ShopDone));
        yield return new WaitForSecondsRealtime(0.3f);
        if (!Flag(ShopDone) && ConfirmBuyButton() == null)
            yield return Guide("Trady", "Pick something to buy.", FirstBuyButton(), () => ConfirmBuyButton() != null || Flag(ShopDone));
        yield return WaitFor(() => ConfirmBuyButton() != null, 3f);
        yield return Guide("Trady", "Confirm the purchase.", ConfirmBuyButton(), () => Flag(ShopDone));
        yield return WaitFor(() => Flag(ShopDone), 30f);
        yield return WaitForPopups();
        yield return GuideBack();
    }

    private IEnumerator Objectives()
    {
        RectTransform claim = null;
        yield return WaitFor(() => (claim = Button("ClaimBtn", interactableOnly: true)) != null, 2f);

        // Nothing to claim (already claimed today): the lesson is moot, move on.
        if (claim == null)
        {
            Mark(ObjectivesDone);
            yield return GuideBack();
            yield break;
        }

        yield return Guide("Noz", "Completing an objective does not transfer its reward to you. You must claim it yourself.", claim, () => Flag(ObjectivesDone));
        yield return WaitFor(() => Flag(ObjectivesDone), 30f);
        yield return WaitForPopups();
        yield return GuideBack();
    }

    private IEnumerator Upgrade()
    {
        yield return WaitFor(() => FindFirstObjectByType<CharacterListItemUI>() != null, 3f);

        // The first unit that can level up right now.
        CharacterData pick = null;
        foreach (CharacterData character in Player.CharacterOwned)
        {
            if (character != null && Player.CanUpgradeCharacter(character))
            {
                pick = character;
                break;
            }
        }

        if (pick == null)
        {
            Mark(UpgradeDone);
            yield return Say(BokusuName, "Upgrades cost Coins, Dust and the unit's own Engram. You're short right now. Come back when you have them.");
            yield return GuideBack(BokusuName);
            yield break;
        }

        int startLevel = Player.GetCharacterLevel(pick.CharacterId);
        bool Upgraded() => Player.GetCharacterLevel(pick.CharacterId) > startLevel;

        bool DetailsOpen() => Button("UpgradeBtn") != null || Upgraded();
        yield return Guide(BokusuName, $"Let's start with {pick.CharacterName}. Open the card.", ListItemButton(pick), DetailsOpen);
        yield return WaitFor(() => Button("UpgradeBtn", interactableOnly: true) != null || Upgraded(), 3f);
        // Said as a toast at the top: a guide panel would sit right over the cost it talks about.
        yield return Say(BokusuName, "A level costs Coins, Dust and this unit's own Engram. The stats show what you'll get.");
        yield return Guide(BokusuName, "Press Upgrade.", Button("UpgradeBtn", interactableOnly: true), Upgraded);
        yield return WaitFor(Upgraded, 30f);

        if (Upgraded())
            Mark(UpgradeDone);

        yield return Say(BokusuName, "Higher level, higher stats. Put your materials into whoever you use most.");
        yield return GuideBack(BokusuName);
    }

    private IEnumerator Inventory()
    {
        InventoryUI inventory = null;
        yield return WaitFor(() => (inventory = FindFirstObjectByType<InventoryUI>()) != null, 2f);

        if (inventory != null)
        {
            yield return Guide(BokusuName, "Everything you collect ends up in here. Dust, Engrams, materials. I'm a box. I would know.",
                (RectTransform)inventory.transform, tap: true);
        }

        Mark(InventoryDone);
        yield return Say(BokusuName, "That's everything. Keep it tidy.");
        yield return GuideBack(BokusuName);
    }

    private static IEnumerator Say(string speaker, string text)
    {
        StoryToastUI toasts = StorySystem.Instance != null ? StorySystem.Instance.Toasts : null;

        if (toasts == null)
            yield break;

        toasts.Show(new StoryToastLine { speakerName = speaker, text = text, duration = Mathf.Clamp(1.5f + text.Length * 0.05f, 2.5f, 6f) });

        while (toasts.IsBusy)
            yield return null;
    }

    private static RectTransform ListItemButton(CharacterData character)
    {
        var nameField = typeof(CharacterListItemUI).GetField("nameText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var buttonField = typeof(CharacterListItemUI).GetField("detailsButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        foreach (CharacterListItemUI item in FindObjectsByType<CharacterListItemUI>(FindObjectsSortMode.InstanceID))
        {
            if (item.isActiveAndEnabled && nameField?.GetValue(item) is TMPro.TMP_Text name && name.text == character.CharacterName &&
                buttonField?.GetValue(item) is Button b)
            {
                return (RectTransform)b.transform;
            }
        }

        return null;
    }

    private IEnumerator GuideBack(string speaker = null)
    {
        RectTransform back = null;

        foreach (Button b in FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (b.isActiveAndEnabled && b.name.Contains("BackToMain"))
                back = (RectTransform)b.transform;
        }

        yield return Guide(speaker, "Head back to the main menu.", back);
    }

    // ---- helpers ------------------------------------------------------------------

    private static IEnumerator Guide(string speaker, string message, RectTransform target, Func<bool> doneWhen = null, bool tap = false)
    {
        if (target == null)
            yield break;

        yield return TutorialGuideUI.Run(new GuideStep
        {
            Speaker = speaker,
            Message = message,
            Target = target,
            PauseGame = false,
            DoneWhen = doneWhen,
            TapToContinue = tap
        });
    }

    private static IEnumerator WaitFor(Func<bool> condition, float timeout)
    {
        for (float t = 0f; t < timeout && !condition(); t += Time.unscaledDeltaTime)
            yield return null;
    }

    // Reward popups and the gacha reveal must be gone before the next pointer.
    private static IEnumerator WaitForPopups()
    {
        while ((RewardSystem.Instance != null && RewardSystem.Instance.IsPopupOpen) ||
               Button("OKbtn") != null || Button("SkipBtn") != null)
        {
            yield return null;
        }
    }

    private static RectTransform Button(string name, bool interactableOnly = false)
    {
        foreach (Button b in FindObjectsByType<Button>(FindObjectsSortMode.InstanceID))
        {
            if (b.name == name && b.isActiveAndEnabled && (!interactableOnly || b.interactable))
                return (RectTransform)b.transform;
        }

        return null;
    }

    // The top-left buy button that is actually on screen (the list scrolls: the
    // first item in memory can sit far below the visible area).
    private static RectTransform FirstBuyButton()
    {
        var field = typeof(ShopItemUI).GetField("buyButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        RectTransform best = null;
        Vector2 bestPos = default;
        var corners = new Vector3[4];
        var screen = new Rect(0f, 0f, Screen.width, Screen.height);

        foreach (ShopItemUI item in FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None))
        {
            if (!item.isActiveAndEnabled || !(field?.GetValue(item) is Button b) || !b.isActiveAndEnabled || !b.interactable)
                continue;

            var rect = (RectTransform)b.transform;
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            rect.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);

            if (!screen.Contains(min) || !screen.Contains(max))
                continue;

            // Highest row first, then leftmost.
            if (best == null || max.y > bestPos.y + 1f || (Mathf.Abs(max.y - bestPos.y) <= 1f && min.x < bestPos.x))
            {
                best = rect;
                bestPos = new Vector2(min.x, max.y);
            }
        }

        return best;
    }

    private static RectTransform ConfirmBuyButton()
    {
        var popup = FindFirstObjectByType<BuyConfirmationPopupUI>();
        var field = typeof(BuyConfirmationPopupUI).GetField("confirmButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        return popup != null && field?.GetValue(popup) is Button b && b.isActiveAndEnabled
            ? (RectTransform)b.transform
            : null;
    }
}
