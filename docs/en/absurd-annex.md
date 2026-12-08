# Absurd Annex — pixel textures, absurd puzzles and HCI telemetry

🌐 **English** · [한국어](../ko/absurd-annex.md)

The **Absurd Annex** is a bonus area that opens after Lab 04. It mixes three deliberately silly mechanics with a small, analysable study:

- **Forced perspective** (in the style of *Superliminal*): a grabbed prop keeps its visual angle, so looking at a far wall makes it huge and its mass grows with volume (m₀·r³).
- **Cast and reel** (in the style of *How to Fish*): you hook a prop from afar. Each metre of line pulls it closer and shrinks it so it keeps the same visual angle.
- **An impossible room**: a room is swapped behind your back while you walk a U-shaped corridor around it.

The annex is built from primitives, procedural audio, the Minecraft block textures of the project's `Texture/minecraft` pack and the models of the project's `Models` folder (see [Reference models](#-reference-models)). It uses no custom shaders and no render-pipeline changes. The same code runs on desktop (mouse) and Meta Quest (controllers).

## ▶️ Set up (once, in the editor)

1. Open **`Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity`**.
2. Run **DEPTHLAB ▸ Absurd Annex ▸ Build Or Rebuild**. This does four things:
   - builds the reference models into meshes, materials and prefabs (`Assets/DepthLab/Generated/ReferenceModels`);
   - creates **`Absurd Annex`** at x = 60 (inactive until entered), with the models placed;
   - creates **`Absurd Annex Portal`** to the left of the hub menu;
   - runs the pixel-texture pass. When `Texture/minecraft` exists beside `Assets`, the pass first refreshes the copies in `Assets/DepthLab/Minecraft` from it.

   Re-running replaces only those two objects. Existing hierarchy names are never changed.
3. *(Optional)* To try another resource pack, run **DEPTHLAB ▸ Pixel Textures ▸ Import Minecraft Pack Into LocalOnly…** and pick its `textures/blocks` folder, then run **Generate And Apply** again. Despite the old menu label, the copies now go to `Assets/DepthLab/Minecraft`. Build Or Rebuild re-imports `Texture/minecraft` when that folder exists, which replaces them again.
4. Run **DEPTHLAB ▸ Localization ▸ Apply Chinese In Place**. This bakes the new Chinese glyphs into the static atlas so Quest does not rasterise them mid-game.
5. Save the scene.

| Menu | Purpose |
|---|---|
| DEPTHLAB ▸ Absurd Annex ▸ Build Or Rebuild | Generate or regenerate the annex, Nova tutor and hub portal |
| DEPTHLAB ▸ Absurd Annex ▸ Remove | Delete the annex and portal (undoable) |
| DEPTHLAB ▸ Absurd Annex ▸ Open Telemetry Folder | Reveal the CSV folder on this PC |
| DEPTHLAB ▸ Pixel Textures ▸ Generate And Apply (Open Scenes) | Make the pixel materials and box-UV meshes from the Minecraft blocks, and apply them |
| DEPTHLAB ▸ Pixel Textures ▸ Revert To Flat (Open Scenes) | Put the original materials back |
| DEPTHLAB ▸ Reference Models ▸ Build Prefabs | Turn every converted model into a mesh, materials and a prefab |
| DEPTHLAB ▸ Diagnostics ▸ Report Z-Fighting (Open Scenes) | List faces of two objects that lie in one plane and overlap (they flicker), split into visible and hidden; writes `Logs/ZFightingReport.tsv` |
| DEPTHLAB ▸ Diagnostics ▸ Fix Known Z-Fighting (Open Scenes) | Re-apply the fixes for the known cases (lab exit lintels, swap-room walls, rail, AK-12, prototype ribs); safe to run twice |

After moving or resizing geometry, run **Report Z-Fighting**: the Console should say **0 visible z-fighting pairs**. Hidden pairs (wall bottoms on the floor, wall tops above eye height, faces outside the rooms) cannot be seen and are left alone.

## 🎮 Controls

| Action | Desktop | Meta Quest |
|---|---|---|
| Grab and resize a prop (within 4.5 m) | Hold **left mouse** on it, look elsewhere, release | Hold **trigger** with the controller ray, aim elsewhere, release |
| Take or put back the fishing rod | **Click** the rack right of the hall entrance | **Trigger** on the rack |
| Cast | Hold **left mouse** to charge (up to 1.2 s), release at the cursor target | Aim the ray, hold **trigger**, swing, release (a faster swing throws farther) |
| Reel in | **Mouse wheel** or hold **Space** | **Twist the wrist** (either direction) or hold **A/X** |
| Drop the catch or stow the rod | **F** | **B/Y** |
| Answer (ducks, pointing, yes/no) | **Left click** | **Trigger** |
| Move, look, pause, recover | As in the labs (WASD, right mouse, Esc, R) | As in the labs (sticks, menu button) |

## 🧩 Flow

| Stage | What you do | What it measures |
|---|---|---|
| Plate | Grow the 10 kg crate until the plate reads 60 kg | Forced-perspective placement (distance, scale, mass) |
| Fish | Equip the rod, cast at the key on the ledge, reel it in (a boot is a decoy) | Non-isomorphic remote manipulation (cast speed, reel speed, hook-to-catch time) |
| Socket | Resize the key to 60 cm ± 20 % and drop it in the socket | Size calibration through forced perspective (attempts, scale ratio) |
| Ducks | From the doorway, click the duck that is truly the largest | Size constancy: all five ducks subtend the same visual angle |
| Walk | Walk the U-shaped corridor; the room changes while you face away | Change blindness / impossible space (swap look-dot) |
| Point | Point to where you first entered the annex | Spatial updating (signed azimuth error, response time) |
| Probe | Answer: is this the same place as the duck room? | Awareness of the overlap (yes/no, response time) |

Nova presents every instruction. Her text is localised and switches with **L**.

## 🧪 Conditions

Set the conditions between sessions on the **hub portal console**: participant ±, **Pixel textures ON/OFF**, **Tutor tone absurd/neutral**, and **Pilot unlock**. The pilot unlock lets you enter before finishing Lab 04. All values are stored in PlayerPrefs.

Desktop builds also accept launch options, which override the stored values once per launch:

```
DepthLab.exe -participant 7 -texture off -tone neutral -absurd-unlock
```

Both tones carry the same instructions; only the framing changes. Neither tone ever mentions the room swap.

## 🧱 Pixel textures

- By default the textures are the Minecraft blocks in `Assets/DepthLab/Minecraft`, copied from the project's `Texture/minecraft` pack: stone, oak planks, brick, stone brick (floors), iron block (metal), still water, gold block and white wool. Each is the block's first animation frame, point-sampled to at most 32 px. A procedural grayscale 16×16 pattern stands in for any block that is missing.
- Import settings: **Point (no filter)**, **no compression**, Repeat wrap. **Mipmaps stay on** on purpose; without them, Point-filtered texels shimmer badly in a moving headset.
- Pixel variants are made only from opaque URP Lit and Simple Lit materials, with low smoothness. These are left alone:
  - materials named `NoPixel` (this includes the reference models' own materials);
  - materials named `Sample`, `Reflector` or `Mirror` (Lab 04 uses their smoothness as the task cue);
  - alpha-clipped materials, Nova's materials, and unlit or transparent effects.
- Cubes get shared **box-UV meshes at 1 tile per metre**, so the floors give a clean **texture gradient** (a classic depth cue).
- ⚠️ **Brightness is not matched with the Minecraft blocks.** A block keeps its own colours; the flat material's colour tints it at only 35 % strength. Most blocks are dark (mean luminance about 0.2–0.4; wool about 0.72), so in the pixel condition surfaces are darker as well as textured. Treat brightness as a confound of the texture factor, or report it as a limitation. The annex raises its flat ambient light to (0.42, 0.44, 0.48) in both conditions so the dark blocks stay readable.
- Only the procedural fallback patterns are **mean-luminance matched**: their tint is divided by the pattern's mean grey, and very dark materials (luminance < 0.18) are first lifted to 0.18.
- The duck stimuli are `NoPixel`. Otherwise their own texel density would reveal their true size and confound the size-constancy task.
- `PixelTextureSwitch` swaps flat and pixel materials at startup and from the console, so the **pixel/flat condition** is one toggle.

## 🤖 Reference models

The annex uses the project's own models from the `Models` folder (Paradox `.mesh` files with `.dds` textures). `Tools/pdx_to_unity.py` (Python 3 with numpy and Pillow) converts them once into `Assets/DepthLab/ReferenceModels`:

- `Meshes/*.bytes`: positions, normals, UVs and indices, already in Unity space and facing +Z;
- `Textures/*.png`: RGB, at most 1024 px.

Build Or Rebuild (or **Reference Models ▸ Build Prefabs**) turns them into meshes, URP Lit materials and prefabs in `Assets/DepthLab/Generated/ReferenceModels`. Drag a prefab into any scene to use the models the annex does not place (Scorpion, Challenger 2 desert, the RGC-80 colour variants). Animations (`.anim`) are not converted, so the models stand in their bind pose.

| Where | Model | Size | Role |
|---|---|---|---|
| Lobby, beside the hall door | AGL militia infantry | 1.8 m | Guard, and the only familiar-size cue (a human) in the annex |
| Rod rack | AK-12 | 0.94 m | Decor, no collider, so clicks still reach the rack |
| Fishing rod | EFS beam saber hilt | 0.3 m | The rod's grip |
| Hall entrance, west | RX-78-2 | 0.6 m figure on a pedestal | **Grabbable** (`gundam_figure`, 1.5 kg): forced perspective can grow it to about 4.8 m |
| Hall, west | Challenger 2 | 7.6 m long | Decor |
| Hall, west | RX-78-2 | 5 m statue | Decor. Same mesh as the figure, so shape stays constant while size does not |
| Hall, east | RX-78 NT-1, shield, gatling | 5 m | Decor |
| Hall, east | RGC-80 (GM Cannon), NT-1 beam rifle | 5 m, 3 m | Decor |

- Every decor model except the AK-12 and the grip has a box collider. All of them stay clear of the rack, socket, doors, pond, key ledge and the central sight line to the key.
- **Texture condition:** each model material (`<texture> NoPixel`) has an untextured twin (`<texture> Flat NoPixel`) in the texture's surface-weighted mean colour. Both are registered on `PixelTextureSwitch`, so the **flat** condition strips the models' textures too.
- In the editor, **Revert To Flat** also switches the models to their flat twins, and **Generate And Apply** does not switch them back. Run **Build Or Rebuild** to restore them. At runtime the texture switch always applies the current condition, so participants are unaffected.
- **Telemetry:** grabbing the figure logs `grab` and `release` with target `gundam_figure`. The figure sits in the hall, which opens only after the plate, so it cannot change plate-stage results.
- **Budget:** the placed models add about 79k triangles and 12 draw calls. The guard (20k) and the tank (19k) are the heaviest; disable `Militia Guard` or `Challenger 2 Tank` first if a Quest frame runs long.

## 📈 Telemetry

Each visit writes one UTF-8 CSV file (LF line endings, buffered and flushed every 2 s) to:

- `Application.persistentDataPath/DepthLabTelemetry/<participant>_<yyyyMMdd-HHmmss>.csv`
- **Windows:** `%USERPROFILE%\AppData\LocalLow\<company>\<product>\DepthLabTelemetry\`. Use **Open Telemetry Folder** in the editor.
- **Quest:** `/sdcard/Android/data/<package>/files/DepthLabTelemetry/`. Copy the files off with `adb pull`.

The file holds two kinds of row: **pose** rows every 100 ms, and an **event** row for each event.

| Column | Meaning |
|---|---|
| `session_id`, `participant_id` | File stem and participant (e.g. `P07`) |
| `modality` | `vr_6dof` when an XR device is active, otherwise `desktop_2d` |
| `texture_cue`, `tutor_tone` | `pixel`/`flat` and `absurd`/`neutral` at session start |
| `t_s`, `frame` | Seconds since session start; Unity frame number |
| `room` | `lobby`, `hall`, `p1`, `p2`, `p3`, `room_a`, `room_b`, `outside` |
| `event`, `target` | `pose` or an event name (below); object, duck, door or Nova cue id |
| `distance_m` | Eye-to-prop distance (grab, release, hook); horizontal distance to the doorway eye point (duck); to the spawn (point); aim distance (desktop cast) |
| `scale_ratio`, `mass_kg` | Size relative to the authored size, and mass m₀·r³. Key size = 2.4 m × ratio. For a duck: true size relative to the nearest duck |
| `visual_angle_deg` | Visual angle at the eye (grab, release, duck) |
| `speed_mps` | Cast speed (cast, hook, land); mean reel speed (catch); impact speed (impact) |
| `line_m` | Line length (hook, land); metres reeled (catch) |
| `input_mode` | `mouse`, `left_controller`, `right_controller` |
| `look_dot`, `in_view` | At a swap: planar cos(head forward, room centre), and whether the changed geometry was visible (always 0) |
| `response` | Event outcome (see below) |
| `error_deg` | Signed pointing error; positive means right of the true direction |
| `rt_ms` | Time from Nova's prompt (duck, point), from the question appearing (probe), or from hook to catch (catch) |
| `head_x`…`head_pitch` | Head pose in annex space: metres and degrees |
| `head_speed_dps` | Head angular speed over the last pose window |
| `frame_ms`, `frame_ms_max` | Frame time; on pose rows, the window mean and maximum (72 fps ≈ 13.9 ms) |

| Event | Notes |
|---|---|
| `session_start` / `session_end` | Platform and version / stage reached; `completed`, `left` or `quit` |
| `pause` / `resume` / `restart` | Exclude paused intervals from response times |
| `enter` | First entry to `hall`, `room_a` or `room_b` |
| `nova`, `hint`, `repeat` | Line presented (cue id); hint requests; "say again" presses |
| `grab` / `release` | Forced perspective; `released` or `cancelled` |
| `impact` | First collision after a release (speed, mass) |
| `equip` / `stow` / `cast` / `land` / `retract` | Rod use; `cast` responses: `aimed` (the throw can reach the ray target) or `out_of_reach` |
| `hook` / `catch` / `drop` | Cast-and-reel outcome; `drop` responses: `decoy`, `unhooked`, `dropped`, `stow` |
| `plate` | `insufficient` (at most once every 20 s) or `latched` |
| `socket` | `ok`, `too_small`, `too_big`, `wrong_object` |
| `duck` | `correct` or `wrong`, one row per attempt |
| `swap` | The room changed (look-dot at that moment) |
| `point` | Signed error and response time |
| `probe` | `yes` (noticed the shared location) or `no` |
| `respawn`, `door_open` | Housekeeping |

## ⚙️ Performance and comfort

- Input is read once per frame in `LateUpdate`.
- Physics queries use preallocated buffers and the scene's `PhysicsScene`.
- Audio is eight procedural clips on four pooled voices.
- The CSV writer reuses one `StringBuilder` and a 64 KB buffer.
- The camera is never moved by the game except when entering or restarting. Nova follows lazily beside you. The swap happens only out of view.
- The reference models are static meshes with box colliders: about 79k triangles and 12 draw calls in total (see [Reference models](#-reference-models)).
