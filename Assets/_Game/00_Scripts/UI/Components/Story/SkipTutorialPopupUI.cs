using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Skip tutorial?" confirmation for the story dialogue's Skip Tutorial button.
/// Built at runtime with the project's 9-slice frame.
/// </summary>
public class SkipTutorialPopupUI : MonoBehaviour
{
    private static SkipTutorialPopupUI current;

    private Action<bool> onChoice;
    private bool done;

    public static bool IsOpen => current != null;

    /// <param name="onChoice">true = skip the tutorial, false = keep playing.</param>
    public static SkipTutorialPopupUI Show(Action<bool> onChoice)
    {
        if (current != null)
            return current;

        GameObject root = RuntimeUIKit.NewOverlayCanvas("SkipTutorialPopup", 330);
        var ui = root.AddComponent<SkipTutorialPopupUI>();
        ui.onChoice = onChoice;
        ui.Build();
        current = ui;
        return ui;
    }

    private void Build()
    {
        var font = RuntimeUIKit.FindFont();
        Sprite frame = RuntimeUIKit.FindFrameSprite();

        var dim = RuntimeUIKit.NewImage("Dim", transform, RuntimeUIKit.Dim, null);
        RuntimeUIKit.Stretch(dim.rectTransform);

        RectTransform panel = RuntimeUIKit.NewImage("Panel", transform, Color.white, frame).rectTransform;
        panel.sizeDelta = new Vector2(680f, 360f);

        RuntimeUIKit.NewText("Title", panel, font, "SKIP TUTORIAL?", 34f, RuntimeUIKit.Cyan,
            new Vector2(0f, 120f), new Vector2(620f, 48f));
        RuntimeUIKit.NewText("Body", panel, font,
            "The opening chapters will be marked as finished and you keep all their rewards " +
            "(characters and currency).\n<color=#8FA9B5>You can replay them anytime from the Story menu.</color>",
            21f, RuntimeUIKit.SubtleText, new Vector2(0f, 24f), new Vector2(600f, 130f));

        Button skip = RuntimeUIKit.NewButton("Skip", panel, font, frame, "SKIP", 22f,
            new Vector2(-150f, -118f), new Vector2(250f, 62f), 2f);
        Button keep = RuntimeUIKit.NewButton("Keep", panel, font, frame, "KEEP PLAYING", 22f,
            new Vector2(150f, -118f), new Vector2(250f, 62f), 2f);

        skip.onClick.AddListener(() => Choose(true));
        keep.onClick.AddListener(() => Choose(false));
    }

    private void Choose(bool skip)
    {
        if (done)
            return;

        done = true;
        Destroy(gameObject);
        onChoice?.Invoke(skip);
    }

    private void OnDestroy()
    {
        if (current == this)
            current = null;
    }
}
