# Final round — rules, look and how to rebuild

🌐 **English** · [한국어](../ko/final-round.md)

This round moves the project toward the version we submit. Everything below is built **only from the given assets**: the `[VAMR-BaseResource]` pack (`Texture/minecraft`), the `Models` folder and the `Sounds` folder. Every file copied or converted into `Assets/` is listed in [`docs/asset-sources.csv`](../asset-sources.csv).

## 📏 Rules for this round (keep them)

1. **Given assets only.** No generated or downloaded models, textures, sounds or animations. Three exceptions, each derived from a given file and recorded: normal maps made from the block textures, particle effects using the pack's particle sheet, and UI built from engine UI components with the pack's widget sprites and font. **No AI-generated (AIGC) textures or images**, not even as a starting point for editing, and no AI-upscaled or AI-edited versions of given textures: every texture comes from a given file or from project code (procedural patterns, normal maps derived from the block textures). Geometry assembled in code (primitives, the low-poly pond, the robot arm, cylinders with per-metre UVs) is project code, not an asset.
2. **No guide follows the player.** Instructions appear on **fixed wall terminals** (one per zone). The one exception (round 2) is the lobby **guard**: a target, not a guide. Since round 3 he follows the player everywhere in the annex (corridors, duck room and quiz room included), walks round ponds, and never pushes the player. If the impossible room is swapped while he stands in it, he steps back onto the player's trail out of sight, so he is never found inside "the other" room.
3. **Hints and "stage cleared" live in the scene:** terminals, redstone lamps over doors, placards (dark enamel plate with an amber rule, the console colours), sounds. Never a panel locked to the face.
4. **One UI style** for every console (table below). Take the 90s RTS feel, never copy a real game's logo, icons, font or UI art.
5. **Comfort first:** no effect moves or shakes the camera, no full-view flash, floating things move slowly, players cannot get stuck on stuck-in-the-floor tanks.

## 🎨 UI style spec (90s RTS console)

| Item | Spec |
|---|---|
| Frame | `widgets.png` framed square, 9-sliced (16 px border) |
| Panel face | `widgets.png` dark bevelled bar, 9-sliced, 97 % opaque |
| Header | `widgets.png` green CRT strip with a code (`TERMINAL A-01`, `ANNEX LINK 07`) |
| Header / button font | Bitmap font from the pack's `font/ascii.png` (8 px cells, point-sampled, whole-number scale 3×–4×). Chinese characters come from **GNU Unifont** (a 16-px pixel font, `Assets/Localization/Fonts/unifont-18.0.02.otf`), Korean from Batang; each is put first in the fallbacks only while its language is selected |
| Body font | Project font (readable in VR); Korean in Batang |
| Colours | Phosphor green `#7DFF6B` (codes), body `#D1F5C7`, amber `#FFB01A` (titles, hint button), alert red `#E0301F`, disabled `#5C5C4F` |
| Buttons | Normal: blue bar with gold edge. Hover/pressed: steel-blue bar. Disabled: dark bar |
| Lamps | `widgets.png` grey (idle), green (active), red blink (new message, 1.8 s) |
| Sizes in VR | Terminal 1.6 × 1.0 m, body text ≥ 30 canvas units (6 cm); console behind the hub platform 1.2 × 1.15 m at 3.5 m |
| Sounds | Every button `clickbutton`, toggle `checkbox.wav`, new message `note/pling.ogg`, enter annex `gamecreated.wav`, pick-up `utext`, cleared `Succession` |

## 🔊 Audio map

| Event | File | 2D / 3D | Loop |
|---|---|---|---|
| Ambience, hub and Lab 01 | `aurb01a`, `aurb01b`, `atra01c`, `atra01f`, `gbroamba` | 3D, 3–8 m around you (music slider) | **no**: one short sound every 2.5–6.5 s, never the same twice in a row, no long silence (round 3) |
| Ambience, Lab 02 forest | `abirj01a–c`, `abirm01a` | as above | no |
| Ambience, Lab 03 / Lab 04 | `atra01c–f` / `atra01d`, `atra01e`, `aurb01b`, `gbroamba` | as above | no |
| Ambience, annex | `gbroamba`, `aurb01a`, `aurb01b`, `atra01c`, `atra01f` | as above | no |
| Hub core strike | `fire/ignite` | 3D | no |
| Hub core thunder (every 35–70 s, quiet) | `ambient/weather/thunder1, 3` | 3D | no |
| Hub drips | `minecraft ambient/cave/cave1,3,7,11` | 3D, every 14–30 s | no |
| Tank explosion | `vgendiea`, `random/explode1–4` | 3D | no |
| Fuse | `random/fuse` | 3D | no |
| Guns (round 4: one sound each) | AK-12 `Machinegun02`, T24 `machinegun`, AK-47 `AK`, NT-1 gatling `laser`, NT-1 beam rifle `laserAssultRifle` | 3D | no |
| Brawl hits | `damage/hit1–3`, `igimob/igimof`, `random/lever`; the soldier's last hit `Hurt01`, knocked flat `Hitdown` | 3D | no |
| Statue hit / blast | `random/lever` (clank) / `explosion01–03` | 3D | no |
| Guard hit / last hit / falls | `igimob/igimof`, `damage/hit1–3` / `Hurt01` / `Hitdown` | 3D | no |
| Rod cast / tick / splash / catch | `random/bow`, `random/click`, `liquid/splash`, `random/orb` | 3D | no |
| Anything dropping into a pond | `liquid/splash`, `splash1`, `splash2` + splash particles | 3D | no |
| Picking up (rod, rifle, crate, key) | `utext` | 3D | no |
| Any button (hub menu, terminals, rack) | `clickbutton` | 2D / 3D | no |
| A lab or the annex cleared | `Succession` | 2D | no |
| Duck "quack" | `mob/villager/haggle1–3` | 3D | no |
| Wrong answer (socket, duck) | `failed` | 3D | no |
| Hub party beat (after the annex is cleared) | `note/bass`, `random/click`, `note/pling` | 3D from the stage | for 75 s after each arrival in the hub |

The `.ogg` files in `Sounds/` are Ogg **Opus**, which Unity cannot import; `Tools/import_final_round_assets.py` changes only their container to WAV (ffmpeg, same audio).

## 🧱 Texture palette (round 3)

All from the given pack (`Texture/minecraft`), applied by the pixel pass (`DEPTHLAB ▸ Pixel Textures`). "Picture" textures are mapped once per face and keep their colours; the rest tile once per metre.

| Where | Pack texture |
|---|---|
| Lab 02 canopy, near / middle and far | `leaves_oak_opaque` tinted `#135A66` at full strength / `leaves_spruce_opaque` (full tint) |
| Lab 02 trunks / ground | `log_birch` / `dirt_podzol_top` |
| Annex room A (ducks) / room B (quiz) | `sandstone_normal` / `prismarine_bricks` |
| Other floors (labs, annex) | `stone_diorite_smooth`, brighter than the old stone bricks |
| Crates | `woodenbox` (picture) |
| Fuse tanks | a `tnt_side` keg strapped on top (picture) |
| Quiz-room wall plug that gets blown open | `stonebrick_cracked` |
| Lab 04 receiver / emitter | `dispenser_front_horizontal` eye behind the receiver / glowing `glowstone_top` behind the emitter (pictures) |
| Terminal casing / speaker | `command_block_front` / `noteblock` (pictures) |
| Key socket | `stonebackground` (picture) |
| Lobby and hall posters | `hay_block_side` "WANTED" bill (picture) |
| Normal maps | the pack's `stone_n` and `planks_oak_n` (green flipped: the pack uses the DirectX convention); the others derived from the colour textures as before |
| VR comfort vignette | `misc/vignette` (brightness × 2.4 as opacity), only while the stick moves or turns you |

## 🎉 Hub crowd (round 3)

- Four new soldiers from `Models/Man` (`ENG_infantry`, `ENG_light_infantry`, `ENG_marine` in the marine uniform `tno_ENG_marine_diffuse`, `ENG_air_assault`) are skinned from their own skeletons and posed in code: two cheer the robot fight, one patrols the left side, one salutes at the annex console when you come close.
- The fight has rounds: the soldier has three points; the robot's hit that leaves him one point draws `Hurt01`, the next one knocks him flat (`Hitdown` when he lands), he gets up and it starts again.
- Once the annex is cleared, everybody (the robot, the brawl soldier, the four soldiers and the off-duty annex guard) dances on the planked **stage on the left of the lobby**, to a beat made from the pack's note sounds. This is for the session only; a new session starts with a quiet hub.
- The other new models: Big Ben leaning out of a dome of rock (back right), a Type 20 nose-dived into the floor (front right), an Sd.Kfz. 234 rammed into the right wall.

## 🔧 Annex fixes (round 3)

| Note | Cause | Fix |
|---|---|---|
| PROB11: after climbing the tank you stay up there | The scene's player rig never had the gravity component (`DepthLabPlayerSafety`), so the capsule only ever moved sideways | Gravity is added for the annex (free-roam) only. In the hub the round arrival platform is 0.3 m high, more than the capsule can step, so gravity there would leave a tutorial player stuck beside it. `R` puts you back on the last floor you stood on |
| Robot arm stands on the floor | The standing terminals had a floor arm | The arm hangs from the ceiling (plate, turret, drop rod, three joints) and slowly turns the screen towards you |
| PROB14: the guard gets stuck in the pond, no splash | The pond had no keep-out, and nothing watched the water | The guard walks round the bank; anything that falls into the water splashes (particles plus `liquid_splash`) |
| PROB17: the guard stays out of the duck room and corridors | His allowed zones did not include them | He follows into every zone; when room A/B swaps under him he is put back on your trail |
| PROB19: no rod in the finale | The rod stayed on the hall rack | When the finale starts the rod waits on a second rack in the quiz room |
| PROB20: the rifle comes back to the hub in your hand | Clearing did not stow the held items | Clearing or leaving the annex empties both hands and puts the rod and rifles back |
| Ducks: no play after solving, purpose unclear | The task ended on a line of text | After the right answer the ducks waddle into a row, smallest to largest, so you see the size difference; then each click is a quack and a hop |

## 🪧 Round 4 (2026-12-11)

| Note | Change |
|---|---|
| The signs are too big, too loud, and get in the way | Every annex sign is 45 % of its old size, with dimmer text and a thin dim rule; the wall terminals still carry the instructions |
| Direction on the walls | Muted amber arrows on the hall and corridor walls (never on the walls that swap with the impossible room). Each group shows only while it helps: lobby → hall door, hall → key ledge, hall → corridor door once the key is out, corridor → duck room, then round the U to the other door, and in the quiz room → the blocked exit |
| Why does the small tank have a bomb on it? | The powder keg is gone; the tank is one odd thing among many. Hooking it does nothing special now: reel it **into your hand** and it throbs for half a second and explodes (shooting it still blows it up at once) |
| Shooting the tank in the finale gets you stuck | Two holes closed. A finale tank blown up before the pointing answer starts the finale grows back after 4 s (it used to stay gone, so the breach could never open). And the tank jammed in the exit takes bullets: three hits during the finale blow it and the wall plug out |
| Weapon sounds | AK-12 (the first gun) `Machinegun02`; the new **T24** (second stand beside the AK-12) `machinegun`; AK-47 `AK`; the NT-1's three-barrel gatling `laser`; the Gundam's beam rifle `laserAssultRifle`. The gatling and the beam rifle are now working guns once fished down, cut to a size a person can hold |
| The plane in the hub sky | The **Tu-22** circles the open sky over the hub walls. Beside it flies a wingman in a T-pose, face down, picked at random from the eight soldiers each time the hub shows |
| The new humans | The two **Turkmen** soldiers (infantry, cavalry) chat on the left of the hub (they keep chatting during the party). In **Lab 02**, a random four of the eight soldiers fly like birds above the trees, flapping their arms |
| New given files | `Models/Plane/TU22`, `Models/Man/Turkmen_*` (skinned), `Models/Weapon/T24_weapon`, `Models/Buildings/forbiddencity` (converted, not placed yet); sounds `AK`, `laser`, `laserAssultRifle`, `negative` (converted, `negative` not used yet). All listed in [asset-sources.csv](../asset-sources.csv) |

## 📸 Review screenshots (desktop editor)

<table>
  <tr>
    <td width="50%"><img src="../images/final-round/01-hub-front.png" alt="hub"></td>
    <td width="50%"><img src="../images/final-round/07-hall-north.png" alt="hall"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/10-hall-explosion.png" alt="explosion"></td>
    <td width="50%"><img src="../images/final-round/18-finale-breach.png" alt="finale"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/36-hub-party.png" alt="hub party after clearing"></td>
    <td width="50%"><img src="../images/final-round/41-duck-reveal.png" alt="ducks lined up smallest to largest"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/24-terminal-robot-arm.png" alt="terminal on a ceiling arm"></td>
    <td width="50%"><img src="../images/final-round/40-pond-splash.png" alt="pond"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/42-hub-chinese-unifont.png" alt="hub menu in Chinese, GNU Unifont"></td>
    <td width="50%"><img src="../images/final-round/30-tank-turret-view.png" alt="on the tank turret"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/43-menu-language-button.png" alt="main menu with the LANGUAGE button under the chapter cards"></td>
    <td width="50%"><img src="../images/final-round/44-hub-sky-flight.png" alt="the Tu-22 and its T-posing wingman over the hub"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/45-lab02-human-birds.png" alt="soldiers flying like birds in Lab 02"></td>
    <td width="50%"><img src="../images/final-round/50-hub-turkmen.png" alt="the two Turkmen soldiers chatting in the hub"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/46-lobby-arrows.png" alt="arrows on the lobby wall pointing at the hall door, smaller signs"></td>
    <td width="50%"><img src="../images/final-round/48-corridor-arrows.png" alt="arrows in the corridor"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/47-weapon-stands.png" alt="the AK-12 and T24 stands"></td>
    <td width="50%"><img src="../images/final-round/49-finale-jam-shot.png" alt="three shots blow the jammed tank out of the exit"></td>
  </tr>
</table>

## 🔁 Rebuild

| Menu | What it does |
|---|---|
| DEPTHLAB ▸ Final Round ▸ Apply All (Open Scene) | Hub walls, brawl, hub oddities and ambience; annex rebuild; reflectance rule; z-fighting fixes and audit. Safe to run again |
| DEPTHLAB ▸ Final Round ▸ Play-Mode Review (Screenshots + Checks) | Plays the scene and writes `Logs/FinalRoundReview.txt` and `docs/images/final-round/*.png` |

After changing geometry, check the Console for **0 visible z-fighting pairs**.

## 🥽 Build and install on Meta Quest 3

| Step | How |
|---|---|
| 1. Packages (once) | **DEPTHLAB ▸ Quest ▸ 1. Add OpenXR Packages** (OpenXR 1.19 brings XR Plug-in Management 4.7) |
| 2. Settings | **DEPTHLAB ▸ Quest ▸ 2. Configure for Meta Quest**: OpenXR on Android only with Meta Quest support and the Touch / Touch Plus / Touch Pro profiles, multiview, Vulkan, ASTC, IL2CPP ARM64, API 32–34, package `com.depthlab.vamr`. Windows keeps no XR loader |
| 3. APK | **DEPTHLAB ▸ Quest ▸ 3. Build Quest APK** writes `Builds/Quest/DepthLab-Quest.apk` (~77 MB; git-ignored). Windows long paths are off on the dev PC, so build from a short drive letter: `subst Q: "<project folder>"`, open `Q:\`, build, then `subst Q: /D` |
| 4. Headset | Meta developer account → Developer Mode in the Meta Horizon phone app → USB-C cable → in the headset, allow USB debugging |
| 5. Install | `adb install -r Builds/Quest/DepthLab-Quest.apk` (adb is in Unity's `AndroidPlayer/SDK/platform-tools`); the app is under **Library ▸ Unknown sources** as "My project" |
| 5b. Install without adb | If Windows lists only the headset's Link interfaces (no ADB interface), allow file access in the headset, copy the APK into its **Download** folder, then in the headset: AnExplorer file manager (Horizon Store) ▸ Download ▸ tap the APK ▸ tap it again in System Files ▸ Install / Update. Developer Mode must be on |
| 6. Logs | `adb logcat -s Unity` while playing. Without adb, the Quest build writes `Android/data/com.depthlab.vamr/files/depthlab-quest-log.txt` (XR devices, head and controller poses, warnings and errors), readable over USB file transfer; telemetry files as in the annex doc |

Unity's Android module (Android Build Support, OpenJDK 17, SDK/NDK r27c) was added to the 6000.6.8f1 editor on 2026-12-10.

**What changes on the headset.** The build step `DepthLabQuestBuildFixes` runs for Android builds only (the editor scene and the desktop build stay as they are):

| Change | Why |
|---|---|
| Strips the XR Device Simulator | Its script was disabled, but its device manager stayed enabled in the scene. On the headset it deleted the real HMD from the Input System and added frozen simulated devices: the view ignored head movement (dizziness), the rays stayed fixed and the menu could not be clicked. Found in the first Quest 3 session |
| Controllers follow the aim pose | The rays point where the controller points, as in Meta's own menus, instead of along the grip |
| Rays grab with Grip | Objects out of arm's reach can be picked up; trigger stays the UI click. An XR Interaction Group gives the hand's direct grab priority over its ray |

For every platform: a **LANGUAGE** button under the four chapter cards on the main menu (the headset has no <kbd>L</kbd>), VR stick movement and snap turn in the hub, and the fishing rod charges while the trigger is held (ticks and a growing buzz), with a swing adding power.

## 🥽 Headset playtest checklist

| # | Do this | Expect |
|---|---|---|
| 1 | Start in the hub, look around | Brick walls, no glyph rain; robot and soldier fighting on the right; a tank stuck in the left wall; parts drifting slowly overhead; floor without mirror reflections |
| 2 | Turn round | Annex console on a metal stand behind the platform, readable, buttons react to the ray |
| 3 | Enter the annex | Lobby terminal shows the first instruction, lamp blinks, a short beep; no robot follows you |
| 4 | Walk into the hall, then up the nose-dived tank's barrel | Hall terminal updates; a low-poly pond with moving water; you walk up the barrel onto the turret (about 34°, no snagging) and can cast at the key from there |
| 5 | Look at a mobile-suit statue, then shoot it eight times | It floats over a glowing pedestal, turns slowly, wears a halo; it blows apart without camera shake and reforms about 15 s later |
| 6 | Take the rifle (stand right of the rod rack), fire at a crate; then the T24 on the next stand | Flash at the muzzle, shot sound (AK-12 `Machinegun02`, T24 `machinegun`), controller buzz, the crate is pushed; your view does not move |
| 7 | Press B/Y | The rifle drops and falls; click it to take it again |
| 8 | Take the rod, press B/Y twice (catch, then rod) | The rod drops; click to pick it up; dropped out of reach, it is back on the rack in about 2 s |
| 9 | Cast at the small tank in the pond and reel it all the way in | Nothing happens on the hook; when it reaches your hand: fuse hiss, it throbs, it explodes after ~0.5 s, props nearby are thrown, no camera shake, no blinding flash; it is back ~10 s later |
| 10 | Finish plate → fish → socket → ducks → walk → point | Door lamps turn green as each door opens |
| 11 | In the quiz room, reel the tank in the floor pool into your hand (or shoot the jammed tank three times) | The jammed tank and the wall plug blow away; walk out through the breach into the first corridor; the annex finishes |
| 12a | In the lobby, walk away from the guard; shoot him | He follows at a polite distance, flashes red at each hit and goes down after five; he gets up about 12 s later |
| 12b | Cast at the floating AK-47 and reel it in; then the floating gatling and beam rifle | The rod goes back on its rack and the gun is in your hand, ready to fire (`AK`, `laser`, `laserAssultRifle`) |
| 12c | In the hub, look at the core for a minute | Lightning arcs and strikes, the hall is lit by it, no flashing of the whole view |
| 13 | In the duck room, pick the biggest duck, then click the ducks | They waddle into a row behind the rail, smallest to largest (the last is almost three times the first); each click: a quack and a hop |
| 14 | Walk the corridors and rooms with the guard behind you | He follows into the corridors, the duck room and the quiz room, walks round the pond; anything dropped in the water splashes |
| 15 | Start the finale | The rod lies on the quiz room's rack |
| 16 | Finish the annex with the rifle in your hand | Back in the hub your hands are empty; everybody dances on the stage on the left |
| 17 | Climb the tank, then walk off its edges | You drop back to the floor every time; only on the west side does the hall wall stop you on the tank (the hull touches it), and walking back east brings you down |
| 18 | In VR, move and turn with the stick | The edge of the view darkens briefly and clears when you stop |
| 19 | Walk the annex following only the wall arrows | They lead from the lobby to the hall, the key, the corridor, the duck room, round the U and to the quiz room's exit; none points at a door still shut for your task |
| 20 | In the hub, look up | The Tu-22 circles above the walls with a T-posing soldier beside it (a different one on some visits) |
| 21 | Start Lab 02 and look up | Four soldiers flap over the trees like birds; the hidden path still works |
| 12 | Throughout | Comfort (no dizziness), text readable, volumes balanced: **headset only, not testable in the simulator** |

## ⚖️ Asset notes

- The Minecraft textures and sounds come from a resource pack; Mojang's terms limit their use outside the game. Fine for the course, check before publishing publicly.
- Several files in `Sounds/` are named like 1990s RTS game sounds. If they were taken from a commercial game, do not distribute them publicly; replace them first.
- The UI only takes the *feel* of 90s RTS consoles; no logos, icons, fonts or art from any game are used.
- Round 3: the project owner confirmed the project is for internal (course) use only, so the licence limits above are noted, not blocking.
- Chinese UI font: **GNU Unifont 18.0.02**, downloaded from unifoundry.com with the user's OK (2026-12-10) and kept unmodified in `Assets/Localization/Fonts/` with its licence note (SIL OFL 1.1, or GPL-2+ with the font-embedding exception). Unlike Batang (a Windows system font, read from the installed fonts), it ships with the project.
