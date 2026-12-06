"""Draws the diagrams used by the Concept Wars technical guide.

Every figure is a 16:9 PNG in the guide's palette. Run from this folder:

    python make_figures.py

The screenshots are copied from Marketing/itch/screenshots and are annotated by
manual_kit.figure() at build time, not here.
"""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).parent
SHOTS = HERE / "shots"
SHOTS.mkdir(exist_ok=True)

W, H = 2100, 1181
NAVY = "#1d3a5f"
NAVY_DARK = "#132a46"
RUST = "#9a4a24"
INK = "#1c1c1c"
MUTED = "#6b6b6b"
HAIR = "#c9c4b8"
TINT = "#f3f0e8"
PAPER = "#fbfaf6"
WHITE = "#ffffff"
PALE = "#e7edf3"

FONT_DIR = Path("/usr/share/fonts/truetype/lato")
GAME_FONT = Path("/data/Projects/Slafurry Studios/ITKopter/Assets/_Game/02_Art/Fonts/Abaddon Bold.ttf")
_cache = {}


def font(size, bold=False, mono=False, game=False):
    if game:
        key = ("game", size)
        if key not in _cache:
            _cache[key] = ImageFont.truetype(str(GAME_FONT), size)
        return _cache[key]
    name = "Lato-Bold.ttf" if bold else "Lato-Regular.ttf"
    if mono:
        name = "/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf"
        key = (name, size)
        if key not in _cache:
            _cache[key] = ImageFont.truetype(name, size)
        return _cache[key]
    key = (name, size)
    if key not in _cache:
        _cache[key] = ImageFont.truetype(str(FONT_DIR / name), size)
    return _cache[key]


def text_w(d, s, f):
    return d.textlength(s, font=f)


def wrap(d, s, f, max_w):
    words = s.split()
    lines, line = [], ""
    for word in words:
        trial = (line + " " + word).strip()
        if text_w(d, trial, f) <= max_w:
            line = trial
        else:
            if line:
                lines.append(line)
            line = word
    if line:
        lines.append(line)
    return lines


def new(kicker, title):
    im = Image.new("RGB", (W, H), PAPER)
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, W, 9), fill=NAVY)
    d.text((110, 62), kicker.upper(), font=font(23, bold=True), fill=RUST)
    d.text((110, 100), title, font=font(45, bold=True), fill=NAVY)
    return im, d


def rbox(d, xy, title=None, lines=(), fill=WHITE, outline=HAIR, title_color=NAVY,
         body_color=INK, title_size=29, body_size=24, pad=22, radius=16, center=False,
         title_font=None, body_font=None):
    x0, y0, x1, y1 = xy
    d.rounded_rectangle(xy, radius=radius, fill=fill, outline=outline, width=3)
    cy = y0 + pad
    max_w = (x1 - x0) - 2 * pad
    tf = title_font or font(title_size, bold=True)
    bf = body_font or font(body_size)
    if title:
        tl = wrap(d, title, tf, max_w)
        for ln in tl:
            tw = text_w(d, ln, tf)
            d.text(((x0 + x1 - tw) / 2 if center else x0 + pad, cy), ln, font=tf, fill=title_color)
            cy += title_size + 9
        cy += 4
    for item in lines:
        styles = {}
        if isinstance(item, tuple):
            item, styles = item
        f = styles.get("font", bf)
        color = styles.get("color", body_color)
        gap = styles.get("gap", 4)
        for ln in wrap(d, item, f, max_w):
            tw = text_w(d, ln, f)
            d.text(((x0 + x1 - tw) / 2 if center else x0 + pad, cy), ln, font=f, fill=color)
            cy += body_size + 7
        cy += gap
    return cy


def arrow(d, p0, p1, color=NAVY, width=5, head=16, label=None, label_offset=(0, -26), dashed=False):
    x0, y0 = p0
    x1, y1 = p1
    if dashed:
        # short dashed line
        dx, dy = x1 - x0, y1 - y0
        length = max(1, (dx * dx + dy * dy) ** 0.5)
        ux, uy = dx / length, dy / length
        step = 22
        pos = 0
        while pos < length - head:
            a = (x0 + ux * pos, y0 + uy * pos)
            b = (x0 + ux * min(pos + 10, length - head), y0 + uy * min(pos + 10, length - head))
            d.line([a, b], fill=color, width=width)
            pos += step
    else:
        d.line([p0, p1], fill=color, width=width)
    ang = __import__("math").atan2(y1 - y0, x1 - x0)
    import math
    p1x, p1y = x1, y1
    left = (p1x - head * math.cos(ang - math.pi / 6), p1y - head * math.sin(ang - math.pi / 6))
    right = (p1x - head * math.cos(ang + math.pi / 6), p1y - head * math.sin(ang + math.pi / 6))
    d.polygon([p1, left, right], fill=color)
    if label:
        f = font(22, bold=True)
        tw = text_w(d, label, f)
        mx, my = (x0 + x1) / 2 + label_offset[0], (y0 + y1) / 2 + label_offset[1]
        d.rectangle((mx - tw / 2 - 6, my - 3, mx + tw / 2 + 6, my + 29), fill=PAPER)
        d.text((mx - tw / 2, my), label, font=f, fill=RUST)


def elbow(d, points, color=NAVY, width=5, head=16, dashed=False, label=None, label_at=None):
    """A multi-segment connector: draws every segment but the last, then an arrow head."""
    for a, b in zip(points[:-2], points[1:-1]):
        d.line([a, b], fill=color, width=width)
    arrow(d, points[-2], points[-1], color=color, width=width, head=head, dashed=dashed)
    if label and label_at:
        f = font(22, bold=True)
        tw = text_w(d, label, f)
        d.rectangle((label_at[0] - tw / 2 - 6, label_at[1] - 27, label_at[0] + tw / 2 + 6, label_at[1] + 3), fill=PAPER)
        d.text((label_at[0] - tw / 2, label_at[1] - 25), label, font=f, fill=RUST)



def chip(d, xy, text, fill=NAVY, color=WHITE, size=22, pad_x=16, pad_y=8, radius=10):
    x, y = xy
    f = font(size, bold=True)
    tw = text_w(d, text, f)
    d.rounded_rectangle((x, y, x + tw + 2 * pad_x, y + size + 2 * pad_y), radius=radius, fill=fill)
    d.text((x + pad_x, y + pad_y - 2), text, font=f, fill=color)
    return tw + 2 * pad_x


def note(d, x, y, text, width=760, fill=TINT, color=INK):
    f = font(23)
    lines = wrap(d, text, f, width - 40)
    h = 24 + len(lines) * 32
    d.rounded_rectangle((x, y, x + width, y + h), radius=12, fill=fill, outline=HAIR, width=2)
    d.line([(x, y), (x, y + h)], fill=NAVY, width=6)
    yy = y + 14
    for ln in lines:
        d.text((x + 22, yy), ln, font=f, fill=color)
        yy += 32
    return h


def save(im, name):
    im.save(SHOTS / name, optimize=True)
    print("wrote", name)


# ---------------------------------------------------------------- 1. layout
def fig_layout():
    im, d = new("Chapter 2 · setup", "Where everything lives")
    d.text((110, 172), "Assets/_Game holds all game content. Scripts, data and scenes never sit at the Assets root.",
           font=font(23), fill=MUTED)
    # left panel
    d.rounded_rectangle((110, 220, 1430, 1085), radius=18, fill=WHITE, outline=HAIR, width=3)
    d.text((140, 242), "Assets/_Game", font=font(31, bold=True, mono=True), fill=NAVY)
    rows = [
        ("00_Scripts/", "Core · Systems · Game · UI · Utils"),
        ("01_Objects/", "Data/ (numbered domains) + Prefabs/"),
        ("02_Art/", "sprites, portraits, UI, fonts"),
        ("03_Audio/", "GameAudioMixer + Music + SFX"),
        ("04_Scenes/", "00_Boot … 12_ObjectiveMenu (13 scenes)"),
        ("05_Settings/", "URP assets + Input System actions"),
    ]
    y = 305
    for name, desc in rows:
        d.rounded_rectangle((140, y, 1400, y + 112), radius=12, fill=TINT, outline=HAIR, width=2)
        d.text((168, y + 22), name, font=font(29, bold=True, mono=True), fill=NAVY)
        d.text((168, y + 62), desc, font=font(24), fill=INK)
        y += 126
    # right panel
    d.rounded_rectangle((1470, 220, 1990, 1085), radius=18, fill=WHITE, outline=HAIR, width=3)
    d.text((1500, 242), "Outside Assets", font=font(31, bold=True), fill=NAVY)
    outs = [
        ("Assets/Editor/", "BuildScript.cs —\nCI entry point"),
        ("payments/worker/", "Cloudflare Worker:\norders, login, saves"),
        (".github/workflows/", "itch.io deploy\n(manual)"),
        ("docs/technical-guide/", "this guide and its\nbuild script"),
    ]
    y = 305
    for name, desc in outs:
        d.rounded_rectangle((1500, y, 1960, y + 168), radius=12, fill=WHITE, outline=HAIR, width=2)
        d.text((1522, y + 18), name, font=font(23, bold=True, mono=True), fill=RUST)
        yy = y + 58
        for ln in desc.split("\n"):
            d.text((1522, yy), ln, font=font(22), fill=INK)
            yy += 30
        y += 184
    save(im, "fig_layout.png")


# ---------------------------------------------------------------- 2. lifecycle
def fig_lifecycle():
    im, d = new("Chapter 3 · boot", "The base-class map")
    # MonoBehaviour
    rbox(d, (120, 230, 470, 340), "MonoBehaviour", ["Unity's component base"], fill=PALE, center=True)
    # Singleton
    rbox(d, (120, 400, 480, 690), "Singleton<T>", [
        "static Instance",
        "Awake: set Instance, then",
        "LoadingSystem.Register(this)",
        "abstract Initialize",
        "abstract PostInitialize",
    ], fill=WHITE)
    arrow(d, (295, 340), (295, 400))
    # children
    rbox(d, (620, 400, 1080, 690), "GameSystem<T>", [
        "Cross-scene service.",
        "Adds DontDestroyOnLoad.",
        "AudioSystem · SaveSystem",
        "SceneLoader · PauseSystem",
        "PlayerSystem · GachaSystem",
    ], fill="#eef3f8")
    rbox(d, (620, 730, 1080, 900), "LocalSingleton<T>", [
        "One scene only.",
        "Has .Instance, dies on load.",
        "e.g. CameraShake",
    ], fill=WHITE)
    arrow(d, (480, 480), (620, 480), label="inherits", label_offset=(0, 26))
    arrow(d, (480, 610), (620, 815))
    # contract panel
    d.rounded_rectangle((1150, 230, 1990, 690), radius=18, fill=TINT, outline=HAIR, width=3)
    d.text((1180, 255), "IInitializable", font=font(31, bold=True), fill=NAVY)
    contract = [
        ("int Priority", "lower runs first; only AccountSystem overrides it (−100)"),
        ("IEnumerator Initialize()", "own setup only — no other object's references"),
        ("void PostInitialize()", "cross-system wiring, after every Initialize"),
    ]
    y = 322
    for head, body in contract:
        d.text((1183, y), head, font=font(25, bold=True, mono=True), fill=RUST)
        yy = y + 36
        for ln in wrap(d, body, font(23), 760):
            d.text((1183, yy), ln, font=font(23), fill=INK)
            yy += 29
        y = yy + 26
    # manager warning
    d.rounded_rectangle((1150, 730, 1990, 900), radius=18, fill=WHITE, outline=RUST, width=3)
    d.text((1180, 752), "Manager is not a Singleton", font=font(27, bold=True), fill=RUST)
    for i, ln in enumerate(wrap(d, "It registers with GameManager in PostInitialize. GameManager does not exist in this build, so no Manager subclass compiles yet.", font(23), 760)):
        d.text((1180, 800 + i * 30), ln, font=font(23), fill=INK)
    note(d, 120, 940, "Rule of thumb: one cross-scene instance → GameSystem<T>; one per-session coordinator → Manager (after GameManager exists); one per entity → plain MonoBehaviour.", 1870)
    save(im, "fig_lifecycle.png")


# ---------------------------------------------------------------- 3. boot sequence
def fig_boot():
    im, d = new("Chapter 3 · boot", "The boot sequence")
    steps = [
        ("1", "Awake", "Every Singleton sets Instance and calls LoadingSystem.Register(this). LoadingSystem itself must already exist in 00_Boot."),
        ("2", "Sort", "LoadingSystem.Start() snapshots the list and orders it by Priority. AccountSystem runs first (−100); the rest share 0."),
        ("3", "Initialize", "One object at a time. Each Initialize() is a coroutine with a 10-second timeout; progress reaches 0.8."),
        ("4", "PostInitialize", "Every object, only after every Initialize() has finished. This is the first safe moment for cross-system references."),
        ("5", "Ready", "OnLoadingComplete fires. The boot loader can open the first menu."),
    ]
    y = 225
    prev = None
    for num, head, body in steps:
        d.rounded_rectangle((120, y, 1350, y + 140), radius=16, fill=WHITE, outline=HAIR, width=3)
        d.ellipse((145, y + 32, 225, y + 112), fill=NAVY)
        tw = text_w(d, num, font(38, bold=True))
        d.text((185 - tw / 2, y + 54), num, font=font(38, bold=True), fill=WHITE)
        d.text((255, y + 24), head, font=font(31, bold=True), fill=NAVY)
        yy = y + 70
        for ln in wrap(d, body, font(23), 1040):
            d.text((255, yy), ln, font=font(23), fill=INK)
            yy += 29
        if prev:
            arrow(d, (735, prev), (735, y))
        prev = y + 140
        y += 168
    # late batch panel
    d.rounded_rectangle((1470, 225, 1990, 780), radius=18, fill=TINT, outline=HAIR, width=3)
    d.text((1500, 250), "Late registrants", font=font(29, bold=True), fill=NAVY)
    body = [
        "Objects created after the boot snapshot (a player prefab in a later scene) do not join the first pass.",
        "LoadingSystem queues them and runs the same two phases one frame later, ordered by Priority.",
        "This keeps Initialize-before-PostInitialize even for objects that arrive together.",
    ]
    yy = 310
    for para in body:
        for ln in wrap(d, para, font(23), 440):
            d.text((1500, yy), ln, font=font(23), fill=INK)
            yy += 30
        yy += 20
    arrow(d, (1350, 620), (1470, 620), dashed=True, label="after boot", label_offset=(0, -30))
    note(d, 1470, 820, "LoadingSystem is the only object whose Awake must exist before any other system registers. Never remove it from 00_Boot.", 520)
    save(im, "fig_boot_sequence.png")


# ---------------------------------------------------------------- 4. scene flow
def fig_scene_flow():
    im, d = new("Chapter 3 · scenes", "Scene navigation")
    # boot + main menu
    rbox(d, (110, 210, 520, 350), "00_Boot", ["persistent systems,", "never unloaded"],
         fill=NAVY, title_color=WHITE, body_color="#dbe5ef", center=True)
    rbox(d, (700, 210, 1190, 350), "01_MainMenu", ["profile, currencies,", "menu buttons"], center=True)
    arrow(d, (520, 280), (700, 280), label="BootstrapLoader", label_offset=(0, -32))
    # menu hub
    d.rounded_rectangle((700, 430, 1500, 660), radius=16, fill=WHITE, outline=HAIR, width=3)
    d.text((730, 452), "Menu scenes", font=font(28, bold=True), fill=NAVY)
    menus = ["02_GachaMenu", "03_CharacterMenu", "04_StageSelectMenu", "06_ShopMenu",
             "07_TopupMenu", "08_ProfileMenu", "09_SettingsMenu", "10_StoryMenu",
             "12_ObjectiveMenu"]
    for i, m in enumerate(menus):
        d.text((730 + (i // 3) * 255, 515 + (i % 3) * 44), m, font=font(22, mono=True), fill=INK)
    arrow(d, (945, 350), (945, 430), label="menu button", label_offset=(0, -30))
    # stage loop
    rbox(d, (1620, 430, 1990, 545), "04_StageSelectMenu", ["pick a stage,", "pay energy"], center=True)
    rbox(d, (1620, 610, 1990, 725), "05_GameplayScene", ["waves → boss"], center=True)
    arrow(d, (1500, 465), (1620, 465), label="play", label_offset=(0, -30))
    arrow(d, (1805, 545), (1805, 610))
    elbow(d, [(1620, 668), (1560, 668), (1560, 515), (1620, 515)],
          dashed=True, label="back", label_at=(1560, 592))
    # story band
    rbox(d, (110, 810, 470, 930), "10_StoryMenu", ["chapter list"], center=True)
    rbox(d, (590, 810, 1030, 930), "11_StoryScene", ["dialogue and toasts"], center=True)
    rbox(d, (1250, 810, 1700, 930), "05_GameplayScene", ["story battle,", "fixed team"], center=True)
    arrow(d, (470, 870), (590, 870))
    arrow(d, (1030, 870), (1250, 870), label="battle segment", label_offset=(0, -30))
    d.line([(1475, 930), (1475, 975), (810, 975)], fill=NAVY, width=5)
    arrow(d, (810, 975), (810, 930), label="report", label_offset=(75, -14))
    note(d, 130, 1010, "Every load goes through SceneSystem.Load(SceneReference). The menu scenes all "
                       "return to 01_MainMenu, which is the only hub.", 1800)
    save(im, "fig_scene_flow.png")


# ---------------------------------------------------------------- 5. save map
def fig_save_map():
    im, d = new("Chapter 4 · saves", "Save files and their owners")
    d.rounded_rectangle((110, 220, 620, 980), radius=18, fill=NAVY, outline=NAVY, width=3)
    d.text((140, 250), "SaveSystem", font=font(34, bold=True), fill=WHITE)
    body = [
        "GameSystem<SaveSystem>",
        "Newtonsoft.Json, indented",
        "Application.persistentDataPath",
        "WebGL: /idbfs/ConceptWars",
        "one .json per system",
        "Save.To / Save.From",
    ]
    yy = 315
    for ln in body:
        for part in wrap(d, ln, font(24), 430):
            d.text((140, yy), part, font=font(24), fill="#dbe5ef")
            yy += 34
    d.text((140, 790), "Cloud handoff", font=font(25, bold=True), fill="#9fd8ff")
    for i, ln in enumerate(["ReadRaw / WriteRaw", "BlockSaves while a cloud", "save is being restored"]):
        d.text((140, 835 + i * 34), ln, font=font(22), fill="#dbe5ef")
    files = [
        ("player.json", "PlayerSystem", "name, EXP, owned characters,\nlevels, completed ids, inventory"),
        ("currency.json", "CurrencySystem", "coins, gems"),
        ("energy.json", "EnergySystem", "energy, lastRegenUtcTicks"),
        ("gacha.json", "GachaSystem", "per-banner pity counts"),
        ("shop.json", "ShopSystem", "date + conversion counts"),
        ("objectives.json", "ObjectiveSystem", "period keys, progress, claimed"),
        ("account.json", "AccountSystem", "token, email, revision, hashes"),
    ]
    x, y = 700, 220
    for i, (name, owner, desc) in enumerate(files):
        x = 700 + (i % 2) * 590
        y = 220 + (i // 2) * 172
        d.rounded_rectangle((x, y, x + 550, y + 150), radius=14, fill=WHITE, outline=HAIR, width=3)
        d.text((x + 20, y + 18), name, font=font(27, bold=True, mono=True), fill=RUST)
        d.text((x + 20, y + 55), owner, font=font(23, bold=True), fill=NAVY)
        yy = y + 88
        for ln in desc.split("\n"):
            d.text((x + 20, yy), ln, font=font(21), fill=INK)
            yy += 26
    # the odd slot on the last row explains where to start reading
    x, y = 1290, 220 + 3 * 172
    d.rounded_rectangle((x, y, x + 550, y + 150), radius=14, fill=TINT, outline=HAIR, width=3)
    d.text((x + 20, y + 18), "Where to look first", font=font(24, bold=True), fill=NAVY)
    for i, ln in enumerate(wrap(d, "player.json is the source of truth for progression.", font(21), 500)):
        d.text((x + 20, y + 60 + i * 26), ln, font=font(21), fill=INK)
    note(d, 700, 915, "IDs written into completedLevelIds are permanent. Never rename a stage, story or tutorial id after release.", 1140)
    save(im, "fig_save_map.png")


# ---------------------------------------------------------------- 6. reward dispatch
def fig_reward_dispatch():
    im, d = new("Chapter 5 · rewards", "RewardSystem dispatch")
    rbox(d, (560, 220, 1540, 380), "RewardSystem.CanGrantRewards() → GrantRewards()", [
        "Takes a list of RewardGrantRequest { reward, amount }.",
        "Returns one RewardGrantResult per request; callers show the popup.",
    ], fill=NAVY, title_color=WHITE, body_color="#dbe5ef", center=True)
    arrow(d, (1050, 380), (1050, 455))
    # three branches
    boxes = [
        (120, "CurrencyRewardData", ["Gems → CurrencySystem.AddGems", "Coins → CurrencySystem.AddCoins"]),
        (735, "CharacterData", ["New → PlayerSystem.AddNewOwnedCharacter", "Owned → dust + engram conversion"]),
        (1350, "ItemData", ["InventorySystem.AddItem", "stored in player.json inventoryItems"]),
    ]
    for x, title, lines in boxes:
        rbox(d, (x, 520, x + 620, 720), title, lines, fill=WHITE, center=False)
        arrow(d, (1050, 455), (x + 310, 520))
    d.rounded_rectangle((120, 790, 1970, 960), radius=16, fill=TINT, outline=HAIR, width=3)
    d.text((150, 815), "Atomicity is the caller's job", font=font(28, bold=True), fill=RUST)
    body = ("Gacha validates the whole batch, then spends gems, then grants. A failed grant is logged; a currency refund is not implemented. "
            "Bundles and objectives validate before spending. Nothing in RewardSystem spends currency itself.")
    yy = 862
    for ln in wrap(d, body, font(24), 1770):
        d.text((150, yy), ln, font=font(24), fill=INK)
        yy += 31
    note(d, 120, 990, "Show results with RewardSystem.ShowRewardPopup(rewards, amounts). Wait on IsPopupOpen when the next step must not race the popup.", 1850)
    save(im, "fig_reward_dispatch.png")


# ---------------------------------------------------------------- 7. gacha pipeline
def fig_gacha_pipeline():
    im, d = new("Chapter 6 · gacha", "A pull, step by step")
    steps = [
        ("1", "Validate", "Banner id, cost ≥ 0, entries present,\nrates sum to 100%, pity rarity exists,\nfeatured reward is a UR entry."),
        ("2", "Price", "cost = round(gachaCost × pulls\n× (1 − discount / 100)).\nGems are checked before rolling."),
        ("3", "Roll", "pity++ ; at the threshold force the\npity rarity and reset. Otherwise roll\nN/R/SR/UR, then 50% featured on UR."),
        ("4", "Duplicates", "Owned character or a repeat inside\nthe same batch → dust + engram\ninstead of a second unit."),
        ("5", "Commit", "CanGrantRewards first, then\nSpendGems, then GrantRewards.\nOnly then is pity saved."),
        ("6", "Reveal", "Save gacha.json, fire OnPullCompleted,\nhand results to the reveal UI or\nthe reward popup."),
    ]
    for i, (num, head, body) in enumerate(steps):
        x = 110 + (i % 3) * 645
        y = 225 + (i // 3) * 385
        d.rounded_rectangle((x, y, x + 600, y + 300), radius=18, fill=WHITE, outline=HAIR, width=3)
        d.ellipse((x + 22, y + 22, x + 82, y + 82), fill=NAVY)
        tw = text_w(d, num, font(28, bold=True))
        d.text((x + 52 - tw / 2, y + 34), num, font=font(28, bold=True), fill=WHITE)
        d.text((x + 100, y + 27), head, font=font(31, bold=True), fill=NAVY)
        yy = y + 105
        for ln in body.split("\n"):
            d.text((x + 26, yy), ln, font=font(22), fill=INK)
            yy += 30
        if i % 3 < 2:
            arrow(d, (x + 600, y + 150), (x + 645, y + 150), head=12)
        elif i < 3:
            # wrap from the end of the top row to the start of the bottom row
            elbow(d, [(x + 300, y + 300), (x + 300, y + 345),
                      (110 + 300, y + 345), (110 + 300, y + 385)], head=12)
    note(d, 110, 990, "Pity is per banner (gachaId). A natural PityRarity pull resets it too, so the counter measures pulls since the last top-rarity result.", 1880)
    save(im, "fig_gacha_pipeline.png")


# ---------------------------------------------------------------- 8. payment sequence
def _sequence(kicker, title, actors, messages, note_text=None, pitch=66):
    im, d = new(kicker, title)
    left, right = 130, 1970
    names = actors
    gap = (right - left) / (len(names) - 1)
    xs = [left + i * gap for i in range(len(names))]
    top = 250
    bottom = min(930, top + 55 + len(messages) * pitch - pitch + 60)
    for i, (x, name) in enumerate(zip(xs, names)):
        f = font(25, bold=True)
        half = max(120, text_w(d, name, f) / 2 + 24)
        d.rounded_rectangle((x - half, top - 70, x + half, top - 10), radius=12, fill=NAVY, outline=NAVY)
        tw = text_w(d, name, f)
        d.text((x - tw / 2, top - 52), name, font=f, fill=WHITE)
        d.line([(x, top), (x, bottom)], fill=HAIR, width=3)
    y = top + 55
    for msg in messages:
        a, b, text, style = msg
        x0, x1 = xs[a], xs[b]
        color = RUST if style == "rust" else NAVY
        dashed = style == "dash"
        arrow(d, (x0, y), (x1, y), color=color, width=4, head=13, dashed=dashed)
        f = font(21)
        tw = text_w(d, text, f)
        mx = (x0 + x1) / 2
        d.rectangle((mx - tw / 2 - 7, y - 33, mx + tw / 2 + 7, y - 5), fill=PAPER)
        d.text((mx - tw / 2, y - 32), text, font=f, fill=color)
        y += pitch
    if note_text:
        note(d, 130, bottom + 20, note_text, 1840)
    return im, d


def fig_payment():
    im, d = _sequence(
        "Chapter 6 · payments", "Buying a bundle",
        ["Game (WebGL)", "Worker", "Midtrans", "KV"],
        [
            (0, 1, "POST /orders { productId, playerId }", "navy"),
            (1, 3, "store order · status pending", "navy"),
            (1, 2, "create Snap transaction", "navy"),
            (2, 1, "token + redirectUrl", "navy"),
            (1, 0, "{ orderId, token, amount }", "navy"),
            (0, 2, "Snap checkout · player pays", "dash"),
            (2, 1, "POST /midtrans/notify (signed)", "rust"),
            (1, 3, "status paid", "navy"),
            (0, 1, "GET /orders/:id (poll)", "navy"),
            (1, 0, "{ status: paid }", "navy"),
            (0, 1, "POST /orders/:id/claim", "navy"),
            (1, 0, "{ status: claimed } — once", "navy"),
        ],
        "The client never sends a price. The Worker reads it from catalog.json, verifies the Midtrans signature, and refuses a second claim for the same order.",
        pitch=54,
    )
    save(im, "fig_payment_flow.png")


# ---------------------------------------------------------------- 9. damage pipeline
def fig_damage():
    im, d = new("Chapter 7 · combat", "From a hit to a health bar")
    stages = [
        ("Hit source", "Projectile.BoxCast, an EX skill,\nor CounterMechanics.Damage"),
        ("Matchup", "CounterMechanics.GetMultiplier\n×2.0 / ×1.0 / ×0.4"),
        ("Shield", "Shield.Absorb(ref amount)\nfully blocked → popup 0"),
        ("Multiplier", "Health.IncomingDamageMultiplier"),
        ("Mitigation", "Player: armor × 100/(100+armor)\nEnemy: flat defensePower"),
        ("Floor", "MinHealth (story battles)\nstops HP at the floor"),
        ("Events", "OnDamaged · OnAnyDamaged\nOnHealthChanged · OnDeath"),
    ]
    for i, (head, body) in enumerate(stages):
        x = 110 + (i % 2) * 1000
        y = 215 + (i // 2) * 208
        fill = NAVY if i == 0 else WHITE
        tc = WHITE if i == 0 else NAVY
        bc = "#dbe5ef" if i == 0 else INK
        rbox(d, (x, y, x + 880, y + 165), head, body.split("\n"), fill=fill, title_color=tc, body_color=bc)
        if i % 2 == 0 and i < len(stages) - 1:
            arrow(d, (x + 880, y + 82), (x + 1000, y + 82), head=12)
        elif i % 2 == 1:
            arrow(d, (x + 440, y + 165), (x + 440, y + 208), head=12)
    note(d, 110, 1030, "The hierarchy multiplier is applied before Health.TakeDamage, so shields and armor only ever see the final incoming number. CombatEventBus receives the same hit for team damage and kill counters.", 1880)
    save(im, "fig_damage_pipeline.png")


# ---------------------------------------------------------------- 10. story flow
def fig_story():
    im, d = new("Chapter 8 · story", "A story is a list of segments")
    rbox(d, (520, 215, 1560, 320), "StoryData", ["StorySegment[]: Dialogue or Battle, played in order"],
         fill=NAVY, title_color=WHITE, body_color="#dbe5ef", center=True)
    rbox(d, (110, 420, 760, 590), "Dialogue segment",
         ["Load 11_StoryScene", "StorySceneController → StoryDialogueUI"], center=True)
    rbox(d, (900, 420, 1560, 590), "Battle segment",
         ["LevelSystem.PrepareLevel(level, fixedTeam)", "Load 05_GameplayScene"], center=True)
    arrow(d, (700, 320), (430, 420), label="dialogue", label_offset=(0, -28))
    arrow(d, (1230, 320), (1230, 420), label="battle", label_offset=(0, -28))
    rbox(d, (900, 680, 1560, 860), "StoryBattleController",
         ["intercepts victory and defeat", "reports to StorySystem.ReportBattleResult"], center=True)
    arrow(d, (1230, 590), (1230, 680))
    rbox(d, (110, 680, 700, 860), "End of list",
         ["first-clear rewards", "CompleteLevel(storyId) → NextStory"], center=True)
    arrow(d, (900, 770), (700, 770), label="last segment", label_offset=(0, -26))
    # loop back into StoryData for the next segment
    d.line([(1560, 770), (1810, 770)], fill=NAVY, width=5)
    d.line([(1810, 770), (1810, 267)], fill=NAVY, width=5)
    arrow(d, (1810, 267), (1560, 267), label="next segment", label_offset=(0, -28))
    note(d, 110, 930, "Leaving a story battle by any other scene load abandons the story. Rewards are granted on the first completion only; the completed id lives in the same set as stages.", 1880)
    save(im, "fig_story_flow.png")


# ---------------------------------------------------------------- 11. UI tokens
def fig_ui():
    im, d = new("Chapter 9 · interface", "The interface kit")
    # rarity palette, straight from RarityStyle
    d.text((110, 205), "Rarity (RarityStyle)", font=font(25, bold=True), fill=NAVY)
    rar = [("N", "#d9d9d9", "0.85, 0.85, 0.85"), ("R", "#8cf2ff", "0.55, 0.95, 1.00"),
           ("SR", "#bf80ff", "0.75, 0.50, 1.00"), ("UR", "#ffd140", "1.00, 0.82, 0.25")]
    y = 255
    for name, col, rgb in rar:
        d.rounded_rectangle((110, y, 200, y + 70), radius=10, fill=col, outline=HAIR, width=2)
        d.text((216, y + 6), name, font=font(24, bold=True), fill=INK)
        d.text((216, y + 38), rgb, font=font(19, mono=True), fill=MUTED)
        y += 86
    # character types, straight from HierarchyGuide
    d.text((470, 205), "Character type (HierarchyGuide)", font=font(25, bold=True), fill=NAVY)
    types = [("ABSTRACT", "#C77DFF"), ("SIMPLE", "#5FB8FF"), ("SPECIAL", "#FFD447"),
             ("PRIMORDIAL", "#6CFF8A"), ("ANOMALY", "#FF5A6E")]
    y = 255
    for name, col in types:
        d.rounded_rectangle((470, y, 500, y + 30), radius=6, fill=col, outline=None)
        d.text((516, y - 2), name, font=font(19, bold=True, mono=True), fill=INK)
        d.text((690, y - 2), col, font=font(18, mono=True), fill=MUTED)
        y += 47
    d.text((470, 490), "Accent cyan #19F0FF · muted #8FA9B5", font=font(19, mono=True), fill=MUTED)
    # type specimen
    d.text((900, 205), "Type", font=font(25, bold=True), fill=NAVY)
    d.rounded_rectangle((900, 250, 1500, 800), radius=18, fill=NAVY_DARK, outline="#19f0ff", width=3)
    d.text((935, 285), "CONCEPT WARS", font=font(46, game=True), fill="#8cf2ff")
    d.text((935, 360), "Abaddon Bold", font=font(23), fill="#dbe5ef")
    d.text((935, 405), "Body copy uses the same pixel face", font=font(23, game=True), fill=WHITE)
    d.text((935, 445), "at smaller sizes.", font=font(23, game=True), fill=WHITE)
    d.text((935, 520), "Units   Waves   160 Gems", font=font(25, game=True), fill="#19f0ff")
    d.text((935, 570), "Hierarchy tags", font=font(22, bold=True), fill="#dbe5ef")
    for i, (name, col) in enumerate(types):
        d.text((935, 610 + i * 34), "> " + name, font=font(21, mono=True), fill=col)
    # frame mock
    d.text((1560, 205), "Frame", font=font(25, bold=True), fill=NAVY)
    d.rounded_rectangle((1560, 250, 1990, 780), radius=18, fill=WHITE, outline=HAIR, width=3)
    d.rounded_rectangle((1600, 300, 1950, 720), radius=6, fill=NAVY_DARK, outline="#19f0ff", width=5)
    for cx, cy, dx, dy in [(1600, 300, 1, 1), (1950, 300, -1, 1), (1600, 720, 1, -1), (1950, 720, -1, -1)]:
        d.line([(cx, cy), (cx + dx * 48, cy)], fill="#19f0ff", width=8)
        d.line([(cx, cy), (cx, cy + dy * 48)], fill="#19f0ff", width=8)
    d.text((1635, 335), "Panel title", font=font(28, game=True), fill="#8cf2ff")
    d.text((1635, 400), "Dark panel, cyan", font=font(22, game=True), fill=WHITE)
    d.text((1635, 435), "hairline, corner", font=font(22, game=True), fill=WHITE)
    d.text((1635, 470), "brackets.", font=font(22, game=True), fill=WHITE)
    d.rounded_rectangle((1635, 580, 1915, 650), radius=8, fill=NAVY, outline="#19f0ff", width=2)
    d.text((1662, 600), "BUTTON", font=font(24, game=True), fill="#8cf2ff")
    note(d, 110, 860, "Many scene placeholders ship with alpha 0 or the Sliced type. Code that assigns a sprite at runtime must also set color = white, Image.Type.Simple and preserveAspect.", 1850)
    save(im, "fig_ui_tokens.png")


# ---------------------------------------------------------------- 12. cloud sync
def fig_cloud():
    im, d = _sequence(
        "Chapter 10 · server", "Login and cloud saves",
        ["Game", "Worker", "KV", "Resend"],
        [
            (0, 1, "POST /auth/request { email }", "navy"),
            (1, 3, "email a 6-digit code", "rust"),
            (1, 2, "store hashed code · 10 min", "navy"),
            (0, 1, "POST /auth/verify { email, code }", "navy"),
            (1, 0, "session token · 30 days", "navy"),
            (0, 1, "GET /save (at boot)", "navy"),
            (1, 2, "save:<account> + revision", "navy"),
            (1, 0, "{ revision, files }", "navy"),
            (0, 1, "PUT /save { revision, files }", "navy"),
            (1, 2, "accept or 409 conflict", "navy"),
        ],
        "The device uploads five seconds after the last local save. A 409 means both sides changed since the last sync: the game asks which progress to keep.",
    )
    # annotate conflict branch on the side
    d.rounded_rectangle((1400, 600, 1960, 720), radius=12, fill=TINT, outline=RUST, width=3)
    d.text((1425, 618), "Conflict", font=font(25, bold=True), fill=RUST)
    d.text((1425, 655), "cloud vs this device", font=font(23), fill=INK)
    d.text((1425, 686), "level · stages · chapters", font=font(21), fill=INK)
    save(im, "fig_cloud_sync.png")


# ---------------------------------------------------------------- 13. deploy
def fig_deploy():
    im, d = new("Chapter 11 · release", "The deploy workflow")
    jobs = [
        ("prepare", "ubuntu-latest", "Turns the three inputs into a build matrix.\nWindows, macOS, WebGL, or all of them."),
        ("build", "windows / macos", "One job per matrix entry, each on its own runner.\nBuildScript.Build in batchmode → artifact."),
        ("deploy", "ubuntu-latest", "Downloads the artifacts, resolves the version,\npushes each platform with butler."),
        ("github-release", "ubuntu-latest", "Runs only when a release tag was given.\nGemini writes the body; files are attached."),
        ("notify", "ubuntu-latest", "Runs after a successful deploy.\nA separate job reports a failed run."),
    ]
    y = 215
    for i, (name, runner, body) in enumerate(jobs):
        d.rounded_rectangle((120, y, 1230, y + 132), radius=16, fill=WHITE, outline=HAIR, width=3)
        d.ellipse((145, y + 36, 205, y + 96), fill=NAVY if i < 3 else RUST)
        tw = text_w(d, str(i + 1), font(26, bold=True))
        d.text((175 - tw / 2, y + 48), str(i + 1), font=font(26, bold=True), fill=WHITE)
        d.text((230, y + 18), name, font=font(29, bold=True, mono=True), fill=NAVY)
        for j, ln in enumerate(body.split("\n")):
            d.text((230, y + 58 + j * 24), ln, font=font(22), fill=INK)
        rw = text_w(d, runner, font(19))
        d.text((120 + 1080 - rw, y + 20), runner, font=font(19), fill=MUTED)
        if i < len(jobs) - 1:
            arrow(d, (675, y + 132), (675, y + 158), head=13)
        y += 158
    # side panel
    d.rounded_rectangle((1290, 215, 1980, 847), radius=18, fill=TINT, outline=HAIR, width=3)
    d.text((1320, 240), "Where things live", font=font(27, bold=True), fill=NAVY)
    items = [
        ("Inputs", "workflow_dispatch: platforms,\nrelease_type, release_tag."),
        ("Version", "leave release_tag empty for an\nunversioned build with no GitHub\nRelease; otherwise v1.2.3-beta."),
        ("Secrets", "UNITY_EMAIL, UNITY_PASSWORD,\nBUTLER_API_KEY, GEMINI_API_KEY,\nDISCORD_WEBHOOK_URL_DEPLOY."),
        ("Variables", "ITCH_*, GAME_DISPLAY_NAME,\nUNITY_PROJECT_PATH, GEMINI_*."),
    ]
    yy = 295
    for head, body in items:
        d.text((1320, yy), head, font=font(23, bold=True), fill=RUST)
        yy += 32
        for ln in body.split("\n"):
            d.text((1320, yy), ln, font=font(21), fill=INK)
            yy += 27
        yy += 16
    note(d, 120, 1030, "There is no PR compile gate. The only automated compile check is the deploy build: an error CS fails the run before anything reaches itch.io.", 1860)
    save(im, "fig_deploy.png")


if __name__ == "__main__":
    fig_layout()
    fig_lifecycle()
    fig_boot()
    fig_scene_flow()
    fig_save_map()
    fig_reward_dispatch()
    fig_gacha_pipeline()
    fig_payment()
    fig_damage()
    fig_story()
    fig_ui()
    fig_cloud()
    fig_deploy()
