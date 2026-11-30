# Absurd Annex — pixel textures, absurd puzzles and HCI telemetry

🌐 **English** · [한국어](../ko/absurd-annex.md)

The **Absurd Annex** is a bonus area that opens after Lab 04. It mixes three deliberately silly mechanics with a small, analysable study:

- **Forced perspective** (in the style of *Superliminal*): a grabbed prop keeps its visual angle, so looking at a far wall makes it huge and its mass grows with volume (m₀·r³).
- **Cast and reel** (in the style of *How to Fish*): you hook a prop from afar. Each metre of line pulls it closer and shrinks it so it keeps the same visual angle.
- **An impossible room**: a room is swapped behind your back while you walk a U-shaped corridor around it.

Everything is built from primitives and procedural audio: no imported models, no custom shaders and no render-pipeline changes. The same code runs on desktop (mouse) and Meta Quest (controllers).

## ▶️ Set up (once, in the editor)

1. Open **`Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity`**.
2. Run **DEPTHLAB ▸ Absurd Annex ▸ Build Or Rebuild**. This does three things:
   - creates **`Absurd Annex`** at x = 60 (inactive until entered);
   - creates **`Absurd Annex Portal`** to the left of the hub menu;
   - runs the pixel-texture pass.

   Re-running replaces only those two objects. Existing hierarchy names are never changed.
3. *(Optional)* Run **DEPTHLAB ▸ Pixel Textures ▸ Import Minecraft Pack Into LocalOnly…** and pick your resource pack's `textures/blocks` folder, then run **Generate And Apply** again. The imported copies stay in `Assets/DepthLab/LocalOnly/`, which git ignores, so third-party textures are never committed. Use the pack for local previews only: before committing, delete `Assets/DepthLab/LocalOnly/` and run **Generate And Apply** again, so the committed materials point at the procedural textures.
4. Run **DEPTHLAB ▸ Localization ▸ Apply Chinese In Place**. This bakes the new Chinese glyphs into the static atlas so Quest does not rasterise them mid-game.
5. Save the scene.

| Menu | Purpose |
|---|---|
| DEPTHLAB ▸ Absurd Annex ▸ Build Or Rebuild | Generate or regenerate the annex, Nova tutor and hub portal |
| DEPTHLAB ▸ Absurd Annex ▸ Remove | Delete the annex and portal (undoable) |
| DEPTHLAB ▸ Absurd Annex ▸ Open Telemetry Folder | Reveal the CSV folder on this PC |
| DEPTHLAB ▸ Pixel Textures ▸ Generate And Apply (Open Scenes) | Make 16×16 textures, pixel materials and box-UV meshes, and apply them |
| DEPTHLAB ▸ Pixel Textures ▸ Revert To Flat (Open Scenes) | Put the original materials back |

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

- The textures are procedural, grayscale 16×16 patterns (stone, planks, bricks, tiles, metal, water, gold, wool), so each material's base colour tints them.
- Import settings: **Point (no filter)**, **no compression**, Repeat wrap. **Mipmaps stay on** on purpose; without them, Point-filtered texels shimmer badly in a moving headset.
- Pixel variants are made only from opaque URP Lit and Simple Lit materials, with low smoothness. These are left alone:
  - materials named `NoPixel`;
  - materials named `Sample`, `Reflector` or `Mirror` (Lab 04 uses their smoothness as the task cue);
  - alpha-clipped materials, Nova's materials, and unlit or transparent effects.
- Cubes get shared **box-UV meshes at 1 tile per metre**, so the floors give a clean **texture gradient** (a classic depth cue).
- The pixel and flat conditions are **mean-luminance matched**. Each pixel variant's tint is divided by its pattern's mean grey, so the two conditions differ in texture, not brightness.
- Very dark lab materials (luminance < 0.18) are first lifted to 0.18 so the pattern stays visible. Every annex material is brighter than that, so the experiment's surfaces are unaffected.
- The duck stimuli are `NoPixel`. Otherwise their own texel density would reveal their true size and confound the size-constancy task.
- `PixelTextureSwitch` swaps flat and pixel materials at startup and from the console, so the **pixel/flat condition** is one toggle.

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
