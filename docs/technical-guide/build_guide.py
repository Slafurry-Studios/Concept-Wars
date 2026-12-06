"""Builds Concept-Wars-Technical-Guide.pdf from the diagrams in shots/.

    python build_guide.py

Run from this folder. Imports manual_kit from the guidebook-style skill.
"""

import sys
from pathlib import Path

for _kit in (".claude/skills/guidebook-style/scripts",
             ".config/opencode/skills/guidebook-style/scripts"):
    if (Path.home() / _kit / "manual_kit.py").exists():
        sys.path.insert(0, str(Path.home() / _kit))
        break

import manual_kit as mk
from manual_kit import (H2, H2F, H3, P, bullets, chapter, code, figure, note,
                        steps, table)

HERE = Path(__file__).parent

mk.setup(
    title="Concept Wars",
    subtitle="Technical Guide",
    shots=str(HERE / "shots"),
    cover_image=str(HERE / "shots/01_main_menu.png"),
    series="Slafurry Studios · Internal",
    tagline=[
        "How the build is put together, from the boot scene",
        "to the Cloudflare Worker.",
    ],
    edition="1.0",
    date="December 2026",
    url="github.com/muhammadzaini213/ITKopter",
    author="Slafurry Studios",
    subject="Technical guide for the Concept Wars Unity project",
    out=str(HERE.parent / "Concept-Wars-Technical-Guide.pdf"),
)

story = mk.cover_and_front_matter([
    "<b>Concept Wars — Technical Guide</b><br/>Edition 1.0, December 2026",
    "This edition describes the project at commit <b>d01be5a</b> "
    "(6 December 2026), the state of the repository after the interface work of "
    "PR #93. It is the first edition; nothing has been withdrawn since.",
    "Figures 2.1 to 11.1 are drawn from the code and the asset files in the "
    "repository. The screen photographs are taken from "
    "<i>Marketing/itch/screenshots</i>, captured at 1920 × 1080 from the "
    "WebGL build and reused here as product reference.",
    "Unity 6000.3.25f1 · Universal Render Pipeline 17.3.0 · "
    "Input System 1.20.0. Built and deployed from GitHub Actions to itch.io.",
    "Produced by Slafurry Studios for the engineering team. "
    "Not a player-facing manual; it documents internal behaviour that "
    "may change without notice to players.",
])

# ---------------------------------------------------------------- 1
story += chapter(
    "1", "Introduction",
    "Concept Wars is a side-scrolling team battler: pick up to three Concept "
    "Spirits, clear waves of enemies, and spend what you earn on new ones. "
    "This guide documents the machinery behind that loop, not the loop itself.",
    "Before you begin",
)

story += [H2("What the game is")]
story += [P(
    "The player commands a team of <i>Concept Spirits</i> — characters built on "
    "an idea rather than a person, such as Box, Regu or EyaY. Each has a role "
    "(attacker, protector, support and four others), a damage type, and one EX "
    "skill. Battles are horizontal: the camera locks to a play area, the ground "
    "scrolls under the team in tiles, and enemies arrive in waves until a boss "
    "falls.",
)]
story += [P(
    "Around the battle sit the meta systems a live game needs: a gacha with a "
    "200-pull guarantee, a shop with daily conversion limits, energy that "
    "recovers over time, daily and weekly objectives, bundles, an inventory, a "
    "story campaign of eight chapters, and optional email login that carries "
    "progress between devices through a Cloudflare Worker.",
)]
story += [P(
    "The build is a Unity 6.3 project with no third-party framework beyond the "
    "packages listed in chapter 2. Everything that shapes play — characters, "
    "stages, enemies, rewards, banners, story — is a ScriptableObject asset "
    "under " + mk.code_inline("Assets/_Game/01_Objects/Data") + ", so a designer "
    "can tune the game without touching C#.",
)]

story += [H2("What this guide covers")]
story += [P(
    "The chapters follow the order in which a new engineer usually needs them. "
    "Chapters 2 and 3 get a machine from a fresh clone to a running boot scene. "
    "Chapters 4 to 8 describe the runtime systems. Chapters 9 to 11 cover the "
    "interface layer, the server and the release pipeline. Chapter 12 collects "
    "the failures that cost the most time, and the appendices hold reference "
    "tables that are easier to look up than to read.",
)]
story += [table([
    ["Part", "Chapters", "What it answers"],
    ["Foundation", "2 – 3", "How do I open, build and boot this project?"],
    ["State", "4 – 6", "Where does progress live, and what spends it?"],
    ["Play", "7 – 8", "How does a stage run, and how does story gate it?"],
    ["Interface", "9", "How is a screen assembled?"],
    ["Server and release", "10 – 11", "How does it reach players?"],
    ["Reference", "12 – C", "What does this error mean, and what is in the build?"],
], [1.1, 1.0, 3.4])]

story += [H2("How the code is organised")]
story += [P(
    "All game code lives under " + mk.code_inline("Assets/_Game/00_Scripts") + ", "
    "split by responsibility. " + mk.code_inline("Core") + " holds the base "
    "classes and the loading contract; " + mk.code_inline("Systems") + " holds "
    "the cross-cutting services (audio, save, pause, scene, localization); "
    + mk.code_inline("Game") + " holds the gameplay and meta systems, one "
    "numbered folder per domain; " + mk.code_inline("UI") + " holds the "
    "screens; " + mk.code_inline("Utils") + " holds pooling, game feel and helpers.",
)]
story += [code([
    "Assets/_Game/00_Scripts/",
    "  Core/        Abstract (Singleton, GameSystem, …), Interface",
    "  Systems/     Audio, Input, Loading, Localization, Pause, Save, Scene, VFX",
    "  Game/        00_Player … 13_Account  (numbered domains), _old",
    "  UI/          Components, Generic, HUD, Menu",
    "  Utils/       Attributes, GameFeel, Pool, UI, VFX",
    "  Manager/     ObjectiveManager",
    "  Trailer/     Trailer capture helpers",
])]
story += [P(
    "Namespaces mirror the folders for " + mk.code_inline("Core") + ", "
    + mk.code_inline("Systems") + " and " + mk.code_inline("Utils") + " — "
    + mk.code_inline("Slafurry.Systems.Save") + " and so on. The rule is "
    "deliberately broken in two places: code under " + mk.code_inline("Game/")
    + " and most of " + mk.code_inline("UI/") + " is in the global namespace. "
    "Match the file you are editing; do not add a namespace block to a global "
    "file, and do not remove one that is already there.",
)]

story += [H2("Conventions")]
story += [P(
    "Screen labels are printed in the manual as they appear in the build: "
    + mk.ui("Stage Select") + ", " + mk.ui("Claim") + ". Identifiers, file names "
    "and folders are set in monospace: " + mk.code_inline("PlayerSystem") + ", "
    + mk.code_inline("player.json") + ". Numbered steps are performed in order. "
    "Where a figure carries numbered markers, the numbers match the list under "
    "it.",
)]
story += bullets([
    "<b>NOTE</b> adds background you may want; <b>IMPORTANT</b> prevents lost "
    "time or a wrong result; <b>CAUTION</b> prevents data loss.",
    "Cross-references use numbers — “see section 4.6”, “Figure 3.2” — never "
    "“above” or “below”.",
    "Version numbers, rates and limits are quoted from the code or the asset "
    "that owns them. When they disagree with a design document, the code wins.",
    "The guide describes the build as it is. Features that exist in code but "
    "are not wired into a scene are called out as such.",
])

story += [note("warn",
    "There is no pull-request compile check. Nothing stops a broken C# file "
    "from being merged; the first automated compile is the deploy build in "
    "GitHub Actions. Run the batchmode compile in section 2.7 before you push.")]

# ---------------------------------------------------------------- 2
story += chapter(
    "2", "Project Setup and Toolchain",
    "A single Unity project, one assembly and a short list of packages. "
    "This chapter gets a fresh clone to a clean compile and explains the "
    "rules that keep it that way.",
    "Installation and orientation",
)

story += [H2("Requirements")]
story += [P(
    "The project is pinned by " + mk.code_inline("ProjectSettings/ProjectVersion.txt")
    + ". Install exactly that editor version; opening a newer one upgrades the "
    "asset serialization and produces a large, noisy diff.",
)]
story += [table([
    ["Component", "Version", "Why it matters"],
    ["Unity Editor", "6000.3.25f1", "Pinned. Unity 6.3 LTS."],
    ["Universal RP", "17.3.0", "Rendering; volumes and 2D lights."],
    ["Input System", "1.20.0", "The only input backend enabled."],
    ["Newtonsoft Json", "3.2.2", "Save files and cloud payloads."],
    ["Cinemachine", "2.10.7", "Camera follow and shake."],
    ["TextMeshPro", "built in", "Every label in the game."],
], [1.25, 0.85, 2.4])]
story += [P(
    "There is no Git LFS in this repository and none should be added: binary "
    "art, audio and scenes are stored as ordinary git blobs with "
    + mk.code_inline(".gitattributes") + " marking them binary. A clone is "
    "therefore complete after " + mk.code_inline("git clone") + "; no "
    + mk.code_inline("git lfs pull") + " step exists.",
)]

story += [H2("Where everything lives")]
story += [figure("fig_layout.png",
    "The content root and the parts that sit outside it. Only Assets/Editor is "
    "special to Unity; payments/ and .github/ are ordinary folders.",
    width=1.0)]
story += [P(
    "Five top-level folders matter. " + mk.code_inline("Assets/_Game") + " holds "
    "all game content: scripts, prefabs, art, audio, scenes and settings. "
    + mk.code_inline("Assets/_Vendor") + " holds third-party imports and is never "
    "edited. " + mk.code_inline("Assets/Editor") + " holds " + mk.code_inline(
    "BuildScript.cs") + ", the entry point the CI calls. "
    + mk.code_inline("payments/") + " holds the Cloudflare Worker (chapter 10). "
    + mk.code_inline(".github/workflows") + " holds the only workflow, the "
    "itch.io deploy (chapter 11).",
)]

story += [H2("One assembly, one namespace rule")]
story += [P(
    "The project has no " + mk.code_inline(".asmdef") + " files. Everything that "
    "is not under an " + mk.code_inline("Editor") + " folder compiles into "
    + mk.code_inline("Assembly-CSharp") + "; everything under one compiles into "
    + mk.code_inline("Assembly-CSharp-Editor") + ". Two consequences follow.",
)]
story += bullets([
    "Editor-only code must live in a folder named " + mk.code_inline("Editor")
    + ", or it will be referenced by runtime code and fail the player build.",
    "Any script can call any other script without an assembly reference. "
    "Compilation will never catch a layering mistake; only review will.",
])
story += [P(
    "Namespaces are described in section 1.3. A new file under "
    + mk.code_inline("Systems/") + " should declare "
    + mk.code_inline("Slafurry.Systems.<Area>") + "; a new file under "
    + mk.code_inline("Game/") + " should declare nothing at all.",
)]

story += [H2("Scenes and build settings")]
story += [P(
    "Scenes are numbered so their order in the Build Settings reads like a map. "
    "Thirteen are enabled, " + mk.code_inline("00_Boot") + " through "
    + mk.code_inline("12_ObjectiveMenu") + ". The boot scene is index 0 and is "
    "therefore the scene a player build starts in.",
)]
story += [table([
    ["Scene", "Purpose"],
    ["00_Boot", "Persistent systems; never unloaded"],
    ["01_MainMenu", "Hub: profile, currencies, navigation"],
    ["02_GachaMenu", "Banners, pull, reveal"],
    ["03_CharacterMenu", "Roster, team, upgrades"],
    ["04_StageSelectMenu", "Stage list, energy cost, team check"],
    ["05_GameplayScene", "Stage battles and story battles"],
    ["06_ShopMenu", "Coin shop and conversion"],
    ["07_TopupMenu", "Real-money bundles"],
    ["08_ProfileMenu", "Name, account, cloud save"],
    ["09_SettingsMenu", "Audio, language, display"],
    ["10_StoryMenu", "Chapter list"],
    ["11_StoryScene", "Dialogue"],
    ["12_ObjectiveMenu", "Daily, weekly, monthly, achievements"],
], [1.5, 3.0])]
story += [P(
    "Disabling a scene removes it from player builds even though the asset stays "
    + " on disk and the editor can still open it. If a scene “does not load” in a "
    "build, check " + mk.code_inline("ProjectSettings/EditorBuildSettings.asset")
    + " before reading any C#.",
)]

story += [H2("Input")]
story += [P(
    "The player settings use Input System only (" + mk.code_inline(
    "activeInputHandler: 1") + "). Actions are defined in "
    + mk.code_inline("Assets/_Game/05_Settings/Input/Main Input.inputactions")
    + " and generated into " + mk.code_inline("Main Input.cs") + ". After editing "
    "an action in the editor, regenerate the C# wrapper; a renamed action that "
    "is not regenerated compiles but reads zero.",
)]
story += [P(
    "Gameplay movement does not go through the " + mk.code_inline("Controls")
    + " facade. " + mk.code_inline("PlayerMovement") + " polls "
    + mk.code_inline("Keyboard.current") + " directly, and the facade has no "
    "call sites outside " + mk.code_inline("InputHub.cs") + ". Treat "
    + mk.code_inline("Controls") + " as available, not as the established "
    "pattern.",
)]

story += [H2("Verifying a change")]
story += [P(
    "Run the editor in batchmode with the project path. The command opens the "
    "project, reimports what changed, compiles every assembly and exits. A pass "
    "is exit code 0, the line “Exiting batchmode successfully” in the log, and "
    "no line containing “error CS”.",
)]
story += [code([
    "~/Unity/Hub/Editor/6000.3.25f1/Editor/Unity \\",
    "  -batchmode -nographics -quit \\",
    "  -projectPath \"$PWD\" -logFile /tmp/unity-compile.log",
    "",
    "grep -n \"error CS\" /tmp/unity-compile.log",
    "grep -q \"Exiting batchmode successfully\" /tmp/unity-compile.log && echo OK",
])]
story += [P(
    "The first run on a fresh clone takes several minutes because the Library "
    "folder is built from scratch. Later runs take under a minute. Batchmode "
    "verifies compilation only; anything that depends on play mode — spawning, "
    "scene transitions, the boot order — still needs the editor with "
    + mk.code_inline("00_Boot") + " open.",
)]
story += [note("tip",
    "There are no C# tests. " + mk.code_inline("com.unity.test-framework")
    + " is installed but no test assembly exists, so do not go looking for a "
    "suite to run. The only Python script in the repository, "
    + mk.code_inline("scripts/test_state.py") + ", belongs to removed Drive "
    "tooling and does not test the game.")]

story += [H2("Version control")]
story += bullets([
    "Commit the " + mk.code_inline(".meta") + " file with every new asset. A "
    "missing meta file means a new GUID on the next machine and broken "
    "references.",
    "Never hand-edit a GUID. Move assets in the editor so references follow.",
    "Scenes and assets are serialized as text with visible meta files. Two "
    "people editing one scene will conflict; the merge driver referenced by "
    + mk.code_inline(".gitattributes") + " is UnityYAMLMerge, which is not "
    "configured on a fresh machine.",
    mk.code_inline("*.csproj") + " and " + mk.code_inline("*.sln") + " are "
    "generated by the editor and ignored. The tracked solution files are the "
    "two " + mk.code_inline(".slnx") + " files; do not add generated projects "
    "to a commit.",
    "A working tree often shows modified files under " + mk.code_inline(
    "_Vendor") + " after opening the project. Do not commit that churn.",
])

# ---------------------------------------------------------------- 3
story += chapter(
    "3", "Boot Lifecycle and Core Architecture",
    "Every system in the game is a singleton with a two-phase start. "
    "Understanding the order — and what happens when an object arrives late — "
    "explains most “it works in the editor but not in a build” reports.",
    "Core architecture",
)

story += [H2("The base classes")]
story += [P(
    "Four types carry the whole project. " + mk.code_inline("Singleton<T>")
    + " is the root: on " + mk.code_inline("Awake") + " it assigns "
    + mk.code_inline("Instance") + " and registers itself with "
    + mk.code_inline("LoadingSystem") + ". It declares an abstract coroutine "
    + mk.code_inline("Initialize()") + " and an abstract "
    + mk.code_inline("PostInitialize()") + ", plus a virtual "
    + mk.code_inline("Priority") + ".",
)]
story += [figure("fig_lifecycle.png",
    "The base-class map. GameSystem adds persistence; LocalSingleton does not; "
    "Manager is a different contract and currently has no usable base.",
    width=1.0)]
story += [P(
    mk.code_inline("GameSystem<T>") + " is a " + mk.code_inline("Singleton<T>")
    + " that calls " + mk.code_inline("DontDestroyOnLoad") + ". Use it for "
    "anything that must survive a scene change: audio, save, pause, scene "
    "loading, and all the gameplay and meta systems. "
    + mk.code_inline("LocalSingleton<T>") + " has the same "
    + mk.code_inline("Instance") + " convenience but dies with its scene; use it "
    "for a controller that belongs to one screen.",
)]
story += [P(
    mk.code_inline("Manager") + " is a third contract for a session "
    "coordinator: it registers with " + mk.code_inline("GameManager") + " in "
    + mk.code_inline("PostInitialize") + ". " + mk.code_inline("GameManager")
    + " does not exist in this build, so a new " + mk.code_inline("Manager")
    + " subclass will not compile until one is added. Nothing derives from it "
    "today; " + mk.code_inline("ObjectiveManager") + ", despite the name, is a "
    + mk.code_inline("Singleton<T>") + ".",
)]
story += [table([
    ["Base", "Lifetime", "Use for"],
    ["Singleton<T>", "Scene", "Plain scene controller that still wants .Instance"],
    ["GameSystem<T>", "Whole app", "Services and meta systems that span scenes"],
    ["LocalSingleton<T>", "Scene", "Per-screen controller with .Instance"],
    ["Manager", "Session", "Not usable until GameManager exists"],
], [1.1, 0.85, 3.0])]

story += [H2("The boot sequence")]
story += [P(
    "Boot has five phases and one invariant: no " + mk.code_inline(
    "PostInitialize") + " runs before every " + mk.code_inline("Initialize")
    + " has finished. That is what makes " + mk.code_inline("PostInitialize")
    + " the first safe place to touch another system.",
)]
story += [figure("fig_boot_sequence.png",
    "The five phases of a boot, and the one-frame batch used for objects that "
    "register after the first pass.",
    width=1.0)]
story += steps([
    "Unity calls " + mk.code_inline("Awake") + " on every root object in "
    + mk.code_inline("00_Boot") + ". Each singleton sets its "
    + mk.code_inline("Instance") + " and calls "
    + mk.code_inline("LoadingSystem.Instance.Register(this)") + ".",
    mk.code_inline("LoadingSystem.Start()") + " snapshots the registry, sorts it "
    "by " + mk.code_inline("Priority") + " ascending, and begins the sequence. "
    "Only " + mk.code_inline("AccountSystem") + " overrides the priority, at "
    "−100; everything else shares 0.",
    "Each object's " + mk.code_inline("Initialize()") + " runs as a coroutine, "
    "one object at a time. Progress reaches 0.8 across the list. A single "
    "object that takes longer than 10 seconds is logged and abandoned so one "
    "bad system cannot hang the game.",
    "Only after the last " + mk.code_inline("Initialize()") + " does the first "
    + mk.code_inline("PostInitialize()") + " run. Systems subscribe to each "
    "other's events here, and null-check " + mk.code_inline("Instance") + " "
    "because a system may not be in the scene.",
    mk.code_inline("OnLoadingComplete") + " fires and progress jumps to 1. "
    + mk.code_inline("BootstrapLoader") + " can now open the first scene.",
])

story += [H2("What sits in the boot scene")]
story += [P(
    mk.code_inline("00_Boot") + " contains no gameplay. It holds one root "
    "GameObject per persistent system, plus three grouped roots that collect "
    "scene furniture. The list below is the current content; a new system is "
    "added as its own root object rather than parented to an existing one.",
)]
story += [table([
    ["Root object", "Script", "Role"],
    ["LoadingSystem", "LoadingSystem", "Registry and boot order. Must exist first."],
    ["LocalizationSystem", "LocalizationSystem", "Language tables and the Localize facade."],
    ["AudioSystem", "AudioSystem", "Mixer, music player, SFX player."],
    ["SaveSystem", "SaveSystem", "JSON files on disk and raw read/write for the cloud."],
    ["SceneLoader", "SceneLoader", "Async loads and the SceneSystem facade."],
    ["PauseSystem", "PauseSystem", "Keyed pause set."],
    ["AccountSystem", "AccountSystem", "Login, cloud save, sync. Priority −100."],
    ["Player · Currency · Energy · Gacha · Level · Reward · Shop · Bundle · "
     "Inventory · Story · Objective", "GameSystem<T>", "Meta and gameplay systems."],
    ["VFXSystem", "VFXSystem", "Pooled effects; the VFX facade."],
    ["====== BOOT ======", "BootstrapLoader", "Decides the first scene to open."],
    ["====== SETUP ======", "EventSystem, light", "Scene furniture."],
    ["====== UI ======", "Start, background, overlay", "Transition cover."],
], [1.9, 1.2, 2.6])]
story += [note("warn",
    mk.code_inline("InputHub") + " and its " + mk.code_inline("Controls")
    + " facade are referenced by name but sit in no scene. Until the component "
    "is added to a boot root object, any call through "
    + mk.code_inline("Controls") + " throws a null reference.")]

story += [H2("Late registration")]
story += [P(
    "An object created after the boot snapshot — a prefab instantiated in a "
    "later scene, or a system that only exists in gameplay — does not join the "
    "first pass. " + mk.code_inline("LoadingSystem") + " queues it and runs the "
    "same two phases one frame later, still ordered by priority. The batch is "
    "what keeps the invariant true for objects that arrive together.",
)]
story += [P(
    "The practical rule for a new system: do not read another system's state in "
    + mk.code_inline("Initialize()") + ". If the other system is late, its "
    + mk.code_inline("Instance") + " may be null, or worse, set but not yet "
    "initialized. Move the read into " + mk.code_inline("PostInitialize()")
    + " and guard it.",
)]

story += [H2("Static facades")]
story += [P(
    "Seven static classes hide the singleton lookups for the calls made most "
    "often. Prefer them in new code; they are null-safe where a scene teardown "
    "can run after the target is gone.",
)]
story += [table([
    ["Facade", "Backed by", "Examples"],
    ["Audio", "AudioSystem", "Audio.PlayMusic, Audio.PlaySFX2D"],
    ["Save", "SaveSystem", "Save.To, Save.From, Save.Exists"],
    ["Pause", "PauseSystem", "Pause.On(\"GameplayMenu\")"],
    ["SceneSystem", "SceneLoader", "SceneSystem.Load(sceneReference)"],
    ["Localize", "LocalizationSystem", "Localize.Text(key)"],
    ["VFX", "VFXSystem", "VFX.Play(effect, position)"],
    ["Controls", "InputHub", "No call sites yet; see section 2.5"],
], [1.0, 1.2, 2.9])]

story += [H2("Scene loading")]
story += [figure("fig_scene_flow.png",
    "Scene navigation. The gameplay scene is reached from the stage list and "
    "from a story battle segment; every menu returns to 01_MainMenu.",
    width=1.0)]
story += [P(
    "Every load goes through " + mk.code_inline("SceneSystem.Load")
    + ". It accepts a scene name, but new code should pass a "
    + mk.code_inline("SceneReference") + " asset so a renamed scene is caught "
    "in the inspector rather than at run time. The loader sets " + mk.code_inline("allowSceneActivation = false")
    + ", reports progress up to 0.9 as a fraction of 1, then activates the "
    "scene. Holding activation at the end is what lets the loading screen "
    "finish its fade before the new scene appears.",
)]
story += [P(
    "A second load request while one is in flight is logged and ignored. Code "
    "that chains two loads — leave a story battle, then open the story scene — "
    "must wait for " + mk.code_inline("OnSceneLoadCompleted") + " or the second "
    "request is dropped.",
)]

story += [H2("Pause")]
story += [P(
    "Pause is not a boolean. " + mk.code_inline("PauseSystem") + " keeps a set "
    "of string keys; the game is paused while the set is non-empty. "
    + mk.code_inline("Pause.On(key)") + " adds a key and "
    + mk.code_inline("Pause.Off(key)") + " removes it, so a menu and a dialogue "
    "can both hold pause without one resuming over the other.",
)]
story += [P(
    "The default key is " + mk.code_inline("\"Global\"") + ". Real keys in the "
    "code are " + mk.code_inline("\"GameplayMenu\"") + " and "
    + mk.code_inline("\"Dialog\"") + ". Use a new key per owner, and always "
    "remove it in " + mk.code_inline("OnDisable") + " or "
    + mk.code_inline("OnDestroy") + "; a forgotten key pauses the game forever "
    "and is invisible in the inspector.",
)]

# ---------------------------------------------------------------- 4
story += chapter(
    "4", "Data and the Save Model",
    "Characters, stages, enemies, rewards and banners are assets; progress is "
    "seven JSON files. This chapter describes both halves and the rules that "
    "keep a save readable across releases.",
    "Content pipeline",
)

story += [H2("ScriptableObject data")]
story += [P(
    "Every tunable thing is an asset created from the Project window. The base "
    "reward type, " + mk.code_inline("RewardData") + ", carries a rarity and an "
    "icon; " + mk.code_inline("CharacterData") + ", "
    + mk.code_inline("CurrencyRewardData") + " and " + mk.code_inline("ItemData")
    + " derive from it. That is what lets one list of rewards cover a character, "
    "a pile of gems and an item without special cases in the grant code.",
)]
story += [table([
    ["Asset type", "Folder under 01_Objects/Data", "Owns"],
    ["CharacterData", "04_Characters/{Type}/", "Stats, role, type, EX skill, rarity"],
    ["LevelData", "06_Level/Stages/", "Parts, waves, rewards, toasts, music"],
    ["EnemyData", "11_Enemy/{Bosses,Minions}/", "Health, movement, shooting, tint"],
    ["GachaData", "07_Gacha/", "Cost, rates, pity, entries, featured unit"],
    ["ShopData", "09_Shop/", "Coin offers, conversion offers, limits"],
    ["BundleData", "08_Bundle/", "Real-money products and their contents"],
    ["ItemData", "05_Items/", "Inventory items"],
    ["StoryData", "10_Story/Main/", "Segments, first-clear reward, next chapter"],
    ["ObjectiveDatabase", "12_Objective/", "All objectives: period, type, target, reward"],
], [1.1, 1.6, 2.4])]
story += [P(
    "Assets cross-reference each other by direct reference, not by id. A stage "
    "points at its " + mk.code_inline("LevelPartData") + " array, a banner "
    "points at its " + mk.code_inline("CharacterData") + ", and the character "
    "database points at every character. Renaming an asset therefore breaks "
    "nothing; renaming an <i>id field</i> breaks saves — see section 4.4.",
)]

story += [H2("Save files and their owners")]
story += [P(
    "One JSON file per system, written by " + mk.code_inline("SaveSystem")
    + " with Newtonsoft at " + mk.code_inline("Application.persistentDataPath")
    + ". Each file is owned by exactly one " + mk.code_inline("GameSystem")
    + "; no other code should write it.",
)]
story += [figure("fig_save_map.png",
    "The seven save files, their owning systems and the fields each one keeps.",
    width=1.0)]
story += [table([
    ["File", "Owner", "Written when"],
    ["player.json", "PlayerSystem", "Name, EXP, roster, upgrades, clears"],
    ["currency.json", "CurrencySystem", "Coins or gems change"],
    ["energy.json", "EnergySystem", "Spend, regen tick, app pause and quit"],
    ["gacha.json", "GachaSystem", "A pull commits"],
    ["shop.json", "ShopSystem", "A purchase or conversion"],
    ["objectives.json", "ObjectiveSystem", "Progress or a claim"],
    ["account.json", "AccountSystem", "Login, sync, revision"],
], [1.0, 1.3, 2.6])]
story += [P(
    "Only seven files exist. " + mk.code_inline("InventorySystem") + ", "
    + mk.code_inline("BundleSystem") + " and " + mk.code_inline("StorySystem")
    + " keep no file of their own: inventory items live inside "
    + mk.code_inline("player.json") + ", bundle ownership is derived from "
    "purchases and the completed set, and story progress is a set of ids in the "
    "player file. A new system that needs state should follow the same "
    "pattern and own one file.",
)]

story += [H2("What player.json holds")]
story += [P(
    mk.code_inline("PlayerSaveData") + " is the source of truth for progression. "
    "Everything else in a save is a cache of one subsystem that can be rebuilt "
    "from the player file plus the assets — with the exception of currencies, "
    "energy and pity, which are stored on their own.",
)]
story += [table([
    ["Field", "Type", "Meaning"],
    ["playerName", "string", "Chosen display name, max 15 characters"],
    ["hasChosenName", "bool", "False until the naming step is done"],
    ["playerExp", "int", "Account XP; the level is derived from it"],
    ["ownedCharacterIds", "list", "Roster. Order is not significant"],
    ["characterProgressions", "list", "Per-character level and affection points"],
    ["completedLevelIds", "set", "Stages, story chapters and feature flags"],
    ["lastTeamCharacterIds", "list", "Last team, restored on the stage list"],
    ["showcaseCharacterId", "string", "Profile display unit"],
    ["inventoryItems", "list", "Item id and count"],
], [1.55, 0.7, 3.0])]

story += [H2("The completed set")]
story += [P(
    mk.code_inline("completedLevelIds") + " is a single set that holds more than "
    "its name suggests: stage ids, story chapter ids, and boolean flags such as "
    + mk.code_inline("tutorial_done") + ", "
    + mk.code_inline("tutorial_stage_select") + " and "
    + mk.code_inline("unlock_gacha") + ". A story chapter and a stage share the "
    "same namespace, so an id must be unique across both.",
)]
story += [P(
    "Ids are written to disk and, for a logged-in player, uploaded to the "
    "server. They are permanent. Renaming a stage, a chapter or a tutorial flag "
    "after a release silently re-locks content for everyone who had it, and "
    "re-grants first-clear rewards when they clear it again. Add a new id and "
    "keep the old one in the legacy list instead.",
)]

story += [H2("The EXP curve")]
story += [P(
    "The account level is derived from " + mk.code_inline("playerExp") + ". The "
    "first level needs 100 EXP, and each later requirement is the previous one "
    "× 1.5, rounded up: 100, 150, 225, 338 and so on. A stage grants its "
    + mk.code_inline("ExpReward") + " once, and twice that on a first clear. "
    "Character affection uses the same shape with a base of 100 and a factor "
    "of 2.",
)]
story += [P(
    "Character levels do not use EXP. An upgrade costs Coins, Dust and the "
    "unit's own Engram, each a base plus a per-level step set on the "
    + mk.code_inline("CharacterData") + " asset. A successful upgrade also "
    "grants the account " + mk.code_inline("15 + 5 × new level") + " EXP, so "
    "raising a unit to level 2 gives 25. The constants are " + mk.code_inline("BaseExpRequired") + ", "
    + mk.code_inline("FirstClearExpMultiplier") + ", "
    + mk.code_inline("UpgradeExpBase") + " and "
    + mk.code_inline("UpgradeExpPerLevel") + " in " + mk.code_inline(
    "PlayerSystem") + "; change them there, never in a save.",
)]

story += [H2("The save API")]
story += [P(
    "Callers use the static facade. The file name omits the extension, and the "
    "generic type is the payload class.",
)]
story += [code([
    "Save.To(data, \"player\");              // writes player.json",
    "var data = Save.From(\"player\", new PlayerSaveData());",
    "bool exists = Save.Exists(\"player\");",
    "",
    "string json = SaveSystem.Instance.ReadRaw(\"player\");",
    "SaveSystem.Instance.WriteRaw(\"player\", json);",
    "SaveSystem.Instance.BlockSaves();  // during a cloud restore",
    "SaveSystem.Flush();                 // WebGL: flush IndexedDB now",
])]
story += [P(
    "Writes are synchronous on desktop and console, and go through a pending-"
    "write buffer on WebGL. " + mk.code_inline("Flush()") + " is a no-op "
    "everywhere else. " + mk.code_inline("BlockSaves()") + " exists so that a "
    "cloud restore can replace files without the systems immediately writing "
    "their old state back over it; forgetting to unblock leaves the session "
    "unable to save.",
)]

story += [H2("WebGL uses a fixed folder")]
story += [P(
    "On WebGL, " + mk.code_inline("Application.persistentDataPath") + " is "
    + mk.code_inline("/idbfs/<hash of the page URL>") + ". Every itch.io upload "
    "gets a new URL, so the hash changes and the game would start from an empty "
    "save after each deploy. " + mk.code_inline("SaveSystem") + " therefore "
    "writes to " + mk.code_inline("/idbfs/ConceptWars") + " on WebGL and copies "
    "saves out of the old hashed folder the first time it runs.",
)]
story += [note("caution",
    "Some browsers give an embedded game temporary storage and delete it when "
    "the page closes. The build detects this through a JavaScript bridge "
    "(" + mk.code_inline("PersistentStorage_IsTemporary") + ") and says so; for "
    "those players the cloud save is the only save. Do not assume the local "
    "file survives an itch.io session.")]

# ---------------------------------------------------------------- 5
story += chapter(
    "5", "Rewards and Meta Systems",
    "Every payout in the game goes through one grant path, and every currency "
    "has one owner. This chapter follows a reward from the caller to the file "
    "it lands in.",
    "Meta systems",
)

story += [H2("The reward pipeline")]
story += [figure("fig_reward_dispatch.png",
    "One entry point for three kinds of reward, and the boundary of the "
    "system's responsibility: it grants, it does not spend.",
    width=1.0)]
story += [P(
    mk.code_inline("RewardSystem") + " takes a list of "
    + mk.code_inline("RewardGrantRequest") + " — a reward asset and an amount — "
    "and returns one " + mk.code_inline("RewardGrantResult") + " per request, "
    "with a success flag and a message. Callers present the results; the system "
    "never opens UI itself.",
)]
story += [table([
    ["Reward type", "Granted through", "Notes"],
    ["CurrencyRewardData", "CurrencySystem.AddCoins / AddGems", "Gems and coins are separate balances"],
    ["CharacterData", "PlayerSystem", "New unit, or dust plus engram if owned"],
    ["ItemData", "InventorySystem", "Counted inside player.json"],
], [1.2, 1.9, 2.3])]
story += [P(
    "Atomicity belongs to the caller. The gacha validates the whole batch, "
    "spends gems, then grants; a failed grant is logged and no refund is "
    "implemented. Bundles and objectives check " + mk.code_inline(
    "CanGrantRewards") + " before spending anything. If you add a sink, do the "
    "same: validate, spend, grant.",
)]

story += [H2("Currency")]
story += [P(
    "Two balances, both in " + mk.code_inline("currency.json") + ": coins, "
    "earned in play, and gems, bought or awarded. "
    + mk.code_inline("CurrencySystem") + " exposes add, spend and a change "
    "event. Nothing else should write the file. A spend returns false when the "
    "balance is short; callers are expected to check before they build a "
    "confirmation dialog, not after.",
)]

story += [H2("Energy")]
story += [P(
    "Energy gates how many stages a session can play. The maximum is 120 and "
    "one point returns every 5 minutes, computed from "
    + mk.code_inline("lastRegenUtcTicks") + " so time passes while the game is "
    "closed. The system exposes " + mk.code_inline("TimeUntilNextEnergy") + " and "
    + mk.code_inline("TimeUntilFull") + " for the HUD.",
)]
story += [P(
    "The energy file is marked <i>volatile</i> for cloud sync: it is uploaded "
    "with the rest, but a difference between cloud and device is never treated "
    "as a conflict worth asking the player about. Offline regen therefore "
    "reconciles quietly on the next load.",
)]

story += [H2("Inventory")]
story += [P(
    "Items are stored as id and count inside the player file, so the inventory "
    "survives a cloud restore with the rest of progression. "
    + mk.code_inline("InventorySystem") + " is the only writer; a reward that "
    "adds an item goes through it rather than editing the player save.",
)]

story += [H2("Shop")]
story += [P(
    mk.code_inline("ShopSystem") + " serves two kinds of offer: coin purchases "
    "of items or characters, and conversions that trade one currency or item "
    "for another. Conversion limits are per day and per offer, keyed by the "
    "offer's " + mk.code_inline("Key") + ", and stored with the local date in "
    + mk.code_inline("shop.json") + ". When the date changes the counters reset "
    "— a device clock moved backwards can therefore re-enable today's "
    "conversions; that is accepted.",
)]
story += [P(
    "Purchases raise " + mk.code_inline("OnItemPurchased") + " and conversions "
    "raise " + mk.code_inline("OnConversionCompleted") + ". "
    + mk.code_inline("StorySystem") + " and the menu tutorial listen to the "
    "first; the shop screen listens to the second to refresh. Keep the events as the contract between shop and everything else.",
)]

story += [H2("Bundles")]
story += [P(
    "A bundle is a real-money product: an id, a price in the server catalogue, "
    "and a list of rewards. The client never sends a price — it sends the "
    "product id to the Worker, which reads the amount from its own catalogue "
    "(chapter 10). When a purchase is claimed, the reward list is granted "
    "through the same " + mk.code_inline("RewardSystem") + " path as everything "
    "else.",
)]
story += [note("tip",
    "When adding a reward to a bundle, add it to the bundle asset rather than "
    "hard-coding a grant in the claim handler. The claim handler only needs to "
    "know which bundle was bought.")]

# ---------------------------------------------------------------- 6
story += chapter(
    "6", "Gacha and Economy",
    "The gacha is the most regulated system in the build: published rates, a "
    "hard pity, a featured unit and a duplicate rule. Read this chapter before "
    "touching a banner or a price.",
    "Economy",
)

story += [H2("A pull, step by step")]
story += [figure("fig_gacha_pipeline.png",
    "Six steps from a button press to a reveal. Nothing is saved until the "
    "grant has succeeded.",
    width=1.0)]
story += steps([
    "<b>Validate.</b> The banner has an id, a cost of zero or more, at least one "
    "entry, rates that sum to 100, a pity rarity that exists among the entries, "
    "and — if a featured unit is set — a UR entry to point at.",
    "<b>Price.</b> The cost is " + mk.code_inline(
    "round(gachaCost × pulls × (1 − discount / 100))") + ". The gem balance is "
    "checked against that total before any roll happens.",
    "<b>Roll.</b> The pity counter increments first. At the threshold the pity "
    "rarity is forced and the counter resets; otherwise a rarity is rolled from "
    "the rates and an entry of that rarity is picked.",
    "<b>Featured.</b> A UR result has a 50% chance of being the featured unit; "
    "otherwise every UR entry is equally likely. The same split applies to a "
    "pity result, so pity guarantees a UR, not the featured unit.",
    "<b>Duplicates.</b> A character already owned, or repeated inside the same "
    "ten-pull, becomes dust and an engram instead of a second unit.",
    "<b>Commit.</b> " + mk.code_inline("CanGrantRewards") + ", then spend, then "
    "grant. Only after a successful grant is the pity counter written to "
    + mk.code_inline("gacha.json") + " and " + mk.code_inline("OnPullCompleted")
    + " raised.",
])
story += [P(
    "The order matters. Writing pity before granting would charge a player for "
    "a pull whose rewards failed; spending before validating would lose gems "
    "on a malformed banner. Both mistakes have happened in gacha code "
    "elsewhere, which is why the sequence is spelled out in the system.",
)]

story += [H2("Rates and pity")]
story += [P(
    "The three shipped banners — Artificial Order, Regulation Protocol and "
    "Arcane Impossibility — use the same published table. An entry can also pay "
    "a random amount from an interval (2 to 4 of one item, 500 to 1,000 of "
    "another on Artificial Order), so “identical rates” does not mean identical "
    "value.",
)]
story += [table([
    ["Rarity", "Rate", "Meaning"],
    ["N", "50%", "Common; the bulk of a pull"],
    ["R", "30%", "Uncommon"],
    ["SR", "18%", "Rare"],
    ["UR", "2%", "The banner unit or an off-banner UR"],
], [0.8, 0.6, 3.2])]
story += [table([
    ["Setting", "Value", "Where"],
    ["Cost per pull", "160 gems", "GachaData.gachaCost"],
    ["Multi pull", "10", "GachaData.multiPullCount"],
    ["Hard pity", "200 pulls", "GachaData.pityThreshold"],
    ["Pity rarity", "UR", "GachaData.pityRarity"],
    ["Featured chance on UR", "50%", "GachaSystem.FeaturedChance"],
], [1.4, 0.9, 2.2])]
story += [P(
    "Pity is stored per banner id, not per account, so a new banner starts at "
    "zero. A natural UR resets the counter as well, which makes the number "
    "“pulls since the last UR” rather than “pulls since the last paid pity”. "
    "The banner description shown to players must match that wording.",
)]

story += [H2("Validation rules")]
story += [P(
    "A banner that fails validation throws no exception and rolls nothing; it "
    "logs a message and the pull button does nothing. The checks are: rates sum "
    "to exactly 100, at least one entry per configured rarity used by pity, the "
    "pity rarity is present, the featured reward is one of the UR entries, and "
    "the cost is not negative. Add a new check in the validator rather than in "
    "the roll, so the editor can report it before a build.",
)]

story += [H2("The economy in one table")]
story += [table([
    ["Flow", "Source", "Sink"],
    ["Coins", "Stage clears, objectives, shop conversion", "Shop items, upgrades"],
    ["Gems", "Objectives, first clears, top-up bundles", "Gacha pulls"],
    ["Energy", "Regeneration, bundles", "Starting a stage"],
    ["Dust / Engrams", "Duplicate characters", "Conversion shop"],
], [1.1, 2.2, 2.0])]
story += [P(
    "Designers tune prices in assets, not in code: " + mk.code_inline(
    "GachaData") + " for pulls, " + mk.code_inline("ShopData") + " for shop "
    "offers, " + mk.code_inline("BundleData") + " for real-money products and "
    "the Worker's " + mk.code_inline("catalog.json") + " for what the server "
    "charges. The client price and the server price are independent; the "
    "server is authoritative for money.",
)]
story += [note("warn",
    "Never take a price from the client. The order endpoint accepts a product "
    "id only. If a new product is added to the game but not to "
    + mk.code_inline("catalog.json") + ", the Worker refuses the order — which "
    "is the correct failure, not a bug to work around in the client.")]

# ---------------------------------------------------------------- 7
story += chapter(
    "7", "Stages, Enemies and Combat",
    "A stage is a list of parts, a part is a list of waves, and a hit passes "
    "through seven steps before it reaches a health bar. This chapter follows "
    "all three.",
    "Gameplay",
)

story += [H2("Level data")]
story += [P(
    mk.code_inline("LevelData") + " owns everything a stage needs: an id, a "
    "name, an optional previous level for unlocking, an array of "
    + mk.code_inline("LevelPartData") + ", a reward list and reward entries with "
    "amounts, an energy cost, a time limit (180 s by default), battle toasts, "
    "boss intro toasts and music. The stage list builds "
    "itself from these assets, so a new stage is a new asset plus an entry in "
    "the menu, not a new scene.",
)]
story += [P(
    "Unlocking is a chain: a level with no previous level is open from the "
    "start, otherwise it opens when its predecessor's id is in the completed "
    "set. The same set also holds story chapter ids — see section 4.4 for why "
    "that matters when naming.",
)]
story += [table([
    ["Field", "Effect"],
    ["levelParts", "Ordered parts; each has an area prefab and its waves"],
    ["levelRewards / rewardEntries", "Icons and amounts granted on clear"],
    ["battleToasts", "Speaker lines shown during the fight, timed from start"],
    ["bossIntroToasts", "Lines shown when the first boss appears"],
    ["EnemyStatMultiplier", "Scales every enemy in the stage"],
], [1.5, 3.3])]

story += [H2("The team and switching")]
story += [P(
    "A team holds one to three characters. Duplicate ids are rejected when the "
    "team is assembled, and the first slot is active at spawn. Switching is "
    "handled by " + mk.code_inline("CharacterSwitcher") + ", which runs its own "
    "cooldown and gives the incoming unit a short window of invulnerability.",
)]
story += [table([
    ["Constant", "Value", "Effect"],
    ["switchCooldown", "5 s", "Minimum time between swaps"],
    ["switchInInvulnerability", "0.35 s", "I-frames on a normal swap"],
    ["forcedSwapInvulnerability", "1.2 s", "I-frames when a unit is forced out"],
    ["spread / merge duration", "0.35 s", "Visual separation and join"],
], [1.7, 0.8, 2.4])]
story += [P(
    "Switching also feeds the reward loop: a tag-in, a perfect switch and a "
    "counter each have their own bonus, collected through "
    + mk.code_inline("SwitchRewards") + ", which raises its own static events "
    "(" + mk.code_inline("PerfectSwitchPerformed") + ", "
    + mk.code_inline("CounterTagInPerformed") + ") for anything that wants to "
    "react.",
)]

story += [H2("Waves")]
story += [P(
    "The play area scrolls two ten-unit tiles and recycles them. "
    + mk.code_inline("EnemyWaveManager") + " walks the current part's waves, "
    "waits " + mk.code_inline("delayBetweenWaves") + " between waves and "
    + mk.code_inline("delayBetweenParts") + " between parts, and reports "
    "progress to the wave bar and its title. A wave completes when every "
    + mk.code_inline("Health") + " in its container is dead.",
)]
story += [P(
    "Enemies are data-driven. " + mk.code_inline("EnemyDataBinder") + " runs at "
    "execution order −100, before the movement, shooter and lifecycle "
    "components read their own values, and pushes an " + mk.code_inline(
    "EnemyData") + " asset onto them. A null data asset leaves the prefab's "
    "inspector values alone, which is why old prefabs still work. Enemy stats "
    "are scaled by the stage's " + mk.code_inline("EnemyStatMultiplier") + ". "
    "The wave container in " + mk.code_inline("05_GameplayScene") + " is "
    "scaled 2.9×, so enemies appear 2.9 times their prefab size.",
)]

story += [H2("From a hit to a health bar")]
story += [figure("fig_damage_pipeline.png",
    "The damage path. The type multiplier is applied before TakeDamage, so "
    "shields and armour only see the final number.",
    width=1.0)]
story += [P(
    "A hit comes from a projectile box cast, an EX skill, or a direct call on "
    + mk.code_inline("CounterMechanics") + ". The type multiplier is applied "
    "first, then a shield may absorb the whole hit (a fully absorbed hit still "
    "shows a zero popup), then " + mk.code_inline("Health.IncomingDamageMultiplier")
    + ", then mitigation.",
)]
story += [P(
    "Mitigation differs by side. Player characters scale damage by "
    + mk.code_inline("100 / (100 + armour)") + ", so 100 armour halves a hit, armour has diminishing returns and never reaches full immunity. "
    "Enemies use a flat " + mk.code_inline("defensePower") + " subtraction. "
    "Story battles may set a health floor, which stops a scripted unit from "
    "dying before its scene is over.",
)]

story += [H2("The hierarchy")]
story += [P(
    "Five character types form two relationships. Three — Abstract, Simple, "
    "Special — are a cycle: each beats the next for double damage and is beaten "
    "by it for 40%. The other two, Primordial and Anomaly, are mutually weak: "
    "40% both ways, and neutral against the cycle.",
)]
story += [table([
    ["Matchup", "Multiplier"],
    ["Beats the next type in the cycle", "×2.0"],
    ["Is beaten by the next type in the cycle", "×0.4"],
    ["Primordial against Anomaly, either direction", "×0.4"],
    ["Same type, or any other pair", "×1.0"],
], [3.2, 1.2])]
story += [P(
    "The constants live in " + mk.code_inline("CounterMechanics") + " and the "
    "in-game guide is generated from them by " + mk.code_inline(
    "HierarchyGuide") + ", so the help text cannot drift from the rule. The "
    "multiplier is applied before " + mk.code_inline("Health.TakeDamage") + "; "
    "no shield or armour path re-applies it.",
)]

story += [H2("Winning and losing")]
story += steps([
    mk.code_inline("LevelSystem.PrepareLevel(level, team)") + " stores the "
    "session: the asset, the team and the energy cost. A stage cannot start "
    "without a session.",
    mk.code_inline("GameplayInitializer") + " reads the session and spawns the "
    "team; slot 0 is active and the rest wait off-field.",
    "Waves run until every enemy is dead. The wave manager raises completion; "
    + mk.code_inline("GameplayManager") + " then handles the win.",
    "On a win the manager grants stage EXP before it marks the level complete, "
    "grants the stage's rewards, and returns to the stage list. First-clear "
    "doubling is decided from the completed set at that moment.",
    "On a loss the session ends without rewards. Energy has already been spent "
    "when the stage started.",
])
story += [note("tip",
    "Combat code reports through " + mk.code_inline("CombatEventBus") + " rather "
    "than polling. Team damage, kills and marked deaths arrive there, which is "
    "how EX skills react to a fight without knowing who dealt the hit. Kill "
    "objectives are reported separately by " + mk.code_inline("EnemyLifecycle")
    + ".")]

# ---------------------------------------------------------------- 8
story += chapter(
    "8", "Story, Onboarding and Objectives",
    "The tutorial is a story; the story is a list of segments; and everything "
    "the player is asked to do — from “clear three stages” to “pull ten times” "
    "— is an objective. The three share one progress set.",
    "Narrative and goals",
)

story += [H2("A story is a list of segments")]
story += [figure("fig_story_flow.png",
    "Segments play in order. A battle segment leaves the story scene entirely "
    "and comes back with a result.",
    width=1.0)]
story += [P(
    mk.code_inline("StoryData") + " holds an ordered list of "
    + mk.code_inline("StorySegment") + " values, each either Dialogue or Battle. "
    "A dialogue segment loads " + mk.code_inline("11_StoryScene") + " and lets "
    + mk.code_inline("StorySceneController") + " drive "
    + mk.code_inline("StoryDialogueUI") + ". A battle segment calls "
    + mk.code_inline("LevelSystem.PrepareLevel") + " with a fixed team and "
    "loads the gameplay scene.",
)]
story += [P(
    "While a story battle runs, " + mk.code_inline("StoryBattleController")
    + " intercepts both victory and defeat and reports to "
    + mk.code_inline("StorySystem.ReportBattleResult") + ". The story, not the "
    "stage manager, decides what happens next, which is why a story battle "
    "does not grant ordinary stage rewards.",
)]
story += [P(
    "Two rules are easy to break. Leaving a story battle through any other "
    "scene load abandons the story — there is no resume. And rewards are "
    "granted on the first completion only, keyed by the story id in the shared "
    "completed set.",
)]
story += [table([
    ["Asset", "Chapters"],
    ["00_Prologue", "Onboarding, from the first launch"],
    ["01_Chapter1 … 07_Chapter7", "Main story, chained by next/previous"],
], [1.4, 3.0])]

story += [H2("StorySystem")]
story += [P(
    mk.code_inline("StorySystem") + " is the persistent narrator: it tracks the "
    "active story and segment, opens the next scene, counts gacha pulls, shop "
    "purchases and claimed objectives for story steps, and exposes "
    + mk.code_inline("NextStory") + " for the menu. It adds "
    + mk.code_inline("MenuTutorial") + " to its own GameObject at boot if the "
    "component is missing, so the tutorial runner exists in every scene "
    "without being placed in each one.",
)]

story += [H2("Feature locks")]
story += [P(
    "Onboarding hands out features one at a time. " + mk.code_inline(
    "FeatureLocks") + " answers whether a feature is available; the answer is "
    "stored in the completed set as " + mk.code_inline("unlock_gacha") + " and "
    "friends, so it saves and syncs with everything else. Ten features are "
    "locked: EX skill, switch, annihilator, combat, units, gacha, shop, "
    "objectives, bundle and story.",
)]
story += [P(
    "The system is off unless the <i>Feature Locks</i> switch on "
    + mk.code_inline("StorySystem") + " is enabled, so a player part-way "
    "through an older onboarding is never locked out. Players who finished the "
    "previous onboarding are recognised by the legacy ids "
    + mk.code_inline("story_main_09") + " and "
    + mk.code_inline("tutorial_stage_select") + " and keep every feature.",
)]

story += [H2("Objectives")]
story += [P(
    "Objectives are grouped into four periods: Daily, Weekly, Monthly and "
    "Achievement. Daily resets at local midnight, weekly on Monday, monthly on "
    "the first of the month. Achievement objectives never reset and exist to "
    "reward long-term progress.",
)]
story += [table([
    ["Type", "Counts", "Reported by"],
    ["Login", "Days opened", "ObjectiveSystem at boot"],
    ["ClearStages", "Stage clears", "GameplayManager, StageSweep"],
    ["DefeatEnemies / DefeatBosses", "Kills", "EnemyLifecycle"],
    ["GachaPulls", "Pulls", "GachaSystem.OnPullCompleted"],
    ["SpendEnergy / SpendGems", "Amount spent", "Energy and currency"],
    ["UpgradeCharacters", "Upgrades", "PlayerSystem"],
    ["ShopPurchases", "Purchases", "ShopSystem"],
    ["CompleteObjectives", "Claims", "ObjectiveSystem"],
    ["OwnCharacters / CharacterLevel", "State, not events", "Read from PlayerSystem"],
    ["ClearStage / CompleteStory", "One stage or chapter id", "Read from the completed set"],
], [1.6, 1.3, 1.9])]
story += [P(
    "Progress arrives through " + mk.code_inline("Objectives.Report(type, n)")
    + " for event-shaped objectives and through a state refresh for objectives "
    "that describe a situation (own ten characters, reach level 30). The "
    "system subscribes to the relevant events in " + mk.code_inline(
    "PostInitialize") + " and unsubscribes in "
    + mk.code_inline("OnSingletonDestroyed") + "; a new objective type needs "
    "both halves or it will double-count after a scene cycle.",
)]
story += [P(
    "Claims are recorded in " + mk.code_inline("objectives.json") + " with the "
    "period key and the objective id. The reward is granted through "
    + mk.code_inline("RewardSystem") + " before the claim is written, so a "
    "crash between the two re-offers the claim rather than losing the reward.",
)]
story += [note("note",
    "The onboarding flags, the stage ids and the story ids share one set. A "
    "useful debugging habit: print the set in sorted order after a fresh boot "
    "and compare it with the previous build. A missing id explains most "
    "“the tutorial did not continue” reports.")]

# ---------------------------------------------------------------- 9
story += chapter(
    "9", "Interface Architecture",
    "Screens are scenes, panels are prefabs, and the visual language is a dark "
    "panel with a cyan hairline. This chapter covers how a screen is put "
    "together and the two mistakes that make a build look broken.",
    "Interface",
)

story += [H2("How a screen is built")]
story += [P(
    "Each menu is its own scene with a canvas, a background, and one or more "
    "panel prefabs. A screen controller on the root object loads data from the "
    "systems in " + mk.code_inline("Start") + " or in a "
    + mk.code_inline("PostInitialize") + " handler, fills the prefabs, and "
    "navigates with " + mk.code_inline("SceneSystem.Load") + ". There is no "
    "UI router and no persistent canvas: leaving a menu destroys it, so a "
    "screen must be able to rebuild itself from system state at any time.",
)]
story += [P(
    "The gameplay scene is the exception. It keeps a HUD across the fight — "
    "health bars, wave progress, EX skill, switch buttons — and the pause menu "
    "is a child of it. That HUD is the only UI the player sees during combat, "
    "so it is also the only place where per-frame updates are acceptable.",
)]
story += [figure("02_battle.png",
    "The battle HUD. Wave progress sits above the play area; team health, EX "
    "skill and switch controls sit along the bottom edge.",
    width=0.94)]

story += [H2("The interface kit")]
story += [P(
    "The palette is small and defined in code, not in a theme asset. Rarity "
    "colours come from " + mk.code_inline("RarityStyle") + ", the five "
    "character types from " + mk.code_inline("HierarchyGuide") + ", and the cyan "
    "accent " + mk.code_inline("#19F0FF") + " is used for rules, arrows and "
    "emphasis across both.",
)]
story += [figure("fig_ui_tokens.png",
    "Rarity and type colours as the code defines them, the pixel typeface, and "
    "the panel frame used by every screen.",
    width=1.0)]
story += [P(
    "Frames are 9-slice sprites, not vector panels. A frame is an " + mk.code_inline(
    "Image") + " in Sliced mode with the sprite's border set in the import "
    "settings; the corner brackets are painted into the sprite. That is why a "
    "frame stretched to a very different aspect ratio can look wrong at the "
    "corners — keep new panels close to the proportions of the existing ones.",
)]

story += [H2("Text and localisation")]
story += [P(
    "All text is TextMeshPro. Static labels use "
    + mk.code_inline("LocalizedText") + ", which subscribes to "
    + mk.code_inline("LocalizationSystem.OnLanguageChanged") + " in "
    + mk.code_inline("OnEnable") + " and looks its key up on every refresh. "
    "Dynamic text — a character name, a count, a timer — is written directly by "
    "the screen controller.",
)]
story += [P(
    "A key that is missing from the table renders as the key itself, which is "
    "visible but easy to miss in a dark panel. When adding a string, add it to "
    "every language at once; a half-translated table is the usual cause of a "
    "label that changes language when a panel is reopened.",
)]

story += [H2("Two mistakes that look like bugs")]
story += [P(
    "Both produce a screen that is functionally correct and visibly wrong, and "
    "both are cheap to avoid once known.",
)]
story += [table([
    ["Symptom", "Cause", "Fix"],
    ["An assigned sprite is invisible", "Image colour alpha is 0 in the scene, "
     "or the type is Sliced with no border", "Set color to white, "
     "Image.Type.Simple, preserveAspect"],
    ["A label shows the key", "Missing localisation entry", "Add the key to "
     "every language table"],
    ["A button does nothing", "Image has raycast target off, or a full-screen "
     "transparent panel sits above it", "Check the raycast target and the "
     "canvas order"],
    ["Layout shifts on another aspect ratio", "Fixed anchors on a 16:9 "
     "reference", "Use anchors or a canvas scaler matched to the reference "
     "resolution"],
], [1.6, 2.0, 2.2])]
story += [note("caution",
    "Many placeholders in the scenes ship with alpha 0 or the Sliced type. A "
    "runtime assignment that only sets " + mk.code_inline("sprite") + " will "
    "inherit the alpha and stay invisible. Set colour and type together with "
    "the sprite, every time.")]

story += [H2("Pause and popups")]
story += [P(
    "A modal popup pauses the game with its own key (section 3.7) and restores "
    "on close. Reward popups are the exception that proves the rule: "
    + mk.code_inline("RewardSystem.ShowRewardPopup") + " is opened by the "
    "caller, and code that must not race the popup waits on "
    + mk.code_inline("IsPopupOpen") + " rather than assuming a frame count.",
)]
story += [figure("11_stage_select.png",
    "The stage list. Each card is built from a LevelData asset: name, rewards, "
    "energy cost and lock state.",
    width=0.94)]
story += [figure("13_gacha.png",
    "The gacha screen. The banner description states the featured unit, the UR "
    "share and the pity count; keep it in step with GachaData.",
    width=0.94)]

# ---------------------------------------------------------------- 10
story += chapter(
    "10", "The Cloudflare Worker",
    "Payments, email login and cloud saves run in one Worker backed by a KV "
    "namespace. It holds the secrets the client must never see.",
    "Server",
)

story += [H2("Shape of the service")]
story += [P(
    "The Worker in " + mk.code_inline("payments/worker") + " is a single "
    "request handler. " + mk.code_inline("src/index.js") + " routes orders and "
    "the Midtrans webhook; " + mk.code_inline("src/account.js") + " handles "
    "login and saves. State lives in a Workers KV namespace called "
    + mk.code_inline("ORDERS") + "; there is no database and no cron.",
)]
story += [P(
    "Three secrets are required: " + mk.code_inline("MIDTRANS_SERVER_KEY")
    + " for the payment API and signature check, "
    + mk.code_inline("AUTH_SECRET") + " for session tokens, and "
    + mk.code_inline("RESEND_API_KEY") + " for the login email. Prices come "
    "from " + mk.code_inline("src/catalog.json") + ", which is part of the "
    "deployment rather than KV.",
)]

story += [H2("Routes")]
story += [table([
    ["Method and path", "Purpose", "Returns"],
    ["GET /health", "Liveness check", "{ ok }"],
    ["POST /orders", "Create an order for a product id", "orderId, token, redirectUrl, amount"],
    ["GET /orders/:id", "Poll one order for one player", "orderId, productId, status"],
    ["POST /orders/:id/claim", "Mark paid, exactly once", "status: claimed"],
    ["POST /midtrans/notify", "Midtrans webhook, signature checked", "200 or 401"],
    ["POST /auth/request", "Email a six-digit code", "ok, expiresIn"],
    ["POST /auth/verify", "Exchange the code for a session", "token, accountId, expiresAt"],
    ["GET /auth/me", "Check a session", "accountId, email"],
    ["GET /save", "Fetch the cloud save", "revision, savedAt, data"],
    ["PUT /save", "Upload with a revision check", "new revision or 409"],
], [1.6, 2.4, 1.9])]

story += [H2("Buying a bundle")]
story += [figure("fig_payment_flow.png",
    "A purchase from the client to the claim. The client only ever names a "
    "product; the Worker owns the price.",
    width=1.0)]
story += steps([
    "The client posts a product id and its player id.",
    "The Worker reads the price from " + mk.code_inline("catalog.json") + ", "
    "stores an order with status pending, and asks Midtrans for a Snap "
    "transaction.",
    "The client opens the Snap page. Payment happens outside the game.",
    "Midtrans posts to " + mk.code_inline("/midtrans/notify") + ". The Worker "
    "verifies the signature, sets the order paid, and ignores a repeated "
    "notification.",
    "The client polls " + mk.code_inline("/orders/:id") + " until the status is "
    "paid, then claims.",
    "The claim flips a paid order to claimed once; a still-pending order is "
    "re-checked with Midtrans first. A second claim answers 409 with "
    + mk.code_inline("alreadyClaimed") + " and the game grants nothing.",
])
story += [P(
    "Orders are kept for 30 days, so KV stays small and a late webhook cannot "
    "resurrect a month-old order. The claim step is deliberately separate from "
    "the payment step: the game grants rewards only after it has seen a paid "
    "order, and the server records that the grant has been claimed.",
)]

story += [H2("Login and cloud saves")]
story += [figure("fig_cloud_sync.png",
    "Login and the save round trip. The revision number is what turns a "
    "concurrent edit into a question instead of a silent overwrite.",
    width=1.0)]
story += [P(
    "Login is passwordless: the player enters an email, receives a six-digit "
    "code, and exchanges it for a session valid for 30 days. The code is stored "
    "hashed with a ten-minute life and five attempts. Code requests are "
    "throttled to one per minute and ten per day per address. The client keeps "
    "the token in "
    + mk.code_inline("account.json") + " and uses it as a bearer token for the "
    "save endpoints.",
)]
story += [P(
    "A save is a JSON object keyed by file name, capped at 1 MB. "
    + mk.code_inline("GET /save") + " returns the revision the server holds; "
    + mk.code_inline("PUT /save") + " includes the revision the client thinks it "
    "is replacing. If the server has moved on, the request fails with 409 and "
    "the game asks the player which progress to keep — cloud or this device.",
)]
story += [P(
    "An upload is scheduled five seconds after the last local save, not on "
    "every save. The energy file is uploaded too but is marked volatile: a "
    "difference alone never raises the conflict question, because the two "
    "sides regen on their own clocks.",
)]
story += [note("warn",
    "The 1 MB cap is a hard limit, not a target. Progress data is small — the "
    "seven files together are a few kilobytes — so a save near the cap means "
    "something is being serialised that should not be (a cached asset list, a "
    "log, base64 art). Find it rather than raising the limit.")]

story += [H2("Failure behaviour")]
story += [table([
    ["Failure", "Client behaviour"],
    ["No network at boot", "Plays offline; no cloud compare is attempted"],
    ["Session expired", "Token rejected; the account screen asks for a new code"],
    ["409 on upload", "Asks which side to keep; the other is discarded"],
    ["Order never paid", "Order expires; no claim is possible"],
    ["Worker 5xx", "The screen reports a failure and leaves local state alone"],
], [1.5, 3.3])]

# ---------------------------------------------------------------- 11
story += chapter(
    "11", "Build, Deploy and Release",
    "One manual workflow builds Windows, macOS and WebGL, pushes them to "
    "itch.io, and writes a release. There is no other CI.",
    "Release",
)

story += [H2("The build script")]
story += [P(
    mk.code_inline("Assets/Editor/BuildScript.cs") + " is the only build entry "
    "point. It takes a " + mk.code_inline("-buildTarget") + " argument, reads "
    "the enabled scenes from the Build Settings, builds to "
    + mk.code_inline("build/<Target>/<ProductName>") + " and exits with a "
    "status the workflow can read. Missing or unknown targets fail with an "
    "explicit message rather than a stack trace.",
)]
story += [code([
    "Unity -batchmode -nographics -quit -projectPath . \\",
    "  -executeMethod BuildScript.Build \\",
    "  -buildTarget StandaloneWindows64 \\",
    "  -logFile build.log",
])]

story += [H2("The workflow")]
story += [figure("fig_deploy.png",
    "The five main jobs and the configuration they read. github-release runs "
    "only for a tagged release; notify-failure (not drawn) runs only when a job "
    "fails.",
    width=1.0)]
story += [table([
    ["Job", "Runner", "What it does"],
    ["prepare", "ubuntu-latest", "Turns the inputs into a build matrix"],
    ["build", "windows / macOS", "One Unity batch build per matrix entry"],
    ["deploy", "ubuntu-latest", "Butler push of each platform"],
    ["github-release", "ubuntu-latest", "Release with generated notes, if tagged"],
    ["notify", "ubuntu-latest", "Discord post after a successful deploy"],
    ["notify-failure", "ubuntu-latest", "Discord post when any job fails"],
], [1.1, 1.2, 2.5])]
story += [P(
    "The workflow is started by hand from the Actions tab. Its three inputs "
    "are the platform set, the release type and an optional version number. "
    "The version is typed bare — " + mk.code_inline("1.2.3") + " — and the "
    "workflow adds the " + mk.code_inline("v") + " prefix and the "
    + mk.code_inline("-release") + ", " + mk.code_inline("-beta") + " or "
    + mk.code_inline("-alpha") + " suffix. Leaving it empty produces an "
    "unversioned build with no GitHub Release.",
)]

story += [H2("Configuration")]
story += [P(
    "Non-credential values are workflow variables; credentials are secrets. "
    "The distinction matters because variables are visible in logs and secrets "
    "are not.",
)]
story += [table([
    ["Variable", "Default", "Used for"],
    ["ITCH_USER / ITCH_GAME", "—", "Butler target"],
    ["GAME_DISPLAY_NAME", "—", "Release title and Discord"],
    ["UNITY_PROJECT_PATH", ".", "Project root in the runner"],
    ["GEMINI_MODEL / PERSONA / LANGUAGE", "built-in", "Generated text"],
], [1.9, 0.9, 2.0])]
story += [table([
    ["Secret", "Used by"],
    ["UNITY_EMAIL / UNITY_PASSWORD", "License activation"],
    ["BUTLER_API_KEY", "itch.io upload"],
    ["GEMINI_API_KEY", "Release notes and Discord copy"],
    ["DISCORD_WEBHOOK_URL_DEPLOY", "Notifications"],
], [2.0, 2.8])]

story += [H2("What ships where")]
story += [table([
    ["Platform", "Build target", "itch.io channel"],
    ["Windows", "StandaloneWindows64", "windows"],
    ["macOS", "StandaloneOSX", "mac"],
    ["Web", "WebGL", "html5"],
], [1.0, 1.6, 1.2])]
story += [P(
    "The release body and the Discord message are both generated from the "
    "commit list since the previous tag, or from the last commit when no tag "
    "exists. The generated text is a summary, not a changelog of record: read "
    "it before the release is published if the run is a real release rather "
    "than a test build.",
)]
story += [note("warn",
    "The deploy build is the only compile gate. A compile error stops the run "
    "before anything reaches itch.io, but a broken merge can still sit on main "
    "until someone deploys. The batchmode compile in section 2.7 takes a minute; "
    "use it.")]

# ---------------------------------------------------------------- 12
story += chapter(
    "12", "Troubleshooting",
    "The failures that cost the most time, with the message you actually see "
    "and the shortest path out.",
    "Reference",
)

story += [P(
    "Messages are quoted as they appear in the console or the log. Where the "
    "message is produced by the engine rather than the project, the column "
    "gives the usual cause instead.",
)]
story += [table([
    ["Message or symptom", "Meaning", "What to do"],
    ["“Already loading a scene, ignoring request for …”",
     "A second load was requested before the first finished",
     "Wait for OnSceneLoadCompleted before chaining loads"],
    ["“[SceneLoader] SceneReference is null”",
     "A button or script has no scene asset assigned",
     "Assign the SceneReference in the inspector"],
    ["Scene not found in a build, opens in the editor",
     "The scene is not enabled in Build Settings",
     "Enable it in Project Settings → Build Settings"],
    ["“No enabled scenes found in Build Settings.”",
     "Every scene is disabled; the CI build cannot start",
     "Re-enable the scenes and re-run the workflow"],
    ["“timed out during Initialize() after 10s”",
     "A system's Initialize never yielded back",
     "Find the loop or blocking call; move work to PostInitialize"],
    ["Null reference on Controls.*",
     "InputHub is not in any scene",
     "Add InputHub to a boot root object"],
    ["A Manager subclass will not compile",
     "GameManager does not exist",
     "Derive from GameSystem or Singleton instead"],
    ["Save is empty after an itch.io update",
     "The URL hash changed and storage is temporary",
     "Confirm the fixed /idbfs/ConceptWars folder is in use"],
    ["Saves revert after a cloud load",
     "Saves were not blocked while files were replaced",
     "SaveSystem.Instance.BlockSaves() during restore, unblock after"],
    ["409 from PUT /save",
     "Cloud and device both changed",
     "Let the player choose; do not force-upload"],
    ["Order refused by the Worker",
     "Product id missing from catalog.json",
     "Add the product to the catalogue and redeploy"],
    ["Claim returns claimed, nothing granted",
     "The order was already claimed",
     "Expected (409, alreadyClaimed); the server grants once only"],
    ["A sprite assigned at runtime is invisible",
     "Image alpha is 0 or the type is Sliced",
     "Set colour, type and preserveAspect with the sprite"],
    ["A renamed input action reads zero",
     "The C# wrapper was not regenerated",
     "Regenerate Main Input.cs from the action asset"],
    ["“error CS …” in the deploy log",
     "Compilation failed in the runner",
     "Run the batchmode compile locally and fix it"],
], [2.0, 2.1, 2.6])]

story += [H2("Reading the boot log")]
story += [P(
    "When the game starts but behaves as if a system is missing, read the boot "
    "log before anything else. Each registration, each phase and each timeout "
    "is logged. A system that never appears in the registry was either not in "
    + mk.code_inline("00_Boot") + " or its " + mk.code_inline("Awake") + " threw "
    "before registration.",
)]
story += [P(
    "A second useful check is the completed set. Most “content is locked” "
    "reports are a missing id, not a broken lock. Print the set sorted and "
    "compare it with a build that worked.",
)]

# ---------------------------------------------------------------- A
story += chapter(
    "A", "Save File Reference",
    "The fields of each file, as the serializer writes them. Use this when "
    "reading a save from disk or writing a migration.",
    "Appendix",
)

story += [H2("player.json")]
story += [table([
    ["Field", "Type", "Notes"],
    ["playerName", "string", "Max 15 characters"],
    ["hasChosenName", "bool", "Gates the naming step"],
    ["playerExp", "int", "Account XP"],
    ["ownedCharacterIds", "string[]", "Character ids from CharacterData"],
    ["characterProgressions", "object[]", "characterId, level, affectionPoints"],
    ["completedLevelIds", "string[]", "Stages, story ids and flags"],
    ["lastTeamCharacterIds", "string[]", "One to three ids"],
    ["showcaseCharacterId", "string", "May be empty"],
    ["inventoryItems", "object[]", "itemId, count"],
], [1.5, 0.9, 2.4])]

story += [H2("currency.json · energy.json")]
story += [table([
    ["Field", "Type", "Notes"],
    ["coins", "int", "Coin balance"],
    ["gems", "int", "Gem balance"],
    ["energy", "int", "0 to 120"],
    ["lastRegenUtcTicks", "long", "UTC ticks of the last regen tick"],
], [1.4, 0.8, 2.6])]

story += [H2("gacha.json")]
story += [table([
    ["Field", "Type", "Notes"],
    ["banners", "object[]", "One entry per banner"],
    ["banners[].gachaId", "string", "Matches GachaData.gachaId"],
    ["banners[].pityCount", "int", "Pulls since the last UR"],
], [1.5, 0.8, 2.5])]

story += [H2("shop.json · objectives.json · account.json")]
story += [table([
    ["File", "Fields", "Notes"],
    ["shop", "date, conversionCounts[] (key, count)", "Counts reset when the date changes"],
    ["objectives", "dayKey, weekKey, monthKey, lastLoginDay, entries[]",
     "entries[]: id, progress, claimed"],
    ["account", "token, email, accountId, expiresAt, syncedRevision, localDirty, "
     "guestChosen, ownerAccountId, syncedHashes",
     "No password is ever stored"],
], [1.1, 2.2, 2.4])]
story += [note("note",
    "Field names are the serialised names, so a rename in C# is a migration. "
    "If a field must be renamed, read the old name, write the new one, and keep "
    "the reader tolerant of both for at least one release.")]

# ---------------------------------------------------------------- B
story += chapter(
    "B", "Folder and Module Map",
    "Where a file belongs, and which folder already owns the concept you are "
    "about to add.",
    "Appendix",
)

story += [H2("Scripts")]
story += [table([
    ["Folder", "Contents"],
    ["Core/Abstract", "Singleton, GameSystem, LocalSingleton, Manager, IInitializable"],
    ["Systems/Audio", "AudioSystem, mixer routing, MusicReference, SFXReference"],
    ["Systems/Save", "SaveSystem and the Save facade"],
    ["Systems/Scene", "SceneLoader, SceneSystem, SceneReference, BootstrapLoader"],
    ["Systems/Pause", "PauseSystem and the Pause facade"],
    ["Systems/Loading", "LoadingSystem, boot ordering"],
    ["Systems/Localization", "LocalizationSystem, language tables"],
    ["Game/00_Player", "PlayerSystem, save data, EXP"],
    ["Game/01_Currency", "CurrencySystem, EnergySystem"],
    ["Game/03_Gameplay", "Player, Enemy, Projectile, Annihilator, System"],
    ["Game/04_Gacha", "GachaSystem, GachaData"],
    ["Game/07_Level", "LevelSystem, LevelData, parts, waves"],
    ["Game/08_Reward", "RewardSystem, RewardData and its subclasses"],
    ["Game/09_Shop", "ShopSystem, ShopData, conversion rules"],
    ["Game/11_Story", "StorySystem, segments, FeatureLocks"],
    ["Game/12_Objective", "ObjectiveSystem, periods, types"],
    ["Game/13_Account", "AccountSystem, cloud sync"],
    ["UI/Components", "Per-feature panels and widgets"],
    ["UI/Generic", "Style, text, hierarchy guide"],
], [1.4, 3.2])]

story += [H2("Data")]
story += [table([
    ["Folder", "Holds"],
    ["00_Scenes", "SceneReference assets, one per scene"],
    ["01_Audio", "Music and SFX references"],
    ["03_Localization", "Language table"],
    ["04_Characters", "CharacterData, one folder per type, plus the database"],
    ["05_Items", "ItemData"],
    ["06_Level/Stages", "Stage_01 … Stage_30 and their parts"],
    ["07_Gacha", "Three banner assets"],
    ["08_Bundle", "GemsBundle, PackBundle"],
    ["09_Shop", "BuyShop, ConversionShop"],
    ["10_Story/Main", "Prologue and seven chapters"],
    ["11_Enemy", "EnemyData in Bosses, Minions and Story (S_* tuned variants)"],
    ["12_Objective", "The objective set"],
], [1.4, 3.2])]

story += [H2("Where a new feature goes")]
story += steps([
    "Data asset under " + mk.code_inline("01_Objects/Data/<domain>/") + ", with "
    "a " + mk.code_inline("[CreateAssetMenu]") + " entry.",
    "System under " + mk.code_inline("Game/<number>_<Domain>/") + " as a "
    + mk.code_inline("GameSystem<T>") + " if it spans scenes.",
    "Save file of its own only if the state cannot live in the player file.",
    "UI prefab under " + mk.code_inline("01_Objects/Prefabs/") + " and a panel "
    "script under " + mk.code_inline("UI/Components/<Feature>/"),
    "Add the system to " + mk.code_inline("00_Boot") + " as a root object.",
    "If it changes progression, add an objective type and report it from the "
    "event that owns it.",
])

# ---------------------------------------------------------------- C
story += chapter(
    "C", "Content Inventory and Release Checklist",
    "What is in the build today, and the checks worth doing before a version "
    "goes to itch.io.",
    "Appendix",
)

story += [H2("What the build contains")]
story += [table([
    ["Content", "Count", "Where"],
    ["Playable characters", "12", "01_Objects/Data/04_Characters"],
    ["Roles", "7", "CharacterRole enum"],
    ["Damage types", "5", "CharacterType enum"],
    ["Stages", "30", "Data/06_Level/Stages"],
    ["Enemies", "31", "Data/11_Enemy"],
    ["Gacha banners", "3", "Data/07_Gacha"],
    ["Shops", "2", "Data/09_Shop"],
    ["Bundles", "2", "Data/08_Bundle"],
    ["Items", "20", "Data/05_Items"],
    ["Story chapters", "8", "Data/10_Story/Main (Prologue + 7)"],
    ["Scenes in the build", "13", "ProjectSettings/EditorBuildSettings"],
], [1.7, 0.7, 2.5])]
story += [P(
    "The seven roles are attacker, protector, support, executor, pacifist, "
    "manipulator and annihilator. Annihilator gameplay scripts live under "
    + mk.code_inline("Game/03_Gameplay/Annihilator") + " rather than with the "
    "other characters, because an annihilator unit is a manifestation with its "
    "own spawn rules.",
)]

story += [H2("Before a release")]
story += steps([
    "Compile in batchmode (section 2.7) and confirm no " + mk.code_inline(
    "error CS") + ".",
    "Open " + mk.code_inline("00_Boot") + " in the editor and start from a "
    "fresh save folder; confirm the boot log shows every system registering.",
    "Play one stage from the stage list to the reward popup and back.",
    "Run one gacha pull on a banner with a fresh save; confirm gems are spent "
    "once and pity is written.",
    "Claim one objective and confirm the reward lands in the right balance.",
    "Log in with an email on two builds and confirm a save round trip and the "
    "conflict dialogue.",
    "Run the deploy workflow with a beta tag, then check the itch.io channels "
    "and the generated release text.",
])
story += [P(
    "Content changes worth a second pair of eyes: any edit to a "
    + mk.code_inline("gachaId") + ", a level id or a story id (saves), any "
    "change to a rate or price (players), and any change to "
    + mk.code_inline("catalog.json") + " (money). Everything else can be fixed "
    "in the next build.",
)]
story += [note("tip",
    "Keep a save from the previous release and open it with the new build "
    "before publishing. The migration paths in chapter 4 are cheap to test and "
    "expensive to discover in production.")]

mk.build(story)



