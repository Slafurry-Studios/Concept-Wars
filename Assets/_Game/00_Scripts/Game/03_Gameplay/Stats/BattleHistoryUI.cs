using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Slafurry.Systems.Pause;

/// <summary>
/// Battle history panel: damage per character (bar + share of the team's
/// total), kills, damage taken and healing, for the battle that just ended
/// or any of the last <see cref="BattleHistory.MaxRecords"/> battles
/// (◀ / ▶ or the arrow keys). Built at runtime with the project's 9-slice
/// frame and font, like <see cref="StageSweepPopupUI"/>.
///
/// Live mode (Tab during a battle) pauses the game and shows the numbers so far.
/// </summary>
public class BattleHistoryUI : MonoBehaviour
{
    public const string PauseKey = "BattleStats";

    private const float PanelWidth = 860f;
    private const float PanelHeight = 560f;
    private const float TableTop = 128f;
    private const float TableHeight = 300f;

    private static readonly Color Gold = new Color(1f, 0.83f, 0.28f);
    private static readonly Color Red = new Color(1f, 0.35f, 0.43f);
    private static readonly Color Green = new Color(0.42f, 1f, 0.54f);
    // Tints for the 9Slice_0 frame (dark fill + cyan edge): rows, MVP row and the damage bar track.
    // (Tinting only darkens, so a cyan edge can't turn gold: the MVP row is the bright one instead.)
    private static readonly Color RowTint = new Color(0.62f, 0.8f, 0.86f);
    private static readonly Color MvpTint = Color.white;
    private static readonly Color BarTrackTint = new Color(0.75f, 0.9f, 0.95f);

    public static BattleHistoryUI Open { get; private set; }

    /// <summary>Frame the panel last closed on (so the Tab that closed it doesn't reopen it).</summary>
    public static int LastClosedFrame { get; private set; } = -1;

    private TMP_FontAsset font;
    private Sprite frame;
    private RectTransform panel;
    private RectTransform table;
    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private TMP_Text pageText;
    private Button prevButton;
    private Button nextButton;

    private BattleRecord liveRecord;     // shown before the history pages (live / unsaved)
    private int page;                    // 0 = first entry of Pages
    private readonly List<BattleRecord> pages = new List<BattleRecord>();
    private Action onClose;
    private bool live;
    private bool pausedGame;

    public bool IsLive => live;

    /// <summary>
    /// Shows <paramref name="record"/> first (it may already be in the
    /// history; it is not listed twice), then the saved history.
    /// </summary>
    public static BattleHistoryUI Show(BattleRecord record, string closeLabel = "CLOSE", Action onClose = null,
        bool live = false, bool pauseGame = false)
    {
        if (Open != null)
            Open.CloseSilently();

        GameObject root = RuntimeUIKit.NewOverlayCanvas("BattleHistoryUI", 320);
        var ui = root.AddComponent<BattleHistoryUI>();
        ui.liveRecord = record;
        ui.onClose = onClose;
        ui.live = live;
        ui.openedFrame = Time.frameCount;
        ui.Build(closeLabel);
        ui.CollectPages();
        ui.ShowPage(0);

        if (pauseGame)
        {
            Pause.On(PauseKey);
            ui.pausedGame = true;
        }

        Open = ui;
        return ui;
    }

    private void CollectPages()
    {
        pages.Clear();

        if (liveRecord != null)
            pages.Add(liveRecord);

        foreach (BattleRecord record in BattleHistory.Records)
            if (record != null && record != liveRecord)
                pages.Add(record);
    }

    // ---- layout -----------------------------------------------------------

    private void Build(string closeLabel)
    {
        font = RuntimeUIKit.FindFont();
        frame = RuntimeUIKit.FindFrameSprite();

        Image dim = RuntimeUIKit.NewImage("Dim", transform, RuntimeUIKit.Dim, null);
        RuntimeUIKit.Stretch(dim.rectTransform);

        panel = RuntimeUIKit.NewImage("Panel", transform, Color.white, frame).rectTransform;
        panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        titleText = RuntimeUIKit.NewText("Title", panel, font, "", 34f, RuntimeUIKit.Cyan,
            new Vector2(0f, 228f), new Vector2(PanelWidth - 80f, 46f));
        subtitleText = RuntimeUIKit.NewText("Subtitle", panel, font, "", 18f, RuntimeUIKit.SubtleText,
            new Vector2(0f, 190f), new Vector2(PanelWidth - 80f, 26f));

        // Column headers.
        float y = TableTop + 26f;
        Header("CHARACTER", -300f, 180f, y, TextAlignmentOptions.Left);
        Header("DAMAGE", -40f, 230f, y, TextAlignmentOptions.Left);
        Header("KILLS", 195f, 60f, y, TextAlignmentOptions.Center);
        Header("TAKEN", 260f, 70f, y, TextAlignmentOptions.Center);
        Header("HEAL", 335f, 60f, y, TextAlignmentOptions.Center);

        table = new GameObject("Table", typeof(RectTransform)).GetComponent<RectTransform>();
        table.SetParent(panel, false);
        table.sizeDelta = new Vector2(PanelWidth - 60f, TableHeight);
        table.anchoredPosition = new Vector2(0f, TableTop - TableHeight * 0.5f + 8f);

        prevButton = RuntimeUIKit.NewButton("Prev", panel, font, frame, "<", 26f, new Vector2(-330f, -228f), new Vector2(70f, 56f), 2f);
        pageText = RuntimeUIKit.NewText("Page", panel, font, "", 18f, RuntimeUIKit.SubtleText, new Vector2(-220f, -228f), new Vector2(140f, 40f));
        nextButton = RuntimeUIKit.NewButton("Next", panel, font, frame, ">", 26f, new Vector2(-110f, -228f), new Vector2(70f, 56f), 2f);
        Button close = RuntimeUIKit.NewButton("Close", panel, font, frame, closeLabel, 24f, new Vector2(250f, -228f), new Vector2(240f, 60f), 2f);

        prevButton.onClick.AddListener(() => ShowPage(page - 1));
        nextButton.onClick.AddListener(() => ShowPage(page + 1));
        close.onClick.AddListener(Close);
    }

    private void Header(string label, float x, float width, float y, TextAlignmentOptions align)
    {
        TMP_Text text = RuntimeUIKit.NewText(label, panel, font, label, 16f, new Color(0.55f, 0.95f, 1f, 0.75f),
            new Vector2(x + width * 0.5f, y), new Vector2(width, 22f));
        text.alignment = align;
    }

    private void ShowPage(int index)
    {
        if (pages.Count == 0)
        {
            titleText.text = "BATTLE HISTORY";
            subtitleText.text = "No battles recorded yet.";
            pageText.text = "";
            prevButton.interactable = nextButton.interactable = false;
            ClearTable();
            return;
        }

        page = Mathf.Clamp(index, 0, pages.Count - 1);
        BattleRecord record = pages[page];

        prevButton.interactable = page > 0;
        nextButton.interactable = page < pages.Count - 1;
        pageText.text = $"{page + 1} / {pages.Count}";

        bool isCurrent = page == 0 && liveRecord != null;

        if (isCurrent && live)
            titleText.text = "BATTLE STATS  <color=#8FA9B5>(LIVE)</color>";
        else if (isCurrent)
            titleText.text = record.victory ? "BATTLE RESULT  <color=#FFD447>VICTORY</color>" : "BATTLE RESULT  <color=#FF5A6E>DEFEAT</color>";
        else
            titleText.text = "BATTLE HISTORY  " + (record.victory ? "<color=#6CFF8A>WIN</color>" : "<color=#FF5A6E>LOSS</color>");

        subtitleText.text = Subtitle(record, isCurrent && live);
        BuildRows(record);
    }

    private static string Subtitle(BattleRecord record, bool live)
    {
        string level = string.IsNullOrEmpty(record.levelName) ? "Battle" : record.levelName;
        if (record.storyBattle) level += "  (Story)";

        TimeSpan time = TimeSpan.FromSeconds(Mathf.Max(0f, record.durationSeconds));
        string parts = $"{level}   ·   {(int)time.TotalMinutes}:{time.Seconds:00}" +
                       $"   ·   Total DMG <color=#FFFFFF>{record.TotalDamage:N0}</color>";

        if (record.powerUpsCollected > 0)
            parts += $"   ·   Power-ups {record.powerUpsCollected}";

        if (!live)
        {
            DateTime at = record.FinishedAtLocal;
            if (at != DateTime.MinValue)
                parts += $"   ·   {at:dd MMM HH:mm}";
        }

        return parts;
    }

    private void ClearTable()
    {
        for (int i = table.childCount - 1; i >= 0; i--)
            Destroy(table.GetChild(i).gameObject);
    }

    private void BuildRows(BattleRecord record)
    {
        ClearTable();

        List<BattleCharacterStat> rows = record.characters ?? new List<BattleCharacterStat>();
        int count = Mathf.Max(1, rows.Count);
        float rowHeight = Mathf.Min(84f, TableHeight / count);
        float total = Mathf.Max(1f, record.TotalDamage);

        float best = 0f;
        foreach (BattleCharacterStat stat in rows)
            if (stat != null) best = Mathf.Max(best, stat.damageDealt);

        if (rows.Count == 0)
        {
            RuntimeUIKit.NewText("Empty", table, font, "No party data.", 20f, RuntimeUIKit.SubtleText, Vector2.zero, new Vector2(400f, 30f));
            return;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            BattleCharacterStat stat = rows[i];
            if (stat == null) continue;

            float y = TableHeight * 0.5f - rowHeight * (i + 0.5f);
            bool mvp = best > 0f && Mathf.Approximately(stat.damageDealt, best);
            BuildRow(stat, y, rowHeight - 8f, stat.damageDealt / total, best > 0f ? stat.damageDealt / best : 0f, mvp);
        }
    }

    private void BuildRow(BattleCharacterStat stat, float y, float height, float share, float barFill, bool mvp)
    {
        float width = table.sizeDelta.x;

        Image back = RuntimeUIKit.NewImage("Row_" + stat.characterId, table, mvp ? MvpTint : RowTint, frame, 2f);
        RectTransform row = back.rectTransform;
        row.sizeDelta = new Vector2(width, height);
        row.anchoredPosition = new Vector2(0f, y);

        // Portrait icon.
        float iconSize = Mathf.Min(60f, height - 8f);
        Sprite icon = LookupIcon(stat.characterId);
        Image border = RuntimeUIKit.NewImage("IconBorder", row, new Color(0f, 0.98f, 1f), frame, 3f);
        border.rectTransform.sizeDelta = new Vector2(iconSize + 6f, iconSize + 6f);
        border.rectTransform.anchoredPosition = new Vector2(-width * 0.5f + 12f + iconSize * 0.5f, 0f);

        if (icon != null)
        {
            Image img = RuntimeUIKit.NewImage("Icon", border.rectTransform, Color.white, null);
            img.sprite = icon;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
        }

        // Name (+ MVP) and field time.
        float nameX = -width * 0.5f + 24f + iconSize;
        string name = (stat.characterName ?? stat.characterId).ToUpperInvariant();
        TMP_Text nameText = Cell(row, mvp ? $"{name}  <color=#FFD447>MVP</color>" : name, nameX, 180f, 8f, 20f, Color.white, TextAlignmentOptions.Left);
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 12f;
        nameText.fontSizeMax = 20f;
        Cell(row, $"On field {Mathf.RoundToInt(stat.fieldSeconds)}s", nameX, 180f, -14f, 14f, RuntimeUIKit.SubtleText, TextAlignmentOptions.Left);

        // Damage bar (relative to the top damage dealer) + number and share.
        const float barX = -40f;
        const float barWidth = 170f;
        const float barHeight = 16f;
        const float barPpu = 3f;                      // 9Slice borders (26 + 19 px) / 3 fit a 16 px bar
        const float barInset = 3f;                    // keeps the fill inside the frame's edge lines
        Image barBack = RuntimeUIKit.NewImage("BarBack", row, BarTrackTint, frame, barPpu);
        RectTransform bb = barBack.rectTransform;
        bb.pivot = new Vector2(0f, 0.5f);
        bb.sizeDelta = new Vector2(barWidth, barHeight);
        bb.anchoredPosition = new Vector2(barX, -12f);

        // Fill sits inside the 9Slice track (the frame's own centre is dark, so it can't be the fill).
        Image bar = RuntimeUIKit.NewImage("Bar", bb, mvp ? Gold : RuntimeUIKit.Cyan, null);
        RectTransform br = bar.rectTransform;
        float inner = barWidth - barInset * 2f;
        float fill = Mathf.Clamp01(barFill);
        bar.enabled = fill > 0f;
        br.anchorMin = new Vector2(0f, 0f);
        br.anchorMax = new Vector2(0f, 1f);
        br.pivot = new Vector2(0f, 0.5f);
        br.offsetMin = new Vector2(barInset, barInset);
        br.offsetMax = new Vector2(barInset + Mathf.Max(2f, inner * fill), -barInset);

        Cell(row, $"{stat.damageDealt:N0}", barX, barWidth, 10f, 22f, Color.white, TextAlignmentOptions.Left);
        Cell(row, $"{share * 100f:0.#}%", barX + barWidth + 4f, 52f, -12f, 15f, RuntimeUIKit.SubtleText, TextAlignmentOptions.Left);

        Cell(row, stat.kills.ToString(), 195f, 60f, 0f, 22f, Color.white, TextAlignmentOptions.Center);
        Cell(row, stat.damageTaken > 0f ? $"{stat.damageTaken:N0}" : "-", 260f, 70f, 0f, 20f, stat.damageTaken > 0f ? Red : RuntimeUIKit.SubtleText, TextAlignmentOptions.Center);
        Cell(row, stat.healingReceived > 0f ? $"{stat.healingReceived:N0}" : "-", 335f, 60f, 0f, 20f, stat.healingReceived > 0f ? Green : RuntimeUIKit.SubtleText, TextAlignmentOptions.Center);
    }

    private TMP_Text Cell(RectTransform row, string text, float x, float width, float y, float size, Color color, TextAlignmentOptions align)
    {
        TMP_Text cell = RuntimeUIKit.NewText("Cell", row, font, text, size, color, new Vector2(x + width * 0.5f, y), new Vector2(width, size + 8f));
        cell.alignment = align;
        cell.textWrappingMode = TextWrappingModes.NoWrap;
        cell.overflowMode = TextOverflowModes.Ellipsis;
        return cell;
    }

    private static Sprite LookupIcon(string characterId)
    {
        CharacterDatabase db = PlayerSystem.Instance != null ? PlayerSystem.Instance.CharacterDatabase : null;
        CharacterData data = db != null ? db.FindById(characterId) : null;

        if (data == null)
            return null;

        return data.Icon != null ? data.Icon : data.CharacterPortrait;
    }

    // ---- input / closing --------------------------------------------------

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
            ShowPage(page - 1);
        else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
            ShowPage(page + 1);
        else if (keyboard.escapeKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                 (live && keyboard.tabKey.wasPressedThisFrame && Time.frameCount != openedFrame))
            Close();
    }

    private int openedFrame;

    public void Close()
    {
        Action callback = onClose;
        CloseSilently();
        callback?.Invoke();
    }

    private void CloseSilently()
    {
        onClose = null;

        if (pausedGame)
        {
            pausedGame = false;
            Pause.Off(PauseKey);
        }

        if (Open == this)
            Open = null;

        LastClosedFrame = Time.frameCount;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        // Scene unloaded while open: never leave the game paused.
        if (pausedGame)
            Pause.Off(PauseKey);

        if (Open == this)
            Open = null;
    }
}
