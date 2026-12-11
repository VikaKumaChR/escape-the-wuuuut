<p align="center">
  <img src="docs/images/hero.png" alt="TERMINAL WUT-01: Escape the Distorted Space, a VR lab for depth perception that fools you on purpose. Beside it, screens of the hub party, the duck lineup and a tank blowing up in a pond; on the floor, one crate at three sizes and five ducks from far to near" width="100%">
</p>

<p align="center">
  <b>English</b> · <a href="README.ko.md">한국어</a>
</p>

<p align="center">
  <a href="https://github.com/VikaKumaChR/escape-the-wuuuut/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/VikaKumaChR/escape-the-wuuuut?style=flat-square&label=release&color=FFB01A&labelColor=0b0f0a"></a>
  <img alt="Meta Quest 3 APK" src="https://img.shields.io/badge/Meta%20Quest%203-APK-7DFF6B?style=flat-square&labelColor=0b0f0a">
  <img alt="Unity 6000.6.8f1" src="https://img.shields.io/badge/Unity-6000.6.8f1-D1F5C7?style=flat-square&logo=unity&logoColor=white&labelColor=0b0f0a">
  <img alt="URP 17.6" src="https://img.shields.io/badge/URP-17.6-D1F5C7?style=flat-square&labelColor=0b0f0a">
  <img alt="XR Interaction Toolkit 3.3.2" src="https://img.shields.io/badge/XRI-3.3.2-D1F5C7?style=flat-square&labelColor=0b0f0a">
  <img alt="OpenXR 1.19" src="https://img.shields.io/badge/OpenXR-1.19-D1F5C7?style=flat-square&labelColor=0b0f0a">
  <img alt="UI languages" src="https://img.shields.io/badge/UI-EN%20%7C%20%ED%95%9C%EA%B5%AD%EC%96%B4%20%7C%20%E4%B8%AD%E6%96%87-7DFF6B?style=flat-square&labelColor=0b0f0a">
  <img alt="Ducks: 5, all lying" src="https://img.shields.io/badge/ducks-5%20%28all%20lying%29-FFD83A?style=flat-square&labelColor=0b0f0a">
  <img alt="Status: wuuuuuuuuut" src="https://img.shields.io/badge/status-wuuuuuuuuut~-E0301F?style=flat-square&labelColor=0b0f0a">
</p>

**Escape the Distorted Space** is a VR perception lab built in Unity 6 for the **VAMR (Virtual · Augmented · Mixed Reality)** course.
Four tidy laboratories teach you how your brain judges depth. Then a door opens onto the **Absurd Annex**. There, a crate gets heavier when you hold it up against a far wall, a fishing rod reels in an AK-47, tanks sit in a pond, and five ducks lie to you about their size.

*wuuuuuuuuut~*

> [!TIP]
> **Got a Quest 3?** Take `DepthLab-Quest.apk` from the [latest release](https://github.com/VikaKumaChR/escape-the-wuuuut/releases/latest) and side-load it; no adb needed ([how](#-quick-start)).
> **No headset?** The whole game also runs in the Unity editor with keyboard and mouse.

## ✨ Highlights

<table>
  <tr>
    <td width="64"><img src="docs/images/icons/observe.png" width="48" alt=""></td>
    <td><b>Learn by doing.</b> Binocular disparity, motion parallax, the Ponzo and Müller-Lyer illusions, and reflection. Each becomes a puzzle you solve with your hands and your point of view.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/duck.png" width="48" alt=""></td>
    <td><b>The Absurd Annex.</b> Forced perspective (a held prop keeps its visual angle, so it grows and gains mass against a far wall), cast-and-reel fishing, a room that swaps while your back is turned, and a duck lineup that tests size constancy. Every visit writes a CSV behaviour log for analysis.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/headset.png" width="48" alt=""></td>
    <td><b>Desktop and Meta Quest 3.</b> One scene, one codebase: mouse and keyboard in the editor, OpenXR on the headset. World-space UI that never follows your head, snap turn, and a pause that keeps head tracking alive.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/rod.png" width="48" alt=""></td>
    <td><b>A fishing rod with feelings.</b> Hold the trigger to charge; ticks and a growing buzz tell you how far it will fly. A swing adds power, and twisting your wrist reels it in.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/nova.png" width="48" alt=""></td>
    <td><b>Nova, the robot guide.</b> Reacts to your progress and mistakes in the labs, repeats the goal on request, and gives hints, which cost score. In the annex, instructions live on fixed wall terminals instead, and nothing follows you around (except the guard).</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/complete.png" width="48" alt=""></td>
    <td><b>Scoring and progress.</b> Up to 3 stars per lab from time, mistakes, hints and retries. Labs unlock in order and your best run is saved. Clear the annex and the hub throws a party.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/lang.png" width="48" alt=""></td>
    <td><b>Three languages.</b> English, 한국어 and 中文 from one reviewable <a href="Assets/Localization/Data/strings.csv">string table</a>. Press <kbd>L</kbd> or the <b>LANGUAGE</b> button on the main menu (it works in VR too).</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/reset.png" width="48" alt=""></td>
    <td><b>Built to iterate.</b> Editor scene builders, 19 test files, a desktop review script that plays the game and checks 74 things with screenshots, and a z-fighting reporter.</td>
  </tr>
</table>

## 🧪 The four labs (+1 that makes no sense)

<p align="center"><img src="docs/images/chapters.png" alt="Lab 01 Stereo Room, Lab 02 Parallax Forest, Lab 03 Illusion Corridor, Lab 04 Light Maze, and the Absurd Annex, where a fishing rod has caught a duck" width="100%"></p>

| # | Lab | What you learn | What you do |
|---|---|---|---|
| 01 | **Stereo Room** | Binocular disparity | Put three colored shapes into wireframe targets that sit at three different depths. |
| 02 | **Parallax Forest** | Motion parallax | Look left, then right. Near foliage moves more than far foliage and reveals a hidden path of platforms. |
| 03 | **Illusion Corridor** | Ponzo & Müller-Lyer illusions | Judge whether two cubes and two lines really differ, then see why the background fooled you. |
| 04 | **Light Maze** | Reflection & materials | Aim a light and rotate a mirror until the reflected beam locks onto the receiver. |
| ?? | **Absurd Annex** | Forced perspective, remote manipulation, size constancy, change blindness, spatial updating | Grow a 10 kg crate until the plate reads 60 kg, fish a key off a ledge, resize it to fit a socket, pick the duck that is *really* the biggest, walk a U-shaped corridor while the room changes behind you, point back to where you came in, then blow your way out. |

Full controls and a spoiler walkthrough: **[How to Play](docs/en/how-to-play.md)**. The annex in detail: **[Absurd Annex](docs/en/absurd-annex.md)**.

## 🦆 Inside the Absurd Annex

<table>
  <tr>
    <td width="50%"><img src="docs/images/final-round/41-duck-reveal.png" alt="Five ducks lined up behind a rail, smallest to largest"></td>
    <td width="50%"><img src="docs/images/final-round/32-ak-fished-and-fired.png" alt="An AK-47 fished out of the air, fired at a tank in the pond"></td>
  </tr>
  <tr>
    <td align="center">Five ducks, one visual angle. Answer first, then they line up and confess.</td>
    <td align="center">Cast at the floating AK-47, reel it in, and it's in your hands.</td>
  </tr>
  <tr>
    <td><img src="docs/images/final-round/10-hall-explosion.png" alt="A tank exploding in the pond of the fishing hall"></td>
    <td><img src="docs/images/final-round/25-guard-following.png" alt="The lobby guard standing next to the player"></td>
  </tr>
  <tr>
    <td align="center">Tanks in a pond. Things explode. The camera never shakes (comfort rule).</td>
    <td align="center">The guard follows you everywhere. He never pushes. He is a target, not a guide.</td>
  </tr>
  <tr>
    <td><img src="docs/images/final-round/30-tank-turret-view.png" alt="The view from on top of a tank: two robot statues in the fishing hall"></td>
    <td><img src="docs/images/final-round/36-hub-party.png" alt="Soldiers dancing on the stage in the hub"></td>
  </tr>
  <tr>
    <td align="center">You can climb the tank's barrel. The key is fished from the turret.</td>
    <td align="center">Back in the hub, everybody dances. Even the robot. Especially the robot.</td>
  </tr>
</table>

## 📸 Menus

<table>
  <tr>
    <td width="50%"><img src="docs/images/final-round/43-menu-language-button.png" alt="Main menu in English with the LANGUAGE button under the chapter cards"></td>
    <td width="50%"><img src="docs/images/final-round/42-hub-chinese-unifont.png" alt="Hub menu in Chinese, set in GNU Unifont"></td>
  </tr>
  <tr>
    <td align="center">Main menu · English · <b>LANGUAGE</b> under the chapter cards</td>
    <td align="center">Hub menu · 中文 in GNU Unifont</td>
  </tr>
</table>

More screenshots, one per feature: [Final round › Review screenshots](docs/en/final-round.md#-review-screenshots-desktop-editor).

## 🚀 Quick start

### 🥽 On a Meta Quest 3

1. Download **`DepthLab-Quest.apk`** (~77 MB) from the [latest release](https://github.com/VikaKumaChR/escape-the-wuuuut/releases/latest), on a PC or in the headset's own browser.
2. Install it. The headset needs Developer Mode on.
   - **With adb:** `adb install -r DepthLab-Quest.apk`
   - **Without adb:** put the APK in the headset's **Download** folder (the browser saves it there; from a PC, plug in and allow file access). Then, in the headset, open a file manager such as AnExplorer, go to Download, tap the APK and choose **Install** (or **Update**).
3. Launch it from **Library › Unknown sources**. It is called **My project**. Yes, really.

### 🖥️ In the Unity editor (keyboard + mouse)

1. Install **Unity 6000.6.8f1** with Unity Hub (other versions will ask to upgrade the project).
2. Clone the repository. **On Windows, clone into a short path** such as `C:\dev\`: Unity packages exceed the 260-character path limit when the project sits deep in nested folders.
   ```bash
   git clone https://github.com/VikaKumaChR/escape-the-wuuuut.git
   ```
3. Unity Hub › **Add › Add project from disk** and open the folder. The first import takes a few minutes.
4. Unity opens **`Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity`** by itself (if you still see an empty *Untitled* scene, double-click it in the Project window). Press **▶ Play**, then click inside the **Game** view.
5. Press <kbd>L</kbd>, or **LANGUAGE** on the main menu, to cycle **English → 한국어 → 中文**.

To build the APK yourself: [Final round › Build and install on Meta Quest 3](docs/en/final-round.md#-build-and-install-on-meta-quest-3).

## 🎮 Controls

| Action | Desktop preview | Meta Quest 3 |
|---|---|---|
| Look around | Hold <kbd>RMB</kbd> + move the mouse | Turn your head |
| Move / turn (also in the hub) | <kbd>W</kbd><kbd>A</kbd><kbd>S</kbd><kbd>D</kbd> / <kbd>Q</kbd><kbd>E</kbd> | Left stick / right stick (snap 30°) |
| Press buttons | <kbd>LMB</kbd> click | Ray + trigger |
| Grab, move, drop | Hold <kbd>LMB</kbd> on a colored object · scroll wheel = depth | Point the ray (or touch the object) + hold Grip |
| Fishing rod | Hold <kbd>LMB</kbd> to charge, release to cast · wheel / <kbd>Space</kbd> reels · <kbd>F</kbd> drops | Hold trigger to charge (the buzz grows), release to cast; a swing adds power · twist the wrist or hold A/X to reel · B/Y drops |
| Pause | <kbd>Esc</kbd> | Left menu button |
| Unstuck / language | <kbd>R</kbd> / <kbd>L</kbd> or **LANGUAGE** on the main menu | — / **LANGUAGE** on the main menu |

## 🧭 Game flow

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "monospace", "primaryColor": "#10170e", "primaryTextColor": "#d1f5c7", "primaryBorderColor": "#ffb01a", "lineColor": "#4caf50", "secondaryColor": "#10170e", "tertiaryColor": "#0b0f0a", "textColor": "#4caf50", "edgeLabelBackground": "#0b0f0a"}}}%%
flowchart LR
    MENU([Main menu]) --> TUT[Tutorial<br/>7 practice steps]
    TUT --> MENU
    MENU --> L1[01 Stereo Room<br/>binocular disparity]
    L1 --> L2[02 Parallax Forest<br/>motion parallax]
    L2 --> L3[03 Illusion Corridor<br/>Ponzo · Müller-Lyer]
    L3 --> L4[04 Light Maze<br/>reflection · materials]
    L4 --> FIN([Final summary<br/>stars · best times])
    L4 -. portal opens .-> ANNEX{{"Absurd Annex<br/>crate · rod · socket · ducks<br/>swap room · finale"}}
    ANNEX --> PARTY([Hub party<br/>everybody dances])
    L1 & L2 & L3 & L4 -. Esc .-> PAUSE[Pause · Settings]
    classDef wut fill:#2a0f0b,stroke:#e0301f,color:#ffd8c8
    class ANNEX,PARTY wut
```

## 🏗️ Architecture

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "monospace", "primaryColor": "#10170e", "primaryTextColor": "#d1f5c7", "primaryBorderColor": "#ffb01a", "lineColor": "#4caf50", "secondaryColor": "#10170e", "tertiaryColor": "#0b0f0a", "clusterBkg": "#0b0f0a", "clusterBorder": "#7dff6b", "titleColor": "#ffb01a"}}}%%
flowchart TB
    subgraph RT["Runtime assemblies"]
        LOC["DistortedSpace.Localization<br/>Loc API · string table · font fallback"]
        TS["TwistedSpace.Runtime<br/>forced-perspective puzzle · XR world-space panels"]
        DL["DepthLab.Runtime<br/>app flow · 4 labs · Absurd Annex · HUD · Nova"]
    end
    subgraph ED["Editor assemblies"]
        DLE["DepthLab.Editor<br/>scene builders · Quest build fixes · review"]
        DLQ["DepthLab.Quest.Editor<br/>OpenXR setup · APK build"]
        TSE["TwistedSpace.Editor<br/>XR rig & demo builders"]
        LOCE["DistortedSpace.Localization.Editor<br/>Tools menu"]
    end
    CSV[("strings.csv<br/>zh · en · ko")]
    DL --> TS --> LOC
    DL --> LOC --> CSV
    DLE --> DL
    TSE --> TS
    LOCE --> LOC
```

<details>
<summary><b>📁 Project structure</b></summary>

```text
Assets/
├─ DepthLab/          active game: app flow, 4 labs, HUD, Nova guide, settings
│  ├─ Runtime/        gameplay scripts            (DepthLab.Runtime)
│  │  └─ Absurd/      the annex: crate, rod, ducks, guard, swap room, finale, telemetry
│  ├─ Editor/         scene builders, Quest build fixes, desktop review
│  │  └─ Quest/       OpenXR packages, settings and the APK build
│  ├─ Minecraft/      block textures, UI sheet and font copied from the given pack
│  ├─ Audio/          sounds converted from the given packs
│  ├─ Generated/      generated meshes, materials, audio, font atlases
│  ├─ Nova/, UI/      prefabs
│  └─ Tests/          edit-mode tests
├─ TwistedSpace/      original prototype: forced-perspective puzzle, XR panels, simulator rig
├─ Localization/      EN / KO / ZH string table, runtime and GNU Unifont
├─ Samples/           XR Device Simulator sample (XRI 3.3.2)
└─ Scenes/            untouched SampleScene
Tools/                Python helpers: model conversion, asset import, README art
docs/                 bilingual documentation (en/, ko/), glossary, images
```
</details>

## 🌐 Languages

Every player-facing string is available in **English, Korean and Chinese**: menus, HUD, tutorial, chapter goals, hints, Nova's lines and the annex terminals.
Chinese stays the source text, so nothing in the scenes had to change. Chinese renders in **GNU Unifont**, a 16-px pixel font that ships with the project. Korean renders in **Batang**, loaded at runtime from the fonts installed in Windows (it is not part of this repository); without Batang it falls back to the bundled Noto Sans CJK.
How it works and how to edit translations: **[Localization guide](docs/en/localization.md)**.

## ⚠️ Known issues

- **Quest 3, still to confirm** — Head tracking, rays and menus were checked on a Quest 3 on 2026-12-10. The v1.1 changes (round 4, including the Lab 02 LOOK buttons in VR) have not been tried on the headset yet. Neither has the full playtest checklist, and 72 fps has not been measured.
- **The app is called "My project"** in the headset's library. Renaming it would move the desktop save data, so it stays for now.
- **Windows path length** — a deeply nested project folder breaks some editor windows (Input Actions editor, Render Pipeline Converter). Use a short path.
- **Pre-existing test failures** — EditMode: 216 of 239 pass (2026-12-10). The 23 failures are the same ones as before the Quest work, and the original import already failed them; see T12 and T19 in the [dev plan](docs/en/dev-plan.md). PlayMode was last run at the midterm (19 of 61 passed).
- **Unity Cloud link** — the project is still linked to the original author's Unity Cloud project, which logs a harmless 403 on startup.
- A **comfort vignette** (the pack's `misc/vignette`) darkens the view edge during VR stick locomotion; there is no settings toggle for it yet.
- Hierarchy object names stay in Chinese on purpose (scripts look them up by name); see the [glossary](docs/glossary.md).

<a id="roadmap"></a>

## 🗺️ How we got here

| When | What happened |
|---|---|
| 2026-11-11 | Midterm prototype: four labs, Nova, English and Korean next to the Chinese original |
| 2026-12-01 | The Absurd Annex: forced perspective, fishing, the impossible room, HCI telemetry, pixel textures from the given pack |
| 2026-12-08 | The annex moves into the main scene; z-fighting hunted down |
| 2026-12-10 | Final round: one-shot ambience, the hub party, the guard, the ducks, GNU Unifont. First Quest 3 build, first dizzy test. Then the fixes and **[v1.0.0](https://github.com/VikaKumaChR/escape-the-wuuuut/releases/tag/v1.0.0)** |
| 2026-12-11 | Round 4: smaller, quieter signs; arrows on the walls; tanks that go off in your hand (no bomb on top); two finale softlocks fixed; a sound per gun and two more working guns; the Tu-22 with a T-posing wingman over the hub; Turkmen soldiers; soldiers flying like birds in Lab 02; the Lab 02 LOOK buttons work in VR: **[v1.1](https://github.com/VikaKumaChR/escape-the-wuuuut/releases/tag/v1.1)** |

The original sprint plan, backlog, risks and teammate checklist: **[Development plan](docs/en/dev-plan.md)**.

## 📚 Documentation

| | English | 한국어 |
|---|---|---|
| How to play | [how-to-play.md](docs/en/how-to-play.md) | [how-to-play.md](docs/ko/how-to-play.md) |
| Development plan | [dev-plan.md](docs/en/dev-plan.md) | [dev-plan.md](docs/ko/dev-plan.md) |
| Localization | [localization.md](docs/en/localization.md) | [localization.md](docs/ko/localization.md) |
| Absurd Annex (pixel textures, puzzles, telemetry) | [absurd-annex.md](docs/en/absurd-annex.md) | [absurd-annex.md](docs/ko/absurd-annex.md) |
| Final round (asset rules, UI style, audio map, Quest build, headset checklist) | [final-round.md](docs/en/final-round.md) | [final-round.md](docs/ko/final-round.md) |
| Twisted Space setup (prototype) | [twisted-space-setup.md](docs/en/twisted-space-setup.md) | [twisted-space-setup.md](docs/ko/twisted-space-setup.md) |
| Twisted Space demo guide (prototype) | [twisted-space-demo-guide.md](docs/en/twisted-space-demo-guide.md) | [twisted-space-demo-guide.md](docs/ko/twisted-space-demo-guide.md) |
| Glossary (中文 · EN · 한국어) | [glossary.md](docs/glossary.md) | |

## 🙏 Credits

- **Textures, UI and pixel font** — block textures, the console sheet `widgets.png` and the bitmap font `ascii.png` come from the project's given `Texture/minecraft` pack (copied to `Assets/DepthLab/Minecraft`). No AI-generated or AI-upscaled images anywhere; see the rules in [Final round](docs/en/final-round.md).
- **Models** — the mobile suit, tanks, soldiers, weapons and Big Ben come from the project's given `Models` folder (converted to `Assets/DepthLab/ReferenceModels` by `Tools/pdx_to_unity.py`).
- **Audio** — the given `Sounds` pack and the pack's own sounds, converted where Unity needed it (every file is listed in [asset-sources.csv](docs/asset-sources.csv)), plus a few procedurally generated tones and themes (`Assets/DepthLab/Generated`).
- **README art** — composited by [`Tools/make_readme_art.py`](Tools/make_readme_art.py) from the files above and screenshots taken in the editor. The ducks are hand-placed pixels.
- **Prototype art** — the original PNG textures and icons of the Twisted Space prototype ([credits](Assets/TwistedSpace/Demo/Art/CREDITS.txt)).
- **Fonts** — Noto Sans CJK SC Medium, © Google / Adobe, [SIL Open Font License 1.1](Assets/TwistedSpace/Demo/Fonts/OFL.txt). GNU Unifont 18.0.02 for Chinese ([licence note](Assets/Localization/Fonts/Unifont-LICENSE.txt)). Batang (바탕) for Korean, a Windows system font read at runtime and not distributed here.
- **Unity packages** — URP, XR Interaction Toolkit (including the XR Device Simulator sample), Input System, TextMeshPro, OpenXR.
- **Team** — roles and meeting notes live in the team's Notion workspace.

<p align="center"><sub>No ducks were harmed. Several were fished.</sub></p>
