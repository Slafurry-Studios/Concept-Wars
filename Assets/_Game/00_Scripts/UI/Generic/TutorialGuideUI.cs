using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Slafurry.Systems.Pause;

/// <summary>One tutorial step: what to point at and what to say.</summary>
public class GuideStep
{
    /// <summary>Saved once seen ("guide_" + Id), so a guide never repeats. Empty = always show.</summary>
    public string Id;
    /// <summary>The UI element the player must press. It stays visible and clickable through the dark overlay.</summary>
    public RectTransform Target;
    public string Speaker;
    public string Message;
    /// <summary>Keyboard alternative, shown as a hint and accepted as the action (e.g. Key.K).</summary>
    public Key? Key;
    /// <summary>Pause the game while the guide is up (battle guides).</summary>
    public bool PauseGame = true;
    /// <summary>Optional: the step ends when this returns true instead of on a tap of the target.</summary>
    public Func<bool> DoneWhen;
    /// <summary>Just point and explain: any tap or click (or Space/Enter) ends the step. The target isn't pressed.</summary>
    public bool TapToContinue;
}

/// <summary>
/// Tutorial guide overlay: darkens the screen except a hole around the target,
/// makes the target blink, and shows a short instruction with the keyboard
/// hint. Only the target can be pressed. With PauseGame the game is paused
/// until the player does the action.
///
/// Usage, from a coroutine: <c>yield return TutorialGuideUI.Run(step);</c>
/// </summary>
public class TutorialGuideUI : MonoBehaviour
{
    public const string PauseKey = "TutorialGuide";

    private static TutorialGuideUI current;

    public static bool IsShowing => current != null;

    private GuideStep step;
    private Canvas canvas;
    private RectTransform root;
    private RectTransform[] shades;
    private RectTransform frame;
    private Image frameImage;
    private RectTransform panel;
    private bool done;
    private Button targetButton;
    private float shownAt;
    private bool hadTarget;
    private float targetGoneFor;

    /// <summary>Saves a guide as seen without showing it (the player already did the action).</summary>
    public static void MarkSeen(string id)
    {
        PlayerSystem player = PlayerSystem.Instance;
        if (!string.IsNullOrEmpty(id) && player != null && player.IsPlayerDataLoaded && !player.IsLevelCompleted("guide_" + id))
            player.CompleteLevel("guide_" + id);
    }

    public static bool HasSeen(string id)
    {
        PlayerSystem player = PlayerSystem.Instance;
        return !string.IsNullOrEmpty(id) && player != null && player.IsPlayerDataLoaded && player.IsLevelCompleted("guide_" + id);
    }

    /// <summary>Shows the step and waits until the player does it. Skips a step already seen.</summary>
    public static IEnumerator Run(GuideStep step)
    {
        if (step == null || HasSeen(step.Id))
            yield break;

        while (current != null)
            yield return null;

        GameObject go = RuntimeUIKit.NewOverlayCanvas("TutorialGuide", 450);
        var ui = go.AddComponent<TutorialGuideUI>();
        ui.Begin(step);
        current = ui;

        while (ui != null && !ui.done)
            yield return null;
    }

    private void Begin(GuideStep guide)
    {
        step = guide;

        // Nothing to press and nothing to wait for: never leave the player stuck behind it.
        if (step.Target == null && step.DoneWhen == null && !step.Key.HasValue)
            step.TapToContinue = true;

        canvas = GetComponent<Canvas>();
        root = (RectTransform)transform;

        // Four dark panels around the hole; they take every tap outside the target.
        shades = new RectTransform[4];
        for (int i = 0; i < 4; i++)
        {
            Image shade = RuntimeUIKit.NewImage("Shade" + i, transform, new Color(0f, 0f, 0f, 0.72f), null);
            shade.raycastTarget = true;
            shades[i] = shade.rectTransform;
            shades[i].anchorMin = shades[i].anchorMax = shades[i].pivot = Vector2.zero;
        }

        // No target (e.g. "move around"): keep the game visible and playable, show only the message.
        if (step.Target == null)
        {
            foreach (RectTransform shade in shades)
            {
                Image image = shade.GetComponent<Image>();
                image.color = Color.clear;
                image.raycastTarget = false;
            }
        }

        Sprite frameSprite = RuntimeUIKit.FindFrameSprite();
        frameImage = RuntimeUIKit.NewImage("Blink", transform, RuntimeUIKit.Cyan, frameSprite, 2f);
        frameImage.raycastTarget = false;
        frameImage.fillCenter = false;
        frame = frameImage.rectTransform;
        frame.anchorMin = frame.anchorMax = Vector2.zero;
        frame.pivot = new Vector2(0.5f, 0.5f);

        BuildPanel(frameSprite);

        // A guide unlocks its feature just before it shows: open the button now, not on the lock's next check.
        if (step.Target != null && step.Target.TryGetComponent(out FeatureLockButton featureLock))
            featureLock.Refresh();

        shownAt = Time.unscaledTime;

        // Pressing the target always ends the step (DoneWhen can end it earlier).
        // Tap-to-continue steps only explain: pressing the target isn't the action.
        if (step.Target != null && !step.TapToContinue)
        {
            targetButton = step.Target.GetComponentInParent<Button>();
            if (targetButton != null)
                targetButton.onClick.AddListener(Finish);
        }

        hadTarget = step.Target != null;

        if (step.PauseGame)
            Pause.On(PauseKey);

        Layout();
    }

    private void BuildPanel(Sprite frameSprite)
    {
        string key = step.Key.HasValue ? $"\n<color=#FFD447>Press [{KeyLabel(step.Key.Value)}]</color>"
            : step.TapToContinue ? "\n<color=#FFD447>Tap to continue</color>" : string.Empty;

        // Same look as the speaker toasts: framed panel, portrait, name, line.
        StoryToastUI toasts = StorySystem.Instance != null ? StorySystem.Instance.Toasts : null;
        panel = toasts != null
            ? toasts.CreatePanelCopy(transform, new StoryToastLine { speakerName = step.Speaker, text = step.Message + key })
            : null;

        if (panel != null)
        {
            panel.anchorMin = panel.anchorMax = Vector2.zero;
            panel.pivot = new Vector2(0.5f, 0f);
            return;
        }

        TMP_FontAsset font = RuntimeUIKit.FindFont();
        Image bg = RuntimeUIKit.NewImage("Panel", transform, new Color(0.03f, 0.09f, 0.14f, 0.97f), frameSprite, 2f);
        bg.raycastTarget = false;
        panel = bg.rectTransform;
        panel.anchorMin = panel.anchorMax = Vector2.zero;
        panel.pivot = new Vector2(0.5f, 0f);
        panel.sizeDelta = new Vector2(560f, 120f);

        string speaker = string.IsNullOrWhiteSpace(step.Speaker) ? string.Empty : $"<color=#19F0FF>{step.Speaker}</color>\n";
        TMP_Text text = RuntimeUIKit.NewText("Message", panel, font, speaker + step.Message + key, 20f, Color.white,
            Vector2.zero, panel.sizeDelta - new Vector2(32f, 20f));
        text.alignment = TextAlignmentOptions.Center;
    }

    private static string KeyLabel(Key key) => key switch
    {
        UnityEngine.InputSystem.Key.Digit1 => "1",
        UnityEngine.InputSystem.Key.Digit2 => "2",
        UnityEngine.InputSystem.Key.Digit3 => "3",
        _ => key.ToString()
    };

    private void Update()
    {
        if (done)
            return;

        Layout();

        // Blink: at most about one flash a second.
        float t = (Mathf.Sin(Time.unscaledTime * Mathf.PI * 2.4f) + 1f) * 0.5f;
        Color c = RuntimeUIKit.Cyan;
        c.a = Mathf.Lerp(0.25f, 1f, t);
        frameImage.color = c;

        if (step.Key.HasValue && Keyboard.current != null && Keyboard.current[step.Key.Value].wasPressedThisFrame)
        {
            // The key does what the target does. Resume first: the action runs on game time.
            Pause.Off(PauseKey);
            if (targetButton != null)
                targetButton.onClick.Invoke();
            else
                Finish();
            return;
        }

        if (step.DoneWhen != null && step.DoneWhen())
            Finish();

        // The thing it points at went away (the player got there first): the step is moot.
        if (hadTarget)
        {
            bool gone = step.Target == null || !step.Target.gameObject.activeInHierarchy;
            targetGoneFor = gone ? targetGoneFor + Time.unscaledDeltaTime : 0f;

            if (targetGoneFor > 0.3f)
                Finish();
        }

        // A short grace period so the tap that opened the screen doesn't skip the explanation.
        if (step.TapToContinue && Time.unscaledTime - shownAt > 0.6f && TappedThisFrame())
            Finish();
    }

    private static bool TappedThisFrame() =>
        (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
        (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) ||
        (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame));

    private void Layout()
    {
        Vector2 size = root.rect.size;
        Rect hole = TargetRect(size);

        // left, right, below, above the hole
        Place(shades[0], new Rect(0f, 0f, hole.xMin, size.y));
        Place(shades[1], new Rect(hole.xMax, 0f, size.x - hole.xMax, size.y));
        Place(shades[2], new Rect(hole.xMin, 0f, hole.width, hole.yMin));
        Place(shades[3], new Rect(hole.xMin, hole.yMax, hole.width, size.y - hole.yMax));

        frame.anchoredPosition = hole.center;
        frame.sizeDelta = hole.size + new Vector2(12f, 12f);
        frame.gameObject.SetActive(hole.width > 0f);

        // Message above the hole, or below it when there is no room.
        bool above = hole.yMax + panel.sizeDelta.y + 24f < size.y;
        float x = Mathf.Clamp(hole.center.x, panel.sizeDelta.x * 0.5f + 8f, size.x - panel.sizeDelta.x * 0.5f - 8f);
        if (hole.width <= 0f)
            panel.anchoredPosition = new Vector2(size.x * 0.5f, size.y * 0.5f);
        else if (above)
            panel.anchoredPosition = new Vector2(x, hole.yMax + 16f);
        else
            panel.anchoredPosition = new Vector2(x, hole.yMin - 16f - panel.sizeDelta.y);
    }

    // The target's screen rectangle in this overlay's units, padded a little.
    private Rect TargetRect(Vector2 size)
    {
        if (step.Target == null || !step.Target.gameObject.activeInHierarchy)
            return new Rect(size.x * 0.5f, size.y * 0.5f, 0f, 0f);

        Canvas targetCanvas = step.Target.GetComponentInParent<Canvas>();
        Camera cam = targetCanvas != null && targetCanvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? targetCanvas.rootCanvas.worldCamera : null;

        var corners = new Vector3[4];
        step.Target.GetWorldCorners(corners);
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);

        foreach (Vector3 corner in corners)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, corner);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
            local += size * 0.5f; // rect origin is the centre; shades are anchored bottom-left
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }

        const float pad = 8f;
        min = Vector2.Max(Vector2.zero, min - Vector2.one * pad);
        max = Vector2.Min(size, max + Vector2.one * pad);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static void Place(RectTransform rect, Rect r)
    {
        rect.anchoredPosition = r.position;
        rect.sizeDelta = new Vector2(Mathf.Max(0f, r.width), Mathf.Max(0f, r.height));
    }

    private void Finish()
    {
        if (done)
            return;

        done = true;

        if (!string.IsNullOrEmpty(step.Id))
        {
            PlayerSystem player = PlayerSystem.Instance;
            if (player != null && player.IsPlayerDataLoaded && !player.IsLevelCompleted("guide_" + step.Id))
                player.CompleteLevel("guide_" + step.Id);
        }

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (targetButton != null)
            targetButton.onClick.RemoveListener(Finish);

        if (step != null && step.PauseGame)
            Pause.Off(PauseKey);

        if (current == this)
            current = null;

        done = true;
    }
}
