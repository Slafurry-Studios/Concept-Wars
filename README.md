# Concept Wars
A pixel-art bullet-hell where you command a squad of living concepts. Ideas have hierarchy. Prove yours is on top.

<p align="center">
  <img src="https://github.com/user-attachments/assets/5f4e4fe4-bab1-40f9-b95b-8679e637a4bc" width="100%" alt="Concept Wars banner" />
</p>

<br>
<p align="left">
  <img src="https://img.shields.io/badge/UNITY-ffffff?style=for-the-badge&logo=unity&logoColor=000000" />
  <img src="https://img.shields.io/badge/STATUS • IN DEVELOPMENT-000000?style=for-the-badge&logo=git&logoColor=ffffff" />
  <img src="https://img.shields.io/badge/MADE BY SLAFURRY STUDIOS-ffffff?style=for-the-badge&logo=gamepad&logoColor=000000" />
</p>

---

## ABOUT
Concept Wars is a vertical bullet-hell shooter set in the Concept World, where ideas take form as Concept Spirits. You lead a squad of three, switch fighters mid-fight, and exploit a hierarchy of types (Abstract, Simple, Special, Primordial and Anomaly) to break every boss. Built in Unity 6.3 for WebGL and desktop, with a story mode, gacha recruitment and cloud saves.

---

## PLAY IT ON
<p align="left">
  <a href="https://slafurrystudios.itch.io/concept-wars"><img src="https://img.shields.io/badge/ITCH.IO-ffffff?style=for-the-badge&logo=itch.io&logoColor=000000" /></a>
</p>

---

## FEATURES
- Squad of three: tag-in bursts, Perfect Switches and counter tag-ins reward well-timed switching
- Type hierarchy: Abstract > Simple > Special > Abstract for double damage, and Primordial and Anomaly as each other's weakness
- 12 Concept Spirits across six roles, each with a signature EX Skill, plus the screen-wiping Annihilator
- Story mode with a prologue and 14 chapters across ten areas
- 30+ stages with a boss every third stage, and Sweep for cleared stages
- ATK Up, DEF Up and Heal power-ups dropped by defeated enemies
- Battle history with damage per character for your last 20 battles (Tab mid-battle, or from Stage Select)
- Gacha recruitment, character upgrades, and daily, weekly and monthly objectives
- Email login with cloud saves, so progress follows you across devices

---

## ARCHITECTURE
Every system is a singleton that registers with a boot loader in `00_Boot`, which initializes systems in priority order before the first menu loads. Gameplay content is data-driven through ScriptableObjects (characters, enemies, levels, stories, objectives).

```
Assets/_Game/
├── 00_Scripts/
│   ├── Core/       — base classes & interfaces (Singleton, GameSystem, LocalSingleton)
│   ├── Systems/    — persistent cross-scene services (Audio, Save, Scene, Pause, Localization)
│   ├── Game/       — gameplay domains: Player, Currency, Characters, Gameplay, Gacha,
│   │                 Level, Reward, Shop, Inventory, Story, Objective, Account
│   ├── UI/         — screens, popups & reusable UI components
│   ├── Utils/      — generic helpers (GameFeel, UI effects, extensions)
│   └── Trailer/    — editor-only trailer recording
├── 01_Objects/     — prefabs & ScriptableObject data, grouped by domain
├── 02_Art/         — sprites, backgrounds, fonts, UI art
├── 03_Audio/       — GameAudioMixer + Music/SFX
├── 04_Scenes/      — 00_Boot … 12_ObjectiveMenu
└── 05_Settings/    — URP, Input
payments/worker/    — Cloudflare Worker: email login, cloud saves, Midtrans payments
```

See [`ARCHITECTURE.md`](./ARCHITECTURE.md) for base classes, naming conventions and design decisions, and [`Modules.md`](./Modules.md) for every module and the public functions other systems use. The battle history and power-up features have their own technical guide: [`docs/technical/Concept-Wars-Battle-Features-Technical-Guide.pdf`](./docs/technical/Concept-Wars-Battle-Features-Technical-Guide.pdf).

---

## GETTING STARTED

### Prerequisites
- Unity `6000.3.25f1` (see `ProjectSettings/ProjectVersion.txt`)
- Git (no Git LFS — binaries are stored as plain blobs)
- Node.js, only if you work on the server in `payments/worker` (see [`payments/README.md`](./payments/README.md))

### Setup
```bash
git clone https://github.com/Slafurry-Studios/Concept-Wars.git
cd Concept-Wars
```
Open the project in Unity Hub, let it import, then open `Assets/_Game/04_Scenes/00_Boot.unity` and press Play.

---

## GITHUB WORKFLOWS

A manual workflow (`unity-itchio-deploy`) builds the game for WebGL, Windows and macOS and deploys it to itch.io, then posts a Discord notification and a GitHub Release with a generated changelog. Setup (secrets/variables) and usage are documented in [`GITHUB_WORKFLOWS.md`](./GITHUB_WORKFLOWS.md).

---

## TECH STACK
![Unity](https://img.shields.io/badge/Unity-000000?style=flat-square&logo=unity&logoColor=ffffff)
![C#](https://img.shields.io/badge/C%23-000000?style=flat-square&logo=csharp&logoColor=ffffff)
![URP](https://img.shields.io/badge/URP-000000?style=flat-square&logo=unity&logoColor=ffffff)
![Cinemachine](https://img.shields.io/badge/Cinemachine-000000?style=flat-square&logo=unity&logoColor=ffffff)
![Newtonsoft.Json](https://img.shields.io/badge/Newtonsoft.Json-000000?style=flat-square&logo=json&logoColor=ffffff)
![Cloudflare Workers](https://img.shields.io/badge/Cloudflare_Workers-000000?style=flat-square&logo=cloudflare&logoColor=ffffff)
![Midtrans](https://img.shields.io/badge/Midtrans-000000?style=flat-square&logoColor=ffffff)

---

## TEAM
| Name | Role |
|---|---|
| Lord Zaini | Project Manager, Game Designer, Unity Programmer, Narrative Designer |
| csw | 2D Artist, Emotional Support Pet |

---

## CONTRIBUTING

Contributions are welcome — see [`CONTRIBUTING.md`](./CONTRIBUTING.md) for setup, architecture rules, and PR guidelines.

To report a vulnerability, please email **slafurrystudios@gmail.com** instead of opening a public issue — see [`SECURITY.md`](./SECURITY.md).

---

## CONNECT
<p align="left">
  <a href="https://github.com/Slafurry-Studios"><img src="https://img.shields.io/badge/GITHUB-ffffff?style=for-the-badge&logo=github&logoColor=000000" /></a>
  <a href="https://www.linkedin.com/company/slafurry-studios/"><img src="https://img.shields.io/badge/LINKEDIN-000000?style=for-the-badge&logo=linkedin&logoColor=ffffff" /></a>
  <a href="https://slafurrystudios.itch.io/"><img src="https://img.shields.io/badge/ITCH.IO-ffffff?style=for-the-badge&logo=itch.io&logoColor=000000" /></a>
</p>
