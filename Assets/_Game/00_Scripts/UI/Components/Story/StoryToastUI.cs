using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Persistent overlay (lives under StorySystem in 00_Boot) for speaker toasts —
/// in-battle tutorial tips and banter, menu hints after onboarding chapters —
/// and the VICTORY / DEFEAT banner of story battles.
/// </summary>
public class StoryToastUI : MonoBehaviour
{
    [Header("Toast")]
    [SerializeField] private CanvasGroup toastGroup;
    [SerializeField] private Image speakerIcon;
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.2f;

    [Header("Banner")]
    [SerializeField] private CanvasGroup bannerGroup;
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private Color victoryColor = new Color(1f, 0.82f, 0.25f, 1f);
    [SerializeField] private Color defeatColor = new Color(1f, 0.35f, 0.35f, 1f);

    private readonly Queue<(StoryToastLine line, float delay)> queue = new();

    // Reactions to what just happened (battle cues) jump ahead of timed tips.
    private readonly List<(StoryToastLine line, float delay)> priority = new();
    private Coroutine toastRoutine;
    private Coroutine bannerRoutine;

    /// <summary>True while a toast is showing or waiting in line.</summary>
    public bool IsBusy => toastRoutine != null || queue.Count > 0 || priority.Count > 0;

    /// <summary>
    /// A copy of the toast panel (frame, portrait, name, message) under
    /// <paramref name="parent"/>, filled with the line and fully visible.
    /// Lets other overlays (tutorial guides) speak in the same style.
    /// </summary>
    public RectTransform CreatePanelCopy(Transform parent, StoryToastLine line)
    {
        if (toastGroup == null)
            return null;

        GameObject copy = Instantiate(toastGroup.gameObject, parent, false);
        copy.name = "SpeakerPanel";
        copy.SetActive(true);

        CanvasGroup group = copy.GetComponent<CanvasGroup>();
        group.alpha = 1f;
        group.blocksRaycasts = false;
        group.interactable = false;

        TMP_Text name = FindChild<TMP_Text>(copy.transform, speakerNameText);
        TMP_Text message = FindChild<TMP_Text>(copy.transform, messageText);
        Image icon = FindChild<Image>(copy.transform, speakerIcon);

        CharacterData speaker = StorySystem.Instance != null
            ? StorySystem.Instance.ResolveSpeaker(line.speaker, line.speakerName)
            : line.speaker;
        Sprite sprite = speaker != null ? speaker.Icon : null;

        if (name != null)
            name.text = line.DisplayName;

        if (message != null)
            message.text = line.text;

        if (icon != null)
        {
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.enabled = sprite != null;
        }

        // No portrait or no name: let the text take the room.
        if (sprite == null)
        {
            Shift(name, 70f);
            Shift(message, 70f);
        }

        if (name != null && string.IsNullOrEmpty(name.text) && message != null)
        {
            RectTransform r = message.rectTransform;
            r.anchoredPosition += new Vector2(0f, 20f);
            r.sizeDelta += new Vector2(0f, 20f);
        }

        return (RectTransform)copy.transform;
    }

    private static void Shift(TMP_Text text, float left)
    {
        if (text == null)
            return;

        RectTransform r = text.rectTransform;
        r.anchoredPosition -= new Vector2(left, 0f);
        r.sizeDelta += new Vector2(left, 0f);
    }

    // The copy's counterpart of one of the original panel's parts, found by its path.
    private T FindChild<T>(Transform copyRoot, Component original) where T : Component
    {
        if (original == null)
            return null;

        string path = original.transform == toastGroup.transform
            ? string.Empty
            : GetPath(toastGroup.transform, original.transform);
        Transform found = string.IsNullOrEmpty(path) ? copyRoot : copyRoot.Find(path);
        return found != null ? found.GetComponent<T>() : null;
    }

    private static string GetPath(Transform root, Transform child)
    {
        string path = child.name;

        for (Transform t = child.parent; t != null && t != root; t = t.parent)
            path = t.name + "/" + path;

        return path;
    }

    private void Awake()
    {
        SetGroup(toastGroup, 0f);
        SetGroup(bannerGroup, 0f);
    }

    /// <summary>Shows one toast now (queued behind any toast already showing).</summary>
    public void Show(StoryToastLine line)
    {
        if (line == null || string.IsNullOrWhiteSpace(line.text))
            return;

        queue.Enqueue((line, 0f));
        EnsureRunning();
    }

    /// <summary>
    /// Shows a toast right away, cutting the current one short; anything
    /// queued plays after it. For time-critical prompts ("Now! Switch!").
    /// </summary>
    public void Interrupt(StoryToastLine line)
    {
        if (line == null || string.IsNullOrWhiteSpace(line.text))
            return;

        // The cut-off toast is dropped: replaying it later would be out of context.
        priority.Insert(0, (line, 0f));

        if (toastRoutine != null)
        {
            StopCoroutine(toastRoutine);
            toastRoutine = null;
        }

        EnsureRunning();
    }

    /// <summary>Shows a toast after the current one, ahead of everything queued with Show / PlaySequence.</summary>
    public void ShowPriority(StoryToastLine line)
    {
        if (line == null || string.IsNullOrWhiteSpace(line.text))
            return;

        priority.Add((line, 0f));
        EnsureRunning();
    }

    /// <summary>Shows toasts one after another; each line's Time is the delay before it.</summary>
    public void PlaySequence(IEnumerable<StoryToastLine> lines)
    {
        if (lines == null)
            return;

        foreach (StoryToastLine line in lines)
        {
            if (line != null && !string.IsNullOrWhiteSpace(line.text))
                queue.Enqueue((line, line.time));
        }

        EnsureRunning();
    }

    public void HideAll()
    {
        queue.Clear();
        priority.Clear();

        if (toastRoutine != null)
        {
            StopCoroutine(toastRoutine);
            toastRoutine = null;
        }

        SetGroup(toastGroup, 0f);
    }

    public void ShowBanner(string text, bool positive)
    {
        if (bannerGroup == null)
            return;

        if (bannerText != null)
        {
            bannerText.text = text;
            bannerText.color = positive ? victoryColor : defeatColor;
        }

        if (bannerRoutine != null)
            StopCoroutine(bannerRoutine);

        bannerRoutine = StartCoroutine(BannerIn());
    }

    public void HideBanner()
    {
        if (bannerRoutine != null)
        {
            StopCoroutine(bannerRoutine);
            bannerRoutine = null;
        }

        SetGroup(bannerGroup, 0f);
    }

    private void EnsureRunning()
    {
        if (toastRoutine == null && isActiveAndEnabled)
            toastRoutine = StartCoroutine(ToastLoop());
    }

    private IEnumerator ToastLoop()
    {
        while (priority.Count > 0 || queue.Count > 0)
        {
            (StoryToastLine line, float delay) next;

            if (priority.Count > 0)
            {
                next = priority[0];
                priority.RemoveAt(0);
            }
            else
            {
                next = queue.Dequeue();
            }

            (StoryToastLine line, float delay) = next;

            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);

            Fill(line);

            yield return Fade(toastGroup, 0f, 1f);
            yield return new WaitForSecondsRealtime(Mathf.Max(0.5f, line.duration));
            yield return Fade(toastGroup, 1f, 0f);
        }

        toastRoutine = null;
    }

    private void Fill(StoryToastLine line)
    {
        if (speakerNameText != null)
            speakerNameText.text = line.DisplayName;

        if (messageText != null)
            messageText.text = line.text;

        if (speakerIcon != null)
        {
            CharacterData speaker = StorySystem.Instance != null
                ? StorySystem.Instance.ResolveSpeaker(line.speaker, line.speakerName)
                : line.speaker;

            Sprite icon = speaker != null ? speaker.Icon : null;
            speakerIcon.sprite = icon;
            speakerIcon.preserveAspect = true;
            speakerIcon.enabled = icon != null;
        }
    }

    private IEnumerator BannerIn()
    {
        Transform target = bannerGroup.transform;
        float time = 0f;
        const float duration = 0.35f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(time / duration);
            float punch = 1f + Mathf.Sin(t * Mathf.PI) * 0.15f;

            SetGroup(bannerGroup, t);
            target.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, t) * punch;
            yield return null;
        }

        target.localScale = Vector3.one;
        SetGroup(bannerGroup, 1f);
        bannerRoutine = null;
    }

    private IEnumerator Fade(CanvasGroup group, float from, float to)
    {
        if (group == null)
            yield break;

        float time = 0f;

        while (time < fadeDuration)
        {
            time += Time.unscaledDeltaTime;
            SetGroup(group, Mathf.Lerp(from, to, time / fadeDuration));
            yield return null;
        }

        SetGroup(group, to);
    }

    private static void SetGroup(CanvasGroup group, float alpha)
    {
        if (group == null)
            return;

        group.alpha = alpha;
        group.blocksRaycasts = false;
        group.interactable = false;
    }
}
