#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor-only trailer director. Plays the trailer script shot by shot in
/// Play mode, using the real scenes. Each shot raises ShotStarted/ShotEnded,
/// which the editor hook (Assets/Editor/Trailer) turns into Recorder takes at
/// a constant 60 fps. Sound cues are written to Trailer/cues.tsv and mixed in
/// with ffmpeg afterwards.
///
/// Start from Play mode: TrailerDirector.Begin();
/// </summary>
public class TrailerDirector : MonoBehaviour
{
    public const string OutputRoot = "Trailer";

    /// <summary>Capture rate. Many UI effects run on real time, so capture must keep pace with the Editor.</summary>
    public const int Fps = 30;

    public static event Action<string> ShotStarted;
    public static event Action ShotEnded;
    public static event Action Finished;

    public static bool IsRunning { get; private set; }
    public static string Status { get; private set; } = "idle";

    private const float FieldWidth = 690f;

    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private TrailerOverlay overlay;
    private string shotName;
    private int shotStartFrame;
    private float shotStartTime;
    private class CueEntry { public string Shot; public int Frame; public string Sound; public float Volume; public float Duration; }
    private readonly List<CueEntry> cues = new List<CueEntry>();
    private readonly List<string> log = new List<string>();
    private Coroutine autopilot;
    private readonly Dictionary<Projectile, Vector2> lastProjectilePos = new Dictionary<Projectile, Vector2>();

    /// <summary>Optional: run only the shots whose names contain this text (tests).</summary>
    public static string Only;

    public static void Begin(string only = null)
    {
        if (IsRunning)
            return;

        Only = only;
        var go = new GameObject("TrailerDirector");
        DontDestroyOnLoad(go);
        go.AddComponent<TrailerDirector>();
    }

    private void Start()
    {
        IsRunning = true;
        StartCoroutine(Run());
    }

    private readonly System.Diagnostics.Stopwatch frameClock = System.Diagnostics.Stopwatch.StartNew();
    private readonly System.Diagnostics.Stopwatch slowClock = new System.Diagnostics.Stopwatch();

    /// <summary>
    /// While recording: (1) holds every frame to at least 1/Fps of real time,
    /// so effects that run on real time (typing, toasts, reveals) play at the
    /// video's speed; (2) ends any hit-stop/slow-mo that keeps time slowed for
    /// more than 0.9 s of real time (under fixed-step capture it can stall).
    /// </summary>
    private void LateUpdate()
    {
        if (shotName == null)
        {
            slowClock.Reset();
            frameClock.Restart();
            return;
        }

        bool paused = Slafurry.Systems.Pause.PauseSystem.Instance != null && Slafurry.Systems.Pause.PauseSystem.Instance.IsPaused;
        if (Time.timeScale < 0.999f && !paused)
        {
            if (!slowClock.IsRunning) slowClock.Restart();
            if (slowClock.Elapsed.TotalSeconds > 0.9)
            {
                CombatFeelRunner runner = CombatFeel.Current;
                if (runner != null)
                    typeof(CombatFeelRunner).GetMethod("EndHitStop", Any)?.Invoke(runner, null);
                Time.timeScale = 1f;
                slowClock.Reset();
                Log("time guard: released a stalled slow-mo/hit-stop");
            }
        }
        else
        {
            slowClock.Reset();
        }

        double target = 1.0 / Fps;
        double left = target - frameClock.Elapsed.TotalSeconds;
        if (left > 0.003) System.Threading.Thread.Sleep((int)((left - 0.002) * 1000));
        while (frameClock.Elapsed.TotalSeconds < target) { }
        frameClock.Restart();
    }

    private IEnumerator Run()
    {
        Directory.CreateDirectory(OutputRoot);
        Status = "booting";

        // Let 00_Boot finish and the main menu load.
        float waited = 0f;
        while (SceneManager.GetActiveScene().name == "00_Boot" && waited < 20f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return new WaitForSecondsRealtime(1.5f);

        overlay = TrailerOverlay.Create();

        yield return Act("01_story", ActStory());
        yield return Act("02_world", ActWorld());
        yield return Act("03_gameplay", ActGameplay());
        yield return Act("04_boss", ActBoss());
        yield return Act("05_gacha", ActGacha());
        yield return Act("06_chapters", ActChapters());
        yield return Act("07_end", ActEnd());

        File.WriteAllLines(Path.Combine(OutputRoot, "cues.tsv"),
            cues.Select(c => $"{c.Shot}\t{c.Frame}\t{c.Sound}\t{c.Volume:0.00}\t{c.Duration:0.000}"));
        File.WriteAllLines(Path.Combine(OutputRoot, "director.log"), log);
        Status = "done";
        IsRunning = false;
        Finished?.Invoke();
    }

    private IEnumerator Act(string name, IEnumerator body)
    {
        if (!string.IsNullOrEmpty(Only) && !name.Contains(Only))
            yield break;

        Status = name;
        Log($"act {name}");
        yield return body;

        if (shotName != null)
            EndShot();
    }

    // ---- recording ------------------------------------------------------------

    private IEnumerator BeginShot(string name)
    {
        shotName = name;
        ShotStarted?.Invoke(name);
        yield return null;                      // the Recorder starts capturing from the next frame
        shotStartFrame = Time.frameCount;
        shotStartTime = Time.time;
        Log($"shot {name} start frame {shotStartFrame} unscaledDt {Time.unscaledDeltaTime:0.0000} dt {Time.deltaTime:0.0000}");
    }

    private float paceSum;
    private int paceFrames;

    private void Update()
    {
        if (shotName == null) return;
        paceSum += Time.unscaledDeltaTime;
        paceFrames++;
    }

    private void EndShot()
    {
        float pace = paceFrames > 0 ? paceSum / paceFrames : 0f;
        Log($"shot {shotName} end, {Time.frameCount - shotStartFrame} frames, {(Time.time - shotStartTime) * Fps:0} game-time frames, real dt {pace:0.0000} vs capture {1f / Fps:0.0000} (ratio {pace * Fps:0.00})");
        paceSum = 0f;
        paceFrames = 0;
        ShotEnded?.Invoke();
        shotName = null;
    }

    /// <summary>Queues a sound at the current frame. Duration 0 plays the whole file.</summary>
    private CueEntry Cue(string sound, float volume = 1f, float duration = 0f)
    {
        if (shotName == null)
            return null;

        var cue = new CueEntry { Shot = shotName, Frame = Time.frameCount - shotStartFrame, Sound = sound, Volume = volume, Duration = duration };
        cues.Add(cue);
        return cue;
    }

    private static IEnumerator Hold(float seconds)
    {
        int frames = Mathf.RoundToInt(seconds * Fps);
        for (int i = 0; i < frames; i++)
            yield return null;
    }

    private void Log(string line)
    {
        log.Add($"[{Time.realtimeSinceStartup:0.0}] {line}");
        Debug.Log("[Trailer] " + line);
    }

    // ---- ACT 1: the hook --------------------------------------------------------

    private IEnumerator ActStory()
    {
        overlay.SetFade(1f);
        SceneManager.LoadScene("11_StoryScene");
        yield return new WaitForSecondsRealtime(1.5f);

        StoryDialogueUI ui = FindFirstObjectByType<StoryDialogueUI>();
        if (ui == null) { Log("no StoryDialogueUI"); yield break; }

        typeof(StoryDialogueUI).GetField("charactersPerSecond", Any)?.SetValue(ui, 48f);
        if (typeof(StoryDialogueUI).GetField("skipButton", Any)?.GetValue(ui) is Component skip)
            skip.gameObject.SetActive(false);

        StoryData[] sources =
        {
            AssetDatabase.LoadAssetAtPath<StoryData>("Assets/_Game/01_Objects/Data/10_Story/Main/01_Chapter1.asset"),
            AssetDatabase.LoadAssetAtPath<StoryData>("Assets/_Game/01_Objects/Data/10_Story/Main/00_Prologue.asset"),
        };
        string[] wanted =
        {
            "A computer monitor illuminates",
            "You've got to be kidding me",
            "A notification appears",
            "...Eh. Let's see",
            "Click.",
            "Before you enter the Concept World",
        };

        List<StoryLine> lines = new List<StoryLine>();
        foreach (string w in wanted)
        {
            StoryLine line = sources.Where(src => src != null)
                .SelectMany(src => src.Segments)
                .Where(s => s.type == StorySegmentType.Dialogue)
                .SelectMany(s => s.lines)
                .FirstOrDefault(l => l != null && l.text != null && l.text.Trim().StartsWith(w));

            if (line == null) { Log($"missing line '{w}'"); continue; }
            lines.Add(line);
        }

        float[] holds = { 0.9f, 0.9f, 0.6f, 0.7f, 0.45f, 1.4f };
        TMP_Text[] texts =
        {
            (TMP_Text)typeof(StoryDialogueUI).GetField("narrationText", Any)?.GetValue(ui),
            (TMP_Text)typeof(StoryDialogueUI).GetField("dialogueText", Any)?.GetValue(ui),
            (TMP_Text)typeof(StoryDialogueUI).GetField("ruleBodyText", Any)?.GetValue(ui),
        };
        MethodInfo advance = typeof(StoryDialogueUI).GetMethod("RequestAdvance", Any);

        yield return BeginShot("01_story");

        bool finished = false;
        ui.Play(null, lines.ToArray(), null, () => finished = true);
        StartCoroutine(overlay.FadeTo(0f, 0.4f));

        for (int i = 0; i < lines.Count; i++)
        {
            // Wait for this line's text to appear, then for it to finish typing.
            string snippet = lines[i].text.Trim();
            snippet = snippet.Substring(0, Mathf.Min(8, snippet.Length));
            TMP_Text current = null;
            int guard = 0;
            while (current == null && guard++ < 300)
            {
                current = texts.FirstOrDefault(t => t != null && t.isActiveAndEnabled && t.text != null && t.text.Contains(snippet));
                yield return null;
            }

            bool isClick = lines[i].text.Trim().StartsWith("Click");
            int typeStart = Time.frameCount;
            CueEntry typing = isClick ? null : Cue("dialog", 0.45f);
            if (isClick) Cue("click", 1f);

            guard = 0;
            while (current != null && current.maxVisibleCharacters != int.MaxValue && guard++ < 600)
            {
                // Typing runs on real time; keep it at 48 characters per second of video.
                float real = Mathf.Max(0.001f, Time.unscaledDeltaTime);
                typeof(StoryDialogueUI).GetField("charactersPerSecond", Any)?.SetValue(ui, 48f * (1f / Fps) / real);
                yield return null;
            }

            // The typing blip lasts exactly as long as this line typed.
            if (typing != null)
                typing.Duration = Mathf.Max(0.12f, (Time.frameCount - typeStart) / (float)Fps);

            yield return Hold(holds[Mathf.Min(i, holds.Length - 1)]);

            if (isClick)
            {
                // The screen freezes, then flashes white.
                Cue("whoosh", 0.9f);
                overlay.Flash(0.9f, 1f);
                yield return Hold(0.35f);
            }

            if (i < lines.Count - 1)
                advance.Invoke(ui, null);
        }

        yield return overlay.FadeTo(1f, 0.25f);
        EndShot();
        advance.Invoke(ui, null);
    }

    // ---- ACT 2: the world -------------------------------------------------------

    private IEnumerator ActWorld()
    {
        overlay.SetFade(0f);
        overlay.SetBackdrop(1f);

        List<Sprite> areas = new List<Sprite>();
        foreach (int n in new[] { 1, 2, 3, 4, 5, 10 })
        {
            Sprite s = LoadSprite($"Assets/_Game/02_Art/Backgrounds/Background_{n}.png");
            if (s != null) areas.Add(s);
        }

        string[] wall = { "Warlock", "Noz", "Bokusu", "Cashino", "Ei-Pi", "Vio", "Majik", "EyaY" };
        List<Sprite> portraits = wall.Select(n => FindCharacter(n)?.CharacterPortrait).Where(s => s != null).ToList();

        yield return BeginShot("02_world");
        Cue("music");
        Cue("skill1", 0.9f);

        yield return overlay.TitleSlam("CONCEPT WARS", null, 1.6f, TitleArt(), 1000f);
        overlay.HideTitle();

        overlay.Caption("IDEAS HAVE HIERARCHY.", 0.55f * areas.Count, 330f);
        yield return overlay.Montage(areas, 0.55f);
        overlay.HideCaption();

        overlay.Caption("MANY CONCEPT SPIRITS.", 0.36f * portraits.Count + 0.7f, 380f);
        Cue("slide", 0.6f);
        yield return overlay.PortraitWall(portraits, 0.36f, 0.7f);

        overlay.HideCaption();
        overlay.SetFade(1f);
        EndShot();
        overlay.HideAll();
    }

    // ---- ACT 3: gameplay --------------------------------------------------------

    private IEnumerator ActGameplay()
    {
        overlay.SetFade(1f);
        if (!LoadLevel("Stage_29", "Bokusu", "Cashino", "Warlock"))
            yield break;

        yield return WaitForGameplay();
        yield return WaitForEnemies(6, 15f);
        yield return new WaitForSecondsRealtime(3.0f);

        CharacterSwitcher switcher = FindFirstObjectByType<CharacterSwitcher>();
        ExSkillController ex = FindFirstObjectByType<ExSkillController>();

        yield return BeginShot("03_gameplay");
        StartCoroutine(overlay.FadeTo(0f, 0.2f));

        // Bokusu (on the field) dodges, then raises the barrier.
        overlay.Caption("DODGE.", 2.2f, 330f, null, FieldWidth);
        yield return Hold(1.4f);
        overlay.Caption("UNLEASH EX SKILLS.", 2.0f, 330f, null, FieldWidth);
        yield return FireSkill(ex);
        yield return Hold(1.8f);

        // Perfect switch to Cashino; once she's in, All or Nothing.
        overlay.Caption("SWITCH.", 2.4f, 330f, null, FieldWidth);
        yield return SwitchAndWait(switcher, IndexOf(switcher, "Cashino"), perfect: true);
        yield return FireSkill(ex);
        yield return Hold(1.6f);

        // Warlock tags in (a counter tag-in when he counters the field), then Total Warfare.
        int warlock = IndexOf(switcher, "Warlock");
        bool counters = CounterIndex(switcher) == warlock;
        overlay.Caption(counters ? "COUNTER." : "TAG IN.", 2.4f, 330f, null, FieldWidth);
        Log($"warlock counters field: {counters}");
        yield return SwitchAndWait(switcher, warlock, perfect: false);
        yield return FireSkill(ex);
        yield return Hold(2.0f);

        yield return overlay.FadeTo(1f, 0.15f);
        EndShot();
        StopAutopilot();
    }

    // ---- ACT 3b: boss and the Annihilator ---------------------------------------

    private IEnumerator ActBoss()
    {
        overlay.SetFade(1f);
        CloseRewardPopup();

        if (!LoadLevel("Stage_06", "Warlock", "Bokusu", "Cashino"))
            yield break;

        yield return WaitForGameplay();

        // Skip the waves (off camera) until the boss arrives.
        float timeout = 90f;
        Time.timeScale = 3f;
        while (FindFirstObjectByType<EnemyBoss>() == null && timeout > 0f)
        {
            KillEnemies(includeBoss: false);
            Protect();
            timeout -= 0.25f;
            yield return new WaitForSecondsRealtime(0.25f);
        }
        Time.timeScale = 1f;
        ClearProjectiles();

        EnemyBoss boss = FindFirstObjectByType<EnemyBoss>();
        if (boss == null) { Log("boss never appeared"); yield break; }
        Health bossHealth = boss.GetComponent<Health>();

        yield return BeginShot("04_boss");
        StartCoroutine(overlay.FadeTo(0f, 0.2f));
        Cue("boss", 0.8f);
        overlay.Caption("BREAK EVERY BOSS.", 2.6f, 330f, null, FieldWidth);
        yield return Hold(2.9f);

        // The Annihilator: choose its hierarchy, then wipe the screen.
        AnnihilatorManifestation annihilator = FindFirstObjectByType<AnnihilatorManifestation>();
        if (annihilator != null)
        {
            typeof(AnnihilatorManifestation).GetField("cooldownTimer", Any)?.SetValue(annihilator, 0f);
            annihilator.ActivateManifestation();
            Cue("slide", 0.7f);
            yield return Hold(1.4f);

            CharacterType bossType = boss.GetComponent<EnemyDataBinder>()?.Data?.characterType ?? CharacterType.ABSTRACT;
            CharacterType pick = AnnihilatorHierarchyChoiceUI.Choices
                .OrderByDescending(t => CounterMechanics.GetMultiplier(t, bossType))
                .First();

            FindFirstObjectByType<AnnihilatorHierarchyChoiceUI>()?.Pick(pick);
            Cue("explosion", 1f);
            Log($"annihilator picked {pick} vs boss {bossType}");
            yield return Hold(3.4f);
        }

        // Finish the boss.
        if (bossHealth != null)
            bossHealth.TakeDamage(bossHealth.MaxHealth * 100f + 1e7f);

        KillEnemies(includeBoss: true);
        Cue("explosion", 0.8f);
        yield return Hold(0.6f);
        Cue("reward", 0.8f);
        yield return Hold(2.4f);

        yield return overlay.FadeTo(1f, 0.15f);
        EndShot();
        StopAutopilot();
        Time.timeScale = 1f;
    }

    // ---- ACT 4: recruit, chapters, end card -------------------------------------

    private IEnumerator ActGacha()
    {
        overlay.SetFade(1f);
        CloseRewardPopup();
        SceneManager.LoadScene("02_GachaMenu");
        yield return new WaitForSecondsRealtime(2f);
        CloseRewardPopup();

        GachaRevealUI reveal = FindFirstObjectByType<GachaRevealUI>(FindObjectsInactive.Include);
        CharacterData eyay = FindCharacter("EyaY");

        yield return BeginShot("05_gacha");
        StartCoroutine(overlay.FadeTo(0f, 0.2f));
        yield return Hold(0.4f);

        if (reveal != null && eyay != null)
        {
            reveal.Play(new[] { new GachaPullResult(eyay, false, 1, RewardRarity.UR) }, eyay, null);
            Cue("gacha", 1f);
        }

        overlay.Caption("RECRUIT.", 3.2f, 400f);
        yield return Hold(3.6f);
        yield return overlay.FadeTo(1f, 0.15f);
        EndShot();

        if (reveal != null) reveal.Skip();
    }

    private IEnumerator ActChapters()
    {
        overlay.SetFade(1f);
        SceneManager.LoadScene("10_StoryMenu");
        yield return new WaitForSecondsRealtime(2f);
        CloseRewardPopup();

        yield return BeginShot("06_chapters");
        StartCoroutine(overlay.FadeTo(0f, 0.2f));
        Cue("slide", 0.6f);
        overlay.Caption("14 CHAPTERS. 30+ STAGES.", 2.9f, -440f);

        UnityEngine.UI.ScrollRect scroll = FindFirstObjectByType<UnityEngine.UI.ScrollRect>();
        int frames = Mathf.RoundToInt(3.1f * Fps);
        for (int i = 0; i < frames; i++)
        {
            if (scroll != null)
                scroll.verticalNormalizedPosition = Mathf.Lerp(1f, 0.35f, Mathf.SmoothStep(0f, 1f, i / (float)frames));
            yield return null;
        }
        yield return overlay.FadeTo(1f, 0.15f);
        EndShot();
    }

    private IEnumerator ActEnd()
    {
        overlay.HideAll();
        overlay.SetBackdrop(1f);
        overlay.SetFade(0f);

        yield return BeginShot("07_end");
        Cue("skill3", 0.9f);
        yield return overlay.TitleSlam("CONCEPT WARS", "Ideas have hierarchy. Prove yours is on top.", 2.8f, TitleArt(), 860f);
        overlay.HideTitle();

        Cue("slide", 0.6f);
        yield return overlay.TitleSlam("PLAY FREE ON ITCH.IO", null, 2.6f, null, 0f, StudioBanner(), 640f);
        yield return overlay.FadeTo(1f, 0.6f);
        yield return Hold(0.3f);
        EndShot();
    }

    // ---- gameplay helpers -------------------------------------------------------

    private bool LoadLevel(string stage, params string[] team)
    {
        LevelData level = AssetDatabase.LoadAssetAtPath<LevelData>($"Assets/_Game/01_Objects/Data/06_Level/Stages/{stage}.asset");
        List<CharacterData> members = team.Select(FindCharacter).Where(c => c != null).ToList();

        if (level == null || members.Count == 0 || LevelSystem.Instance == null ||
            !LevelSystem.Instance.PrepareLevel(level, members))
        {
            Log($"could not prepare {stage}");
            return false;
        }

        SceneManager.LoadScene("05_GameplayScene");
        return true;
    }

    private IEnumerator WaitForGameplay()
    {
        float t = 0f;
        while ((FindFirstObjectByType<CharacterSwitcher>() == null || FindFirstObjectByType<PlayerMovement>() == null) && t < 15f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.5f);
        Protect();
        StopAutopilot();
        autopilot = StartCoroutine(Autopilot());
    }

    private IEnumerator WaitForEnemies(int count, float timeout)
    {
        float t = 0f;
        while (FindObjectsByType<EnemyDataBinder>(FindObjectsSortMode.None).Length < count && t < timeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private void Switch(CharacterSwitcher switcher, int index, bool perfect)
    {
        if (switcher == null || index < 0 || index >= switcher.CharacterCount || index == switcher.ActiveCharacterIndex)
            return;

        switcher.ResetCooldown();
        if (perfect && switcher.Rewards != null)
            switcher.Rewards.OpenPerfectWindow(0.5f);

        switcher.SwitchTo(index);
        Cue("switch", 0.8f);
    }

    /// <summary>Switches and waits for the whole switch (retreat, window, merge: about 3 s) to end.</summary>
    private IEnumerator SwitchAndWait(CharacterSwitcher switcher, int index, bool perfect)
    {
        Switch(switcher, index, perfect);
        int guard = 0;
        yield return null;
        while (switcher != null && switcher.IsSwitching && guard++ < Fps * 5)
            yield return null;
        Log($"switch to {index} took {guard} frames");
    }

    /// <summary>Uses the active character's EX skill (cooldown cleared) and checks it fired.</summary>
    private IEnumerator FireSkill(ExSkillController ex)
    {
        if (ex == null) yield break;

        ResetExCooldowns(ex);
        ex.UseExSkill();
        bool fired = ex.CooldownRemaining > 0f;
        Log($"EX skill {(ex.CooldownCharacter != null ? ex.CooldownCharacter.Data.CharacterName : "?")} fired={fired}");
        if (fired) Cue("skill2", 0.9f);
        yield return null;
    }

    private int IndexOf(CharacterSwitcher switcher, string characterName)
    {
        var characters = typeof(CharacterSwitcher).GetField("characters", Any)?.GetValue(switcher) as GameObject[];
        if (characters == null) return -1;

        for (int i = 0; i < characters.Length; i++)
        {
            Character c = characters[i] != null ? characters[i].GetComponent<Character>() : null;
            if (c != null && c.Data != null && c.Data.CharacterName == characterName)
                return i;
        }

        return -1;
    }

    private int CounterIndex(CharacterSwitcher switcher)
    {
        var characters = typeof(CharacterSwitcher).GetField("characters", Any)?.GetValue(switcher) as GameObject[];
        if (characters == null || switcher.Rewards == null) return -1;

        for (int i = 0; i < characters.Length; i++)
        {
            Character c = characters[i] != null ? characters[i].GetComponent<Character>() : null;
            if (c != null && i != switcher.ActiveCharacterIndex && switcher.Rewards.CountersField(c))
                return i;
        }

        return -1;
    }

    private static void ResetExCooldowns(ExSkillController ex)
    {
        if (ex == null) return;

        if (typeof(ExSkillController).GetField("cooldowns", Any)?.GetValue(ex) is System.Collections.IDictionary dict)
        {
            foreach (object state in dict.Values)
                state.GetType().GetField("Remaining")?.SetValue(state, 0f);
        }
    }

    private static void Protect()
    {
        foreach (Character c in FindObjectsByType<Character>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Health h = c.GetComponent<Health>();
            if (h == null) continue;
            if (h.IsDead) h.Revive(1f);
            h.SetInvulnerable(100000f);
        }
    }

    private static void KillEnemies(bool includeBoss)
    {
        foreach (EnemyDataBinder enemy in FindObjectsByType<EnemyDataBinder>(FindObjectsSortMode.None))
        {
            if (!includeBoss && enemy.GetComponent<EnemyBoss>() != null)
                continue;

            Health h = enemy.GetComponent<Health>();
            if (h != null && !h.IsDead)
                h.TakeDamage(h.MaxHealth * 100f + 1e7f);
        }
    }

    private static void ClearProjectiles()
    {
        foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            if (p.IsHostileToPlayer) p.ReturnToPool();
    }

    private static void CloseRewardPopup()
    {
        foreach (RewardPopupUI popup in FindObjectsByType<RewardPopupUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (popup.IsOpen) popup.Close();
    }

    private void StopAutopilot()
    {
        if (autopilot != null) StopCoroutine(autopilot);
        autopilot = null;
        lastProjectilePos.Clear();
    }

    /// <summary>
    /// Steers the squad through PlayerMovement's own input (so the game's
    /// movement speed and arena clamping apply): drifts along a lazy path and
    /// steps away from incoming bullets.
    /// </summary>
    private IEnumerator Autopilot()
    {
        PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();
        CharacterSwitcher switcher = FindFirstObjectByType<CharacterSwitcher>();
        FieldInfo input = typeof(PlayerMovement).GetField("moveInput", Any);
        Camera cam = Camera.main;
        if (movement == null || switcher == null || input == null || cam == null) { Log("autopilot unavailable"); yield break; }

        float t = 0f;

        while (movement != null && switcher != null)
        {
            t += TrailerOverlay.Dt;
            GameObject active = switcher.ActiveCharacter;
            if (active == null) { yield return null; continue; }

            Vector2 pos = active.transform.position;
            float depth = Mathf.Abs(cam.transform.position.z - active.transform.position.z);

            // The playfield is the centre column of the screen; keep well inside it.
            Vector2 lo = cam.ViewportToWorldPoint(new Vector3(0.37f, 0.09f, depth));
            Vector2 hi = cam.ViewportToWorldPoint(new Vector3(0.63f, 0.48f, depth));
            float w = (hi.x - lo.x) * 0.5f, h = hi.y - lo.y;
            Vector2 home = new Vector2((lo.x + hi.x) * 0.5f + w * 0.8f * Mathf.Sin(t * 0.55f),
                                       lo.y + h * 0.35f + h * 0.25f * Mathf.Sin(t * 1.05f));

            // Danger field from hostile bullets (positions a moment ahead).
            var threats = new List<Vector2>();
            foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (!p.IsHostileToPlayer) continue;
                Vector2 now = p.transform.position;
                Vector2 v = lastProjectilePos.TryGetValue(p, out Vector2 prev) ? (now - prev) / TrailerOverlay.Dt : Vector2.zero;
                lastProjectilePos[p] = now;
                if ((now - pos).sqrMagnitude < 16f)
                    threats.Add(now + v * 0.2f);
            }

            Vector2 best = pos;
            float bestScore = float.MaxValue;
            for (int ring = 0; ring <= 2; ring++)
            {
                int dirs = ring == 0 ? 1 : 16;
                for (int d = 0; d < dirs; d++)
                {
                    float a = d * Mathf.PI * 2f / dirs;
                    Vector2 cand = pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (ring * 0.6f);
                    cand.x = Mathf.Clamp(cand.x, lo.x, hi.x);
                    cand.y = Mathf.Clamp(cand.y, lo.y, hi.y);

                    float danger = 0f;
                    foreach (Vector2 b in threats)
                        danger += 1f / ((cand - b).sqrMagnitude + 0.05f);

                    float score = danger + 0.6f * (cand - home).magnitude;
                    if (score < bestScore) { bestScore = score; best = cand; }
                }
            }

            Vector2 steer = Vector2.ClampMagnitude((best - pos) * 2.5f, 1f);
            if (steer.sqrMagnitude < 0.01f) steer = Vector2.zero;

            // Set after PlayerMovement.Update read the (empty) keyboard; FixedUpdate uses it next frame.
            input.SetValue(movement, steer);

            if (Time.frameCount % 30 == 0) Protect();
            if (Time.frameCount % 90 == 0)
                Log($"autopilot active={pos} timeScale={Time.timeScale:0.00} paused={(Slafurry.Systems.Pause.PauseSystem.Instance != null && Slafurry.Systems.Pause.PauseSystem.Instance.IsPaused)} switching={switcher.IsSwitching} threats={threats.Count}");

            yield return null;
        }
    }

    // ---- assets -----------------------------------------------------------------

    private static CharacterData FindCharacter(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:CharacterData", new[] { "Assets/_Game/01_Objects/Data/04_Characters" }))
        {
            var data = AssetDatabase.LoadAssetAtPath<CharacterData>(AssetDatabase.GUIDToAssetPath(guid));
            if (data != null && data.CharacterName == name)
                return data;
        }

        return null;
    }

    /// <summary>The Slafurry Studios banner (Assets/Editor/Trailer/SlafurryStudiosBanner.png), crisp pixels.</summary>
    private static Sprite StudioBanner() => EditorSprite("Assets/Editor/Trailer/SlafurryStudiosBanner.png");

    /// <summary>
    /// A banner imported as a Sprite (no power-of-two resize, Point filter):
    /// default texture import squashed 315x250 to 256x256 and blurred it.
    /// </summary>
    private static Sprite EditorSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    /// <summary>The Concept Wars banner (king art + title, Assets/Editor/Trailer/ConceptWarsBanner.png).</summary>
    private static Sprite TitleArt() => EditorSprite("Assets/Editor/Trailer/ConceptWarsBanner.png");

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault()
               ?? AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
