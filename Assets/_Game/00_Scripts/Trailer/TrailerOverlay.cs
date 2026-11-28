#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only trailer overlay: fades, captions, title cards, the area
/// montage and the portrait wall. Animations step a fixed 1/60 s per frame,
/// so they match the recorded video exactly.
/// </summary>
public class TrailerOverlay : MonoBehaviour
{
    public const float Dt = 1f / TrailerDirector.Fps;

    public static readonly Color Cyan = new Color(0.098f, 0.941f, 1f);
    public static readonly Color Gold = new Color(1f, 0.83f, 0.28f);
    public static readonly Color Navy = new Color(0.02f, 0.05f, 0.09f);

    private TMP_FontAsset font;
    private Sprite frame;

    private Image fade;
    private Image flash;
    private Image backdrop;
    private Image montage;
    private RectTransform captionBand;
    private TMP_Text caption;
    private RectTransform titleRoot;
    private TMP_Text title;
    private TMP_Text titleGlow;
    private TMP_Text subtitle;
    private Image titleImage;
    private Image badgeImage;
    private RectTransform wall;
    private readonly List<GameObject> wallItems = new List<GameObject>();
    private Coroutine captionRoutine;

    public static TrailerOverlay Create()
    {
        var root = new GameObject("TrailerOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(root);

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var overlay = root.AddComponent<TrailerOverlay>();
        overlay.Build();
        return overlay;
    }

    private void Build()
    {
        font = RuntimeUIKit.FindFont();
        frame = RuntimeUIKit.FindFrameSprite();

        backdrop = FullImage("Backdrop", Navy);
        montage = FullImage("Montage", Color.white);
        montage.preserveAspect = false;

        wall = NewRect("Wall", transform);
        Stretch(wall);

        captionBand = NewRect("CaptionBand", transform);
        captionBand.anchorMin = new Vector2(0f, 0.5f);
        captionBand.anchorMax = new Vector2(1f, 0.5f);
        captionBand.sizeDelta = new Vector2(0f, 150f);
        captionBand.anchoredPosition = new Vector2(0f, 300f);
        var band = captionBand.gameObject.AddComponent<Image>();
        band.color = new Color(0f, 0f, 0f, 0.55f);
        band.raycastTarget = false;
        caption = NewText("Caption", captionBand, "", 96f, Cyan);
        Stretch(caption.rectTransform);
        Outline(caption, 0.25f);

        titleRoot = NewRect("Title", transform);
        Stretch(titleRoot);
        titleGlow = NewText("Glow", titleRoot, "CONCEPT WARS", 190f, new Color(Cyan.r, Cyan.g, Cyan.b, 0.35f));
        titleGlow.rectTransform.sizeDelta = new Vector2(1900f, 300f);
        titleGlow.rectTransform.anchoredPosition = new Vector2(8f, 32f);
        title = NewText("Text", titleRoot, "CONCEPT WARS", 190f, Cyan);
        title.rectTransform.sizeDelta = new Vector2(1900f, 300f);
        title.rectTransform.anchoredPosition = new Vector2(0f, 40f);
        Outline(title, 0.18f);
        titleImage = NewRect("TitleImage", titleRoot).gameObject.AddComponent<Image>();
        titleImage.preserveAspect = true;
        titleImage.raycastTarget = false;
        titleImage.enabled = false;
        subtitle = NewText("Subtitle", titleRoot, "", 66f, Cyan);
        badgeImage = NewRect("Badge", titleRoot).gameObject.AddComponent<Image>();
        badgeImage.preserveAspect = true;
        badgeImage.raycastTarget = false;
        badgeImage.enabled = false;
        subtitle.rectTransform.sizeDelta = new Vector2(1800f, 120f);
        subtitle.rectTransform.anchoredPosition = new Vector2(0f, -120f);

        flash = FullImage("Flash", Color.white);
        fade = FullImage("Fade", Color.black);

        HideAll();
        SetAlpha(fade, 0f);
        SetAlpha(flash, 0f);
    }

    // ---- state ------------------------------------------------------------------

    public void HideAll()
    {
        SetAlpha(backdrop, 0f);
        montage.enabled = false;
        captionBand.gameObject.SetActive(false);
        titleRoot.gameObject.SetActive(false);
        ClearWall();
    }

    public void SetFade(float alpha) => SetAlpha(fade, alpha);
    public void SetBackdrop(float alpha) => SetAlpha(backdrop, alpha);

    public IEnumerator FadeTo(float to, float seconds)
    {
        float from = fade.color.a;
        int frames = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));

        for (int i = 1; i <= frames; i++)
        {
            SetAlpha(fade, Mathf.Lerp(from, to, i / (float)frames));
            yield return null;
        }
    }

    public void Flash(float seconds = 0.35f, float peak = 1f) => StartCoroutine(FlashRoutine(seconds, peak));

    private IEnumerator FlashRoutine(float seconds, float peak)
    {
        int frames = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));

        for (int i = 0; i <= frames; i++)
        {
            SetAlpha(flash, peak * (1f - i / (float)frames));
            yield return null;
        }
    }

    // ---- caption ----------------------------------------------------------------

    /// <summary>width 0 = full-width band; otherwise a centred band of that width (the gameplay field is about 690 px wide).</summary>
    public void Caption(string text, float seconds, float y = 300f, Color? color = null, float width = 0f)
    {
        if (captionRoutine != null)
            StopCoroutine(captionRoutine);

        if (width > 0f)
        {
            captionBand.anchorMin = captionBand.anchorMax = new Vector2(0.5f, 0.5f);
            captionBand.sizeDelta = new Vector2(width, 120f);
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 30f;
            caption.fontSizeMax = 76f;
            caption.margin = new Vector4(16f, 0f, 16f, 0f);
        }
        else
        {
            captionBand.anchorMin = new Vector2(0f, 0.5f);
            captionBand.anchorMax = new Vector2(1f, 0.5f);
            captionBand.sizeDelta = new Vector2(0f, 150f);
            caption.enableAutoSizing = false;
            caption.fontSize = 96f;
            caption.margin = Vector4.zero;
        }

        captionRoutine = StartCoroutine(CaptionRoutine(text, seconds, y, color ?? Cyan));
    }

    public void HideCaption()
    {
        if (captionRoutine != null)
            StopCoroutine(captionRoutine);

        captionRoutine = null;
        captionBand.gameObject.SetActive(false);
    }

    private IEnumerator CaptionRoutine(string text, float seconds, float y, Color color)
    {
        captionBand.gameObject.SetActive(true);
        captionBand.anchoredPosition = new Vector2(0f, y);
        caption.text = text;
        caption.color = color;

        int total = Mathf.RoundToInt(seconds / Dt);
        const int SlamFrames = 9;
        const int OutFrames = 8;

        for (int i = 0; i < total; i++)
        {
            float scale = 1f;
            float alpha = 1f;

            if (i < SlamFrames)
            {
                float t = i / (float)SlamFrames;
                scale = Mathf.Lerp(1.5f, 1f, EaseOut(t));
                alpha = t;
            }
            else if (i > total - OutFrames)
            {
                alpha = (total - i) / (float)OutFrames;
            }

            caption.rectTransform.localScale = Vector3.one * scale;
            caption.alpha = alpha;
            captionBand.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f * alpha);
            yield return null;
        }

        captionBand.gameObject.SetActive(false);
        captionRoutine = null;
    }

    // ---- title card -------------------------------------------------------------

    /// <summary>Slams a title: the given sprite (the game's title art) when set, otherwise <paramref name="text"/>.</summary>
    /// <summary><paramref name="badge"/>: an image (the studio banner) that fades in under the title.</summary>
    public IEnumerator TitleSlam(string text, string sub, float hold, Sprite art = null, float artWidth = 1100f, Sprite badge = null, float badgeWidth = 620f)
    {
        badgeImage.enabled = badge != null;
        if (badge != null)
        {
            badgeImage.sprite = badge;
            badgeImage.rectTransform.sizeDelta = new Vector2(badgeWidth, badgeWidth * badge.rect.height / badge.rect.width);
            badgeImage.rectTransform.anchoredPosition = new Vector2(0f, -150f);
            badgeImage.color = new Color(1f, 1f, 1f, 0f);
        }

        titleRoot.gameObject.SetActive(true);
        title.text = text;
        titleGlow.text = text;
        subtitle.text = sub ?? "";
        subtitle.alpha = 0f;

        bool useArt = art != null;
        titleImage.enabled = useArt;
        title.gameObject.SetActive(!useArt);
        titleGlow.gameObject.SetActive(!useArt);

        if (useArt)
        {
            titleImage.sprite = art;
            float aspect = art.rect.width / art.rect.height;
            titleImage.rectTransform.sizeDelta = new Vector2(artWidth, artWidth / aspect);
            // Tall art (the banner) is shifted up when a subtitle sits under it.
            float artHeight = artWidth / aspect;
            float y = string.IsNullOrEmpty(sub) ? 0f : 75f;
            titleImage.rectTransform.anchoredPosition = new Vector2(0f, y);
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, y - artHeight * 0.5f - 105f);
        }
        else
        {
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, -120f);
        }

        const int SlamFrames = 12;
        Flash(0.3f, 0.9f);

        for (int i = 0; i <= SlamFrames; i++)
        {
            float t = EaseOut(i / (float)SlamFrames);
            titleRoot.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, t);
            title.alpha = titleGlow.alpha = t;
            yield return null;
        }

        int holdFrames = Mathf.RoundToInt(hold / Dt);

        for (int i = 0; i < holdFrames; i++)
        {
            // Slow push-in and a breathing glow.
            titleRoot.localScale = Vector3.one * (1f + 0.03f * i / Mathf.Max(1, holdFrames));
            titleGlow.alpha = 0.6f + 0.4f * Mathf.Sin(i * 0.15f);
            subtitle.alpha = Mathf.Clamp01((i - 10) / 15f);
            if (badgeImage.enabled) badgeImage.color = new Color(1f, 1f, 1f, Mathf.Clamp01((i - 6) / 12f));
            yield return null;
        }
    }

    public void HideTitle() => titleRoot.gameObject.SetActive(false);

    // ---- montage ----------------------------------------------------------------

    public IEnumerator Montage(IList<Sprite> sprites, float eachSeconds)
    {
        montage.enabled = true;
        int frames = Mathf.RoundToInt(eachSeconds / Dt);

        foreach (Sprite sprite in sprites)
        {
            montage.sprite = sprite;
            montage.color = new Color(0.85f, 0.85f, 0.9f, 1f);
            FitCover(montage, sprite);
            Flash(0.12f, 0.5f);

            for (int i = 0; i < frames; i++)
            {
                montage.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.12f, 1.0f, EaseOut(i / (float)frames));
                yield return null;
            }
        }

        montage.enabled = false;
    }

    // ---- portrait wall ----------------------------------------------------------

    public IEnumerator PortraitWall(IList<Sprite> portraits, float eachSeconds, float holdSeconds)
    {
        ClearWall();
        SetAlpha(backdrop, 1f);

        const float W = 212f, H = 320f, Gap = 14f;
        float total = portraits.Count * W + (portraits.Count - 1) * Gap;
        float x0 = -total * 0.5f + W * 0.5f;
        int frames = Mathf.RoundToInt(eachSeconds / Dt);

        for (int p = 0; p < portraits.Count; p++)
        {
            RectTransform card = NewRect("Card", wall);
            card.sizeDelta = new Vector2(W + 12f, H + 12f);
            Vector2 target = new Vector2(x0 + p * (W + Gap), -40f);
            wallItems.Add(card.gameObject);

            var border = card.gameObject.AddComponent<Image>();
            border.sprite = frame;
            border.type = Image.Type.Sliced;
            border.pixelsPerUnitMultiplier = 1.5f;
            border.color = new Color(0f, 0.98f, 1f);

            var art = NewRect("Art", card).gameObject.AddComponent<Image>();
            art.rectTransform.sizeDelta = new Vector2(W, H);
            art.sprite = portraits[p];
            art.preserveAspect = true;

            for (int i = 0; i <= frames; i++)
            {
                float t = EaseOut(Mathf.Clamp01(i / (frames * 0.6f)));
                card.anchoredPosition = target + new Vector2(0f, Mathf.Lerp(700f, 0f, t));
                card.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, t);
                yield return null;
            }
        }

        int hold = Mathf.RoundToInt(holdSeconds / Dt);
        for (int i = 0; i < hold; i++)
            yield return null;
    }

    public void ClearWall()
    {
        foreach (GameObject item in wallItems)
            if (item != null) Destroy(item);

        wallItems.Clear();
    }

    // ---- helpers ----------------------------------------------------------------

    private static float EaseOut(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);

    private static void SetAlpha(Graphic g, float a)
    {
        Color c = g.color;
        c.a = a;
        g.color = c;
        g.enabled = a > 0.001f;
    }

    private Image FullImage(string name, Color color)
    {
        var img = NewRect(name, transform).gameObject.AddComponent<Image>();
        Stretch(img.rectTransform);
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static void FitCover(Image img, Sprite sprite)
    {
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        float aspect = sprite.rect.width / sprite.rect.height;
        const float W = 1920f, H = 1080f;
        rt.sizeDelta = aspect > W / H ? new Vector2(H * aspect, H) : new Vector2(W, W / aspect);
        rt.anchoredPosition = Vector2.zero;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private TMP_Text NewText(string name, Transform parent, string text, float size, Color color)
    {
        var t = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    private static void Outline(TMP_Text text, float width)
    {
        text.outlineWidth = width;
        text.outlineColor = new Color32(0, 30, 40, 255);
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
#endif
