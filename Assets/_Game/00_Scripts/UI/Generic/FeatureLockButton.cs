using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows a button as locked while its feature is locked: greyed out, with a
/// small lock tag, and a tap that explains instead of opening the feature.
/// Re-checks every half second, so the button opens as soon as the tutorial
/// unlocks it. Added at runtime by the scenes that host locked buttons.
/// </summary>
public class FeatureLockButton : MonoBehaviour
{
    private GameFeature feature;
    private Button button;
    private GameObject blocker;
    private float nextCheck;
    private bool locked;

    /// <summary>Puts a lock on the button named <paramref name="buttonName"/> in the loaded scenes, if one exists.</summary>
    public static void Apply(string buttonName, GameFeature feature)
    {
        foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b.name != buttonName)
                continue;

            FeatureLockButton lockButton = b.GetComponent<FeatureLockButton>();
            if (lockButton == null)
                lockButton = b.gameObject.AddComponent<FeatureLockButton>();

            lockButton.feature = feature;
            lockButton.button = b;
            lockButton.Refresh();
            return;
        }
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheck)
            return;

        nextCheck = Time.unscaledTime + 0.5f;
        Refresh();
    }

    public void Refresh()
    {
        if (button == null)
            return;

        bool shouldLock = !FeatureLocks.IsUnlocked(feature);

        if (shouldLock == locked)
            return;

        locked = shouldLock;
        button.interactable = !locked;

        if (locked)
            CreateBlocker();
        else if (blocker != null)
            Destroy(blocker);
    }

    // A clear box on top of the button: it takes the tap and shows the lock tag.
    private void CreateBlocker()
    {
        if (blocker != null)
            return;

        blocker = new GameObject("FeatureLock", typeof(RectTransform), typeof(Image), typeof(Button));
        blocker.layer = gameObject.layer;
        blocker.transform.SetParent(transform, false);

        var rect = (RectTransform)blocker.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var image = blocker.GetComponent<Image>();
        image.color = new Color(0.02f, 0.05f, 0.09f, 0.55f);

        blocker.GetComponent<Button>().onClick.AddListener(() => FeatureLocks.BlockIfLocked(feature));

        TMPro.TMP_Text tag = RuntimeUIKit.NewText("LockTag", rect, RuntimeUIKit.FindFont(), "LOCKED", 18f,
            new Color(1f, 0.83f, 0.28f), Vector2.zero, new Vector2(160f, 30f));
        var tagRect = tag.rectTransform;
        // Top-left: the top-right corner is where notification badges sit (Objective).
        tagRect.anchorMin = tagRect.anchorMax = new Vector2(0f, 1f);
        tagRect.pivot = new Vector2(0f, 1f);
        tagRect.anchoredPosition = new Vector2(6f, -4f);
        tag.alignment = TMPro.TextAlignmentOptions.TopLeft;
    }

    private void OnDestroy()
    {
        if (blocker != null)
            Destroy(blocker);

        if (button != null)
            button.interactable = true;
    }
}
