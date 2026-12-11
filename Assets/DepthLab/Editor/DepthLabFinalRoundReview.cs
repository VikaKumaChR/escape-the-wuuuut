using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using DepthLab.Absurd;
using DistortedSpace.Localization;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DepthLab.Editor
{
    /// <summary>
    /// Plays the main scene on desktop and walks through the final-round features: hub lobby views, the annex
    /// console, the annex terminals, tanks, a fuse-tank explosion, the rifle (fire, drop, out-of-reach return), the
    /// rod (drop, pick up, return), a watcher statue, and the finale (blast, breach, exit). Saves screenshots to
    /// docs/images/final-round and a pass/fail log with frame timing and draw stats to Logs/FinalRoundReview.txt.
    /// This is an editor/desktop check: comfort, haptics and loudness still need a headset.
    /// Command line: Unity.exe -projectPath &lt;project&gt; -executeMethod DepthLab.Editor.DepthLabFinalRoundReview.RunAndQuit
    /// </summary>
    [InitializeOnLoad]
    internal static class DepthLabFinalRoundReview
    {
        private const string OutputFolder = "docs/images/final-round";
        private const string LogPath = "Logs/FinalRoundReview.txt";
        private const string ActiveKey = "DepthLab.FinalReview.Active";
        private const string DoneKey = "DepthLab.FinalReview.Done";
        private const string QuitKey = "DepthLab.FinalReview.Quit";

        private sealed class Step
        {
            public string name;
            public float wait;
            public Action act;
            public string capture;
        }

        private static List<Step> steps;
        private static int index = -1;
        private static double nextTime;
        private static bool acted;
        private static readonly StringBuilder log = new StringBuilder();
        private static int passed, failed;
        private static GameLanguage previousLanguage;
        private static readonly List<float> frames = new List<float>();
        private static AbsurdPointer pointer;
        private static Pose headBefore, crateBefore;
        private static string shotTarget;
        private static bool crateKinematic;
        private static int lastFrame = -1;
        private static double lastFrameTime, lastSeen, stalledSeconds;
        private static ProfilerRecorder drawCalls, setPassCalls, triangles;

        static DepthLabFinalRoundReview()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("DEPTHLAB/Final Round/Play-Mode Review (Screenshots + Checks)")]
        private static void RunFromMenu() => Begin(false);

        public static void RunAndQuit() => Begin(true);

        private static void Begin(bool quit)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!quit && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // The URP template's ReadmeEditor selects its Readme once per editor session on a delayCall; when that
            // lands as Play Mode starts, Unity 6.6 crashed loading the asset (2026-12-10). Mark it as shown.
            SessionState.SetBool("ReadmeEditor.showedReadme", true);
            Directory.CreateDirectory(OutputFolder);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(DoneKey, false);
            SessionState.SetBool(QuitKey, quit);
            EditorSceneManager.OpenScene(DepthLabFinalRound.ScenePath);
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || !SessionState.GetBool(DoneKey, false)) return;
                SessionState.EraseBool(ActiveKey);
                SessionState.EraseBool(DoneKey);
                Debug.Log("FINAL_REVIEW_DONE: see " + Path.GetFullPath(LogPath));
                if (SessionState.GetBool(QuitKey, false)) EditorApplication.Exit(0);
                return;
            }
            double now = EditorApplication.timeSinceStartup;
            // While the editor window is minimized or hidden the player loop can stop (no frames, no physics, no
            // Time.time) although this editor callback keeps coming. Stop the review's clock too, so every step still
            // gets its wait in game time, and say so in the report.
            int frame = Time.frameCount;
            if (frame != lastFrame)
            {
                lastFrame = frame;
                lastFrameTime = now;
            }
            else if (steps != null && now - lastFrameTime > .25 && stalledSeconds < 600)
            {
                double stall = now - lastSeen;
                nextTime += stall;
                if (walkUntil > lastSeen) walkUntil += stall;
                stalledSeconds += stall;
                lastSeen = now;
                return;
            }
            lastSeen = now;
            frames.Add(Time.unscaledDeltaTime);
            if (frames.Count > 600) frames.RemoveAt(0);
            // A scripted walk through the player's own collision motor (the tank-climb check).
            if (now < walkUntil && DepthLabApp.Instance != null && DepthLabApp.Instance.input != null &&
                DepthLabApp.Instance.input.motor != null && DepthLabApp.Instance.input.motor.enabled)
                DepthLabApp.Instance.input.motor.Move(walkDirection * (1.3f * Mathf.Min(Time.deltaTime, .05f)));
            // Round 3: closest the guard came to the pond's centre while the pond check runs.
            if (pondWatch != null && pondGuard != null)
            {
                Vector3 offset = pondGuard.transform.position - pondWatch.transform.position;
                offset.y = 0f;
                pondMin = Mathf.Min(pondMin, offset.magnitude);
            }
            if (duckWatch != null)
                duckPeak = Mathf.Max(duckPeak, duckWatch.transform.position.y);
            if (steps == null)
            {
                steps = Plan();
                index = 0;
                acted = false;
                nextTime = now + 4.0;
                log.Clear();
                passed = failed = 0;
                stalledSeconds = 0;
                previousLanguage = Loc.Current;
                drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
                setPassCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
                triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
                Loc.SetLanguage(GameLanguage.English, persist: false);
                HubParty.Reset();
                Line("Final round review, " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ", desktop editor (not Quest)");
                return;
            }
            if (now < nextTime) return;
            if (index >= steps.Count)
            {
                Finish();
                return;
            }
            Step step = steps[index];
            if (!acted)
            {
                acted = true;
                try
                {
                    step.act?.Invoke();
                }
                catch (Exception exception)
                {
                    Check(step.name + " ran", false, exception.GetType().Name + ": " + exception.Message);
                }
                nextTime = now + step.wait;
                return;
            }
            if (!string.IsNullOrEmpty(step.capture))
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Path.Combine(OutputFolder, step.capture + ".png")));
            index++;
            acted = false;
            nextTime = now + .35;
        }

        private static void Finish()
        {
            Loc.SetLanguage(previousLanguage, persist: false);
            drawCalls.Dispose();
            setPassCalls.Dispose();
            triangles.Dispose();
            if (stalledSeconds > 1)
                Line("NOTE  the game stopped running for " + stalledSeconds.ToString("F0") +
                     " s (editor window minimized or hidden); the review waited for it");
            Line(string.Format("RESULT: {0} passed, {1} failed", passed, failed));
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.WriteAllText(LogPath, log.ToString());
            steps = null;
            index = -1;
            SessionState.SetBool(DoneKey, true);
            EditorApplication.ExitPlaymode();
        }

        // ---------------------------------------------------------------- the walk-through

        private static List<Step> Plan()
        {
            var plan = new List<Step>();
            void Add(string name, float wait, Action act, string capture = null) =>
                plan.Add(new Step { name = name, wait = wait, act = act, capture = capture });

            Add("hub front", 1f, () => { Look(0f, 4f); Check("hub walls have no glyph-rain shader", HubWallsClean(), null); },
                "01-hub-front");
            // Chinese in GNU Unifont: switching to Chinese puts the project's Unifont first in every scene font's
            // fallbacks (the scene fonts have no Chinese glyphs of their own), switching back takes it out.
            Add("hub chinese", 1.2f, () =>
            {
                Look(0f, 4f);
                Loc.SetLanguage(GameLanguage.Chinese, persist: false);
            }, "42-hub-chinese-unifont");
            Add("hub chinese read", .1f, () =>
            {
                var fonts = UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Exclude)
                    .Select(t => t.font).Where(f => f != null).Distinct().ToArray();
                TMPro.TMP_FontAsset first = fonts.Select(f => f.fallbackFontAssetTable != null && f.fallbackFontAssetTable.Count > 0
                    ? f.fallbackFontAssetTable[0] : null).FirstOrDefault(f => f != null);
                bool unifont = fonts.Length > 0 && fonts.All(f => f.fallbackFontAssetTable != null &&
                    f.fallbackFontAssetTable.Count > 0 && f.fallbackFontAssetTable[0] == first) &&
                    first != null && first.name.ToLowerInvariant().Contains("unifont");
                bool glyphs = first != null && first.HasCharacters("中文荒诞附馆", out uint[] missing, false, true);
                Check("Chinese text uses GNU Unifont first (round 3)", unifont && glyphs,
                    (first != null ? first.name : "no fallback") + " on " + fonts.Length + " fonts");
                Loc.SetLanguage(GameLanguage.English, persist: false);
            });
            Add("hub english read", .6f, () =>
            {
                var fonts = UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Exclude)
                    .Select(t => t.font).Where(f => f != null).Distinct();
                Check("back in English, Unifont is out of the fallbacks again", fonts.All(f =>
                    f.fallbackFontAssetTable == null || f.fallbackFontAssetTable.All(x => x == null ||
                        !x.name.ToLowerInvariant().Contains("unifont"))), null);
            });
            // The headset has no L key: the main menu's LANGUAGE button cycles the language like L does.
            Add("menu language button", .8f, () =>
            {
                Look(0f, 4f);
                var language = UnityEngine.Object.FindAnyObjectByType<DepthLabLanguageButton>();
                var button = language != null ? language.GetComponent<UnityEngine.UI.Button>() : null;
                bool hadPreference = PlayerPrefs.HasKey(Loc.PreferenceKey);
                int preference = PlayerPrefs.GetInt(Loc.PreferenceKey, 0);
                var seen = new List<string>();
                for (int i = 0; i < 3 && button != null; i++)
                {
                    button.onClick.Invoke();
                    seen.Add(Loc.Current + "=" + (language.label != null ? language.label.text : "?"));
                }
                bool cycled = seen.Count == 3 && seen[0].StartsWith("Korean=") && seen[0].Contains("한국어") &&
                    seen[1].StartsWith("Chinese=") && seen[1].Contains("中文") &&
                    seen[2].StartsWith("English=") && seen[2].Contains("ENGLISH");
                Check("main menu LANGUAGE button cycles English → 한국어 → 中文 → English (VR has no L key)",
                    button != null && button.gameObject.activeInHierarchy && cycled, string.Join(" | ", seen));
                Loc.SetLanguage(GameLanguage.English, persist: false);
                if (hadPreference) PlayerPrefs.SetInt(Loc.PreferenceKey, preference);
                else PlayerPrefs.DeleteKey(Loc.PreferenceKey);
            }, "43-menu-language-button");
            Add("hub brawl", 1.6f, () =>
            {
                Look(44f, 6f);
                LobbyBrawl brawl = UnityEngine.Object.FindAnyObjectByType<LobbyBrawl>();
                Check("lobby brawl present with robot and soldier", brawl != null && brawl.robot != null && brawl.human != null, null);
                DepthLabBrawlerPose pose = brawl != null && brawl.human != null ? brawl.human.GetComponent<DepthLabBrawlerPose>() : null;
                Check("the brawl soldier is skinned and posed, no A-pose", pose != null && pose.model != null &&
                    pose.model.GetComponent<SkinnedMeshRenderer>() != null, null);
            }, "02-hub-brawl");
            Add("hub console", 1f, () =>
            {
                Look(180f, 8f);
                AbsurdPortal portal = UnityEngine.Object.FindAnyObjectByType<AbsurdPortal>();
                Vector3 p = portal != null ? portal.transform.position : Vector3.zero;
                Check("annex console behind the platform (z < -3, within 4 m of spawn)", portal != null && p.z < -3f &&
                    new Vector2(p.x, p.z).magnitude < 4f, p.ToString("F2"));
            }, "03-hub-annex-console");
            Add("hub wall tank", 1f, () => Look(-50f, -14f), "04-hub-wall-tank");
            Add("hub crowd", 1.5f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                HubCrowd crowd = app.menuSpace.GetComponentInChildren<HubCrowd>(true);
                Check("hub crowd: four new soldiers, skinned and posed (round 3)", crowd != null && crowd.dancers.Count(d =>
                    d != null && d.model != null && d.model.GetComponent<SkinnedMeshRenderer>() != null) >= 5, crowd != null
                    ? crowd.dancers.Length + " dancers" : "missing");
                Check("before the annex is cleared nobody dances and the party props are hidden", crowd != null &&
                    !crowd.Partying && !crowd.partyOnly.activeSelf, null);
                Transform odd = app.menuSpace.transform.Find("Hub Oddities 2");
                Check("the new models are in the hub (Big Ben, dome rock, Type 20, Sd.Kfz. 234)", odd != null &&
                    odd.childCount >= 4, odd != null ? odd.childCount + " models" : "missing");
                app.TeleportTo(app.menuSpace.transform.TransformPoint(new Vector3(.8f, 0f, -.6f)));
                LookAtWorld(app.menuSpace.transform.TransformPoint(new Vector3(2.5f, 1.2f, 4.6f)));
            }, "33-hub-crowd");
            Add("hub stage", 1f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                LookAtWorld(app.menuSpace.transform.TransformPoint(new Vector3(-5.3f, 1f, 4.4f)));
                Transform consoleGuard = app.menuSpace.transform.Find("Hub Crowd/Console Air Assault");
                Check("a soldier stands guard by the annex console", consoleGuard != null, null);
                app.TeleportTo(Vector3.zero);
            }, "34-hub-stage-empty");
            Add("hub core lightning", 1.3f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                Transform core = app.menuSpace.transform.Find("Suspended perception core");
                // From beside the hub menu, so the panel does not hide the core.
                app.TeleportTo(app.menuSpace.transform.TransformPoint(new Vector3(3.1f, 0f, 4.4f)));
                LookAtWorld(core != null ? core.position : new Vector3(0f, 2.9f, 5.4f));
                Check("core emitter cube removed (PROB05)", core != null && core.Find("Core emitter") == null, null);
                DepthLabCoreLightning lightning = core != null ? core.GetComponentInChildren<DepthLabCoreLightning>(true) : null;
                Check("core throws lightning and has a light", lightning != null && lightning.bolts.Length > 0 &&
                    lightning.coreLight != null && lightning.coreLight.enabled, null);
            }, "20-hub-core-lightning");
            Add("hub grounded", 1f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                Transform space = app.menuSpace.transform;
                float floorTop = space.Find("Floor").GetComponent<Renderer>().bounds.max.y;
                var floating = new List<string>();
                foreach (Transform child in space)
                    if (child.name == "Menu plinth" && child.GetComponent<Renderer>().bounds.min.y > floorTop + .01f)
                        floating.Add(child.name);
                Transform stand = UnityEngine.Object.FindAnyObjectByType<AbsurdPortal>()?.transform.Find("Console Stand");
                if (stand == null || stand.GetComponent<Renderer>().bounds.min.y > floorTop + .01f) floating.Add("Console Stand");
                Check("hub props rest on the floor (PROB08)", floating.Count == 0, string.Join(", ", floating));
                app.TeleportTo(space.TransformPoint(new Vector3(-4.2f, -.3f, -4.6f)));
                LookAtWorld(space.TransformPoint(new Vector3(.6f, -.2f, -2.4f)));
            }, "21-hub-platform-grounded");
            Add("hub loops", 8f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                DepthLabSoundscape soundscape = app.GetComponentInChildren<DepthLabSoundscape>(true);
                ambientBefore = soundscape != null ? soundscape.PlayedCount : 0;
                app.TeleportTo(Vector3.zero);
            });
            Add("hub ambience", .1f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                var loops = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude)
                    .Where(s => s.loop && s.isPlaying).Select(s => s.name).ToList();
                DepthLabSoundscape soundscape = app.GetComponentInChildren<DepthLabSoundscape>(true);
                int played = soundscape != null ? soundscape.PlayedCount - ambientBefore : 0;
                AudioClip[][] sets = soundscape == null ? new AudioClip[0][] : new[] { soundscape.laboratoryAmbience,
                    soundscape.forestAmbience, soundscape.illusionAmbience, soundscape.opticsAmbience, soundscape.annexAmbience };
                bool shortClips = sets.All(set => set != null && set.Length >= 3 && set.All(c => c != null && c.length < 5f));
                Check("ambience: short one-shots at irregular intervals, nothing looped, no long silence (round 3)",
                    loops.Count == 0 && played >= 1 && shortClips, played + " sounds in 8 s" +
                    (loops.Count > 0 ? "; looping: " + string.Join(", ", loops) : ""));
                Check("the new ambient clips are in use (abirm01a, atra01f)", sets.Any(set => set != null &&
                    set.Any(c => c != null && c.name == "abirm01a")) && sets.Any(set => set != null &&
                    set.Any(c => c != null && c.name == "atra01f")), null);
                Check("buttons click with clickbutton, clearing plays Succession", app.confirmSound != null &&
                    app.confirmSound.name == "clickbutton" && app.successSound != null && app.successSound.name == "Succession", null);
                AbsurdAudioBank bank = AbsurdAudioBank.Current;
                bool Has(SfxKind kind, string clip) => bank != null && bank.entries.Any(e => e.kind == kind && e.clips != null &&
                    e.clips.Any(c => c != null && c.name == clip));
                Check("sound map: statue blasts explosion01-03, pick-ups utext, guard Hurt01/Hitdown, splashes",
                    Has(SfxKind.StatueBlast, "explosion01") && Has(SfxKind.StatueBlast, "explosion03") &&
                    Has(SfxKind.Pickup, "utext") && Has(SfxKind.Click, "clickbutton") && Has(SfxKind.Hurt, "Hurt01") &&
                    Has(SfxKind.Hitdown, "Hitdown") && Has(SfxKind.Splash, "liquid_splash"), null);
                DepthLabComfortVignette vignette = app.headCamera.GetComponent<DepthLabComfortVignette>();
                Check("VR comfort vignette on the head camera (pack misc/vignette), idle on desktop", vignette != null &&
                    vignette.material != null && vignette.Amount < .01f, null);
            });
            Add("lab 02 lights", 2.5f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                app.StartChapter(1, true);
                Transform lights = app.chapters[1].transform.Find("Seed Glow Lights");
                int count = lights != null ? lights.GetComponentsInChildren<Light>(false).Length : 0;
                Check("Lab 02 glowing seeds light their trees (PROB07)", count >= 6, count + " lights");
                Look(0f, 2f);
            }, "22-lab02-seed-lights");
            Add("lab 02 look left", 1.2f, () => (DepthLabApp.Instance.chapters[1] as ParallaxForestChapter)?.LookLeft());
            Add("lab 02 look right", 1.4f, () => (DepthLabApp.Instance.chapters[1] as ParallaxForestChapter)?.LookRight());
            Add("lab 02 path", .1f, () =>
            {
                var forest = DepthLabApp.Instance.chapters[1] as ParallaxForestChapter;
                Check("Lab 02: LOOK LEFT then LOOK RIGHT reveals the hidden path (desktop; VR slides the rig the same way)",
                    forest != null && forest.PathDiscovered, null);
            });
            Add("lab 02 birds", 1.2f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                HumanFlock flock = app.chapters[1].GetComponentInChildren<HumanFlock>(true);
                HumanBird[] flying = flock != null ? flock.birds.Where(b => b != null && b.gameObject.activeInHierarchy).ToArray()
                    : new HumanBird[0];
                Check("a random four of the soldiers fly like birds over Lab 02 (round 4)", flock != null &&
                    flock.birds.Length >= 6 && flying.Length == 4, flock != null ? flying.Length + " of " + flock.birds.Length +
                    ": " + string.Join(", ", flying.Select(b => b.name.Replace("Bird ", ""))) : "no flock");
                birdSpeeds = flying.Select(b => b.speed).ToArray();
                foreach (HumanBird bird in flying) bird.speed = 0f;
                HumanBird shown = flying.OrderBy(b => Vector3.Distance(b.transform.position, app.Head.position)).FirstOrDefault();
                if (shown != null) LookAtWorld(shown.transform.position + Vector3.up * .2f);
            }, "45-lab02-human-birds");
            Add("lab 02 birds fly on", .1f, () =>
            {
                HumanFlock flock = DepthLabApp.Instance.chapters[1].GetComponentInChildren<HumanFlock>(true);
                HumanBird[] flying = flock != null ? flock.birds.Where(b => b != null && b.gameObject.activeInHierarchy).ToArray()
                    : new HumanBird[0];
                for (int i = 0; i < flying.Length && birdSpeeds != null && i < birdSpeeds.Length; i++) flying[i].speed = birdSpeeds[i];
            });
            Add("back to hub", 1.5f, () => DepthLabApp.Instance.ShowMenu());
            Add("hub perf", 3f, () => { Look(0f, 4f); frames.Clear(); }, null);
            Add("hub perf read", .1f, () => Perf("hub"));

            Add("enter annex", 2.5f, () =>
            {
                SetStatic(typeof(AbsurdConditions), "LaunchUnlock", true);
                AbsurdAnnex annex = Annex();
                Check("annex enters (unlocked for the review only)", annex != null && annex.Enter(), null);
                Check("no following tutor in the annex", annex != null && annex.tutor == null &&
                    annex.GetComponentInChildren<NovaAbsurdTutor>(true) == null, null);
            });
            Add("annex lobby terminal", 1f, () =>
            {
                LookAtLocal(new Vector3(-3.3f, 1.55f, .2f));
                AbsurdSignBoard board = Board("Terminal A-01");
                Check("lobby terminal shows the first instruction", board != null && board.HasMessage &&
                    board.message != null && board.message.text.Length > 20, board != null ? Trim(board.message.text) : "missing");
            }, "05-annex-lobby-terminal");
            Add("annex lobby BTR", 1f, () => LookAtLocal(new Vector3(-4.4f, 1.6f, 4.4f)), "06-annex-lobby-btr");
            Add("lobby arrows", 1f, () =>
            {
                TeleportLocal(new Vector3(0f, 0f, 1.2f));
                LookAtLocal(new Vector3(0f, 1.4f, 7f));
                AbsurdAnnex annex = Annex();
                List<Transform> plates = annex.GetComponentsInChildren<Transform>(true).Where(t => t.name.EndsWith(" Placard")).ToList();
                float widest = plates.Count > 0 ? plates.Max(t => t.localScale.x) : 0f;
                Check("signs are small and quiet (round 4): widest placard at most 2.8 m", plates.Count > 0 && widest <= 2.8f,
                    plates.Count + " placards, widest " + widest.ToString("F2") + " m");
                Check("no powder keg on the tanks (round 4)",
                    !annex.GetComponentsInChildren<Transform>(true).Any(t => t.name == "TNT Charge"), null);
                AbsurdGuideArrows guide = annex.GetComponentInChildren<AbsurdGuideArrows>(true);
                int arrows = guide != null ? guide.groups.Sum(g => g.arrows != null ? g.arrows.transform.childCount / 2 : 0) : 0;
                Check("direction arrows on the walls, shown stage by stage (round 4)", guide != null && arrows >= 15 &&
                    guide.groups[0].arrows.activeInHierarchy, arrows + " arrows in " + (guide != null ? guide.groups.Length : 0) +
                    " groups");
            }, "46-lobby-arrows");
            // The guard follows whoever moves: back to his post before the steps that look at him standing there.
            Add("guard back to post", .1f, () => Guard()?.ResetState());
            Add("terminal arm", 1f, () =>
            {
                TeleportLocal(new Vector3(-1.2f, 0f, -1.6f));
                LookAtLocal(new Vector3(-3.3f, .9f, .2f));
                AbsurdSignBoard board = Board("Terminal A-01");
                Check("standing terminal is held by a robot arm, no post (PROB06-1)", board != null &&
                    board.transform.Find("Robot Arm") != null && board.transform.Find("Post") == null, null);
                Transform arm = board != null ? board.transform.Find("Robot Arm") : null;
                Transform pivot = arm != null ? arm.Find("Ceiling Pivot") : null;
                float lowest = arm != null ? arm.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y) -
                    Annex().transform.position.y : 0f;
                float ceiling = pivot != null ? pivot.position.y - Annex().transform.position.y : 0f;
                Check("the arm hangs from the ceiling, nothing on the floor (round 3)", pivot != null &&
                    Mathf.Abs(ceiling - AbsurdLayout.LobbyWallHeight) < .05f && lowest > .5f,
                    "mount " + ceiling.ToString("F2") + " m, lowest part " + lowest.ToString("F2") + " m");
                AbsurdSignBoard hall = Board("Terminal A-02");
                Check("both standing terminals turn on their ceiling arms", board != null &&
                    board.GetComponent<AbsurdArmTracker>() != null && hall != null && hall.GetComponent<AbsurdArmTracker>() != null, null);
            }, "24-terminal-robot-arm");
            Add("guard post", 1f, () =>
            {
                AbsurdGuard guard = Guard();
                TeleportLocal(new Vector3(4.4f, 0f, 2.6f));
                LookAtLocal(new Vector3(3.9f, 1.2f, 5.9f));
                Check("guard is skinned (PROB06/09)", guard != null && guard.skin != null, null);
                Check("guard's hands hang below his shoulders (no T-pose)", guard != null && ArmsDown(guard),
                    guard != null ? HandDrop(guard).ToString("F2") + " m" : "missing");
                guardStart = guard != null ? Vector3.Distance(guard.transform.position, DepthLabApp.Instance.Head.position) : 0f;
            }, "23-annex-guard-placard");
            Add("guard follows", 4.5f, () => { TeleportLocal(new Vector3(-2.2f, 0f, -1.4f)); Look(30f, 4f); });
            Add("guard followed", .1f, () =>
            {
                AbsurdGuard guard = Guard();
                Vector3 feet = DepthLabApp.Instance.Head.position;
                feet.y = guard.transform.position.y;
                float distance = Vector3.Distance(guard.transform.position, feet);
                Check("guard follows the player and keeps his distance", guard.Following && distance < 4.5f && distance > 1.2f,
                    distance.ToString("F2") + " m");
                LookAtWorld(guard.transform.position + Vector3.up * 1.2f);
            }, "25-guard-following");
            Add("guard shot", .12f, () =>
            {
                AbsurdGuard guard = Guard();
                AbsurdRifle rifle = Annex().rifle;
                pointer = new AbsurdPointer(PointerKind.Mouse);
                rifle.Equip(pointer);
                AimAt(guard.transform.position + Vector3.up * 1.25f);
                Invoke(rifle, "Fire", pointer);
                Check("a shot turns the guard red and costs him health", guard.skin.HasPropertyBlock() &&
                    guard.Health == guard.maxHealth - 1, guard.Health + " left");
            }, "26-guard-hit-red");
            Add("guard down", 1.6f, () =>
            {
                AbsurdGuard guard = Guard();
                AbsurdRifle rifle = Annex().rifle;
                for (int i = 0; i < guard.maxHealth; i++)
                {
                    AimAt(guard.transform.position + Vector3.up * 1.25f);
                    Invoke(rifle, "Fire", pointer);
                }
            });
            Add("guard is down", .1f, () =>
            {
                AbsurdGuard guard = Guard();
                Check("five hits knock the guard down", guard.IsDown, guard.Health + " health");
                Check("the guard's last hit says Hurt01 and his fall Hitdown", guard.lastHitClips != null &&
                    guard.lastHitClips.Any(c => c != null && c.name == "Hurt01") && guard.downClips != null &&
                    guard.downClips.Any(c => c != null && c.name == "Hitdown"), null);
                LookAtWorld(guard.transform.position + Vector3.up * .3f);
                Annex().rifle.Stow();
            }, "27-guard-down");
            Add("hall north", 2f, () =>
            {
                TeleportLocal(new Vector3(0f, 0f, 12f));
                Look(0f, -6f);
            }, "07-hall-north");
            Add("hall terminal", .1f, () =>
            {
                AbsurdSignBoard board = Board("Terminal A-02");
                Check("hall terminal took the hall instruction", board != null && board.HasMessage, board != null ? Trim(board.message.text) : "missing");
            });
            Add("hall door", 1f, () =>
            {
                TeleportLocal(new Vector3(-2.4f, 0f, 14.2f));
                LookAtLocal(new Vector3(-6f, 1.2f, 16.75f));
                AbsurdDoor door = Annex().corridorDoor;
                Check("doors carry the riveted double-leaf faces (PROB06-4)", door != null &&
                    door.leaf.Find("Front Face") != null && door.leaf.Find("Back Face") != null, null);
            }, "28-hall-door");
            Add("hall pond tank", 1.2f, () =>
            {
                TeleportLocal(new Vector3(-.4f, 0f, 19.6f));
                LookAtLocal(new Vector3(2.7f, .2f, 24f));
                Transform pond = Annex().transform.Find("Hall/Pond");
                Check("the pond is a low-poly scene: bank, moving water, rocks, lilies, reeds (PROB06-5)", pond != null &&
                    pond.Find("Bank")?.GetComponent<MeshCollider>() != null &&
                    pond.GetComponentInChildren<AbsurdPondWater>() != null && pond.Find("Rock 0") != null &&
                    pond.Find("Reeds 0") != null, null);
            }, "08-hall-pond-tank");
            Add("hall floor tank", 1f, () =>
            {
                TeleportLocal(new Vector3(.2f, 0f, 17.5f));
                LookAtLocal(new Vector3(-3.6f, 1f, 24.3f));
            }, "09-hall-floor-tank");
            Add("climb start", .3f, () =>
            {
                Transform ramp = Annex().transform.Find("Hall/Exhibits/Barrel Ramp");
                Check("the tank has a barrel ramp (PROB10)", ramp != null, null);
                if (ramp == null) return;
                BoxCollider walk = ramp.GetComponent<BoxCollider>();
                Vector3 foot = ramp.TransformPoint(new Vector3(0f, walk.size.y * .5f, -walk.size.z * .5f + .55f));
                DepthLabApp.Instance.TeleportTo(new Vector3(foot.x, Annex().transform.position.y, foot.z) - ramp.forward * .45f);
                Vector3 flat = ramp.forward;
                flat.y = 0f;
                walkDirection = flat.normalized;
                LookAtWorld(foot + ramp.forward * 2f + Vector3.up * 1f);
                walkUntil = EditorApplication.timeSinceStartup + 4.0;
            });
            Add("climbing", 4.4f, () => { }, "29-tank-climbing");
            Add("climbed", .1f, () =>
            {
                float height = DepthLabApp.Instance.playerRoot.position.y - Annex().transform.position.y;
                Check("walking up the barrel reaches the turret (more than 1.4 m up)", height > 1.4f, height.ToString("F2") + " m");
                LookAtLocal(new Vector3(0f, 3.4f, 38.4f));
                walkUntil = 0;
                roofFeet = DepthLabApp.Instance.playerRoot.position;
                walkOffHeights.Clear();
            }, "30-tank-turret-view");
            // PROB11: from the turret roof, walk off in eight directions; gravity must bring the player down each time,
            // unless a wall stops the walk while still on the tank (its hull reaches the hall's west wall). From such a
            // spot, walking back the other way must still bring the player down: nobody is left stranded up there.
            for (int k = 0; k < 8; k++)
            {
                int direction = k;
                Add("tank walk-off " + direction, 3.2f, () =>
                {
                    DepthLabApp app = DepthLabApp.Instance;
                    Vector3 head = app.Head.position - app.playerRoot.position;
                    app.TeleportTo(roofFeet + new Vector3(head.x, 0f, head.z));
                    float angle = direction * 45f;
                    walkDirection = Annex().transform.rotation * new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad), 0f,
                        Mathf.Cos(angle * Mathf.Deg2Rad));
                    walkUntil = EditorApplication.timeSinceStartup + 2.6;
                });
                Add("tank walk-off " + direction + " read", .1f, () =>
                {
                    DepthLabApp app = DepthLabApp.Instance;
                    float height = app.playerRoot.position.y - Annex().transform.position.y;
                    string under = "nothing";
                    float nearest = float.MaxValue;
                    foreach (RaycastHit hit in Physics.RaycastAll(app.Head.position, Vector3.down, 8f,
                                 Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider.transform.IsChildOf(app.playerRoot) || hit.distance >= nearest) continue;
                        nearest = hit.distance;
                        under = hit.collider.name + " @" + (hit.point.y - Annex().transform.position.y).ToString("F2");
                    }
                    // Still up: what stopped the walk? A wall (not the tank itself) within a step of the capsule.
                    string blocker = null;
                    if (height >= .5f)
                    {
                        Transform tank = Annex().transform.Find("Hall/Exhibits/Challenger 2 Tank");
                        Vector3 chest = app.Head.position + Vector3.down * .6f;
                        float closest = float.MaxValue;
                        foreach (RaycastHit hit in Physics.RaycastAll(chest, walkDirection, .9f, Physics.DefaultRaycastLayers,
                                     QueryTriggerInteraction.Ignore))
                        {
                            if (hit.collider.transform.IsChildOf(app.playerRoot) || hit.distance >= closest) continue;
                            closest = hit.distance;
                            blocker = tank != null && hit.collider.transform.IsChildOf(tank) ? null : hit.collider.name;
                        }
                        if (blocker != null)
                        {
                            walledFeet = app.playerRoot.position;
                            walledDirection = walkDirection;
                        }
                    }
                    walkOffHeights.Add(height < .5f || blocker != null ? 0f : height);
                    Line("INFO  tank walk-off " + (direction * 45) + " deg: feet at " + height.ToString("F2") + " m, under: " + under +
                        ", grounded " + app.input.motor.isGrounded + (blocker != null ? ", stopped by " + blocker : ""));
                    walkUntil = 0;
                });
            }
            Add("tank walk-back", 3.2f, () =>
            {
                if (walledDirection == Vector3.zero) return;
                DepthLabApp app = DepthLabApp.Instance;
                Vector3 head = app.Head.position - app.playerRoot.position;
                app.TeleportTo(walledFeet + new Vector3(head.x, 0f, head.z));
                walkDirection = -walledDirection;
                walkUntil = EditorApplication.timeSinceStartup + 2.6;
            });
            Add("tank walk-off result", .1f, () =>
            {
                walkUntil = 0;
                float back = walledDirection == Vector3.zero ? 0f
                    : DepthLabApp.Instance.playerRoot.position.y - Annex().transform.position.y;
                if (walledDirection != Vector3.zero)
                    Line("INFO  tank walk-back from the wall: feet at " + back.ToString("F2") + " m");
                walledDirection = Vector3.zero;
                Check("walking off the tank comes back down; where a wall stops you, walking back does (PROB11)",
                    walkOffHeights.Count == 8 && walkOffHeights.All(h => h < .5f) && back < .5f,
                    string.Join(", ", walkOffHeights.Select(h => h.ToString("F2"))) + "; back " + back.ToString("F2"));
            });
            // Teleport a step early and at the controller's resting height: with annex gravity the capsule settles by its
            // skin width after a plain teleport, and the camera checks below are about the blast and the shot, not landing.
            Add("fuse spot", .4f, () =>
            {
                TeleportRested(new Vector3(-.4f, 0f, 19.6f));
                LookAtLocal(new Vector3(3.3f, .5f, 23.4f));
            });
            Add("fuse", 1.05f, () =>
            {
                AbsurdExplosive tank = Explosive("pond_tank");
                headBefore = HeadPose();
                if (tank != null) tank.Arm();
                Check("pond tank found", tank != null, null);
            }, "10-hall-explosion");
            Add("after blast", 1f, () =>
            {
                AbsurdExplosive tank = Explosive("pond_tank");
                Check("pond tank exploded after the fuse", tank != null && tank.Current == AbsurdExplosive.State.Gone, null);
                Check("explosion did not move or turn the camera", SamePose(headBefore, HeadPose()), PoseDelta(headBefore, HeadPose()));
                AbsurdSignBoard board = Board("Terminal A-02");
                Check("hall terminal shows the tank joke", board != null && board.Current == AbsurdCue.TankBoom, null);
            });
            Add("tank hook", .1f, () =>
            {
                AbsurdAnnex annex = Annex();
                AbsurdExplosive tank = Explosive("pond_tank");
                AbsurdBody body = tank != null ? tank.GetComponent<AbsurdBody>() : null;
                if (body == null) return;
                body.ResetState();
                tank.ResetState();
                Invoke(annex, "OnHooked", body);
                Check("a hooked tank does not go off yet (round 4)", tank.Current == AbsurdExplosive.State.Idle,
                    tank.Current.ToString());
                Invoke(annex, "OnCaught", body);
                Check("a tank reeled into the hand starts its fuse (round 4)", tank.Current == AbsurdExplosive.State.Fusing,
                    tank.Current.ToString());
            });
            Add("tank at hand", .8f, () => { });
            Add("tank at hand read", .1f, () =>
            {
                AbsurdExplosive tank = Explosive("pond_tank");
                Check("... and blows up half a second later", tank != null && tank.Current == AbsurdExplosive.State.Gone,
                    tank != null ? tank.Current.ToString() : "missing");
            });
            Add("rifle stand", 1f, () => { TeleportLocal(new Vector3(3.2f, 0f, 11.4f)); LookAtLocal(new Vector3(4.95f, 1f, 9.4f)); },
                "11-rifle-stand");
            // The lobby crate: the hall blast may already have thrown the boot around.
            Add("rifle aim", .4f, () =>
            {
                TeleportRested(new Vector3(.6f, 0f, -1.7f));
                // Aim at the crate where it is now (an earlier blast may have moved it), else where it starts.
                AbsurdBody crate = Bodies().FirstOrDefault(b => b.id == AbsurdAnnex.CrateId);
                Renderer look = crate != null ? crate.GetComponentInChildren<Renderer>() : null;
                if (look != null) LookAtWorld(look.bounds.center);
                else LookAtLocal(new Vector3(-1.5f, .25f, .5f));
            });
            Add("rifle fire", .25f, () =>
            {
                AbsurdRifle rifle = Annex().rifle;
                Check("rifle exists", rifle != null, null);
                Guard()?.ResetState();
                pointer = new AbsurdPointer(PointerKind.Mouse);
                rifle.Equip(pointer);
                Check("rifle equips to the desktop hand", rifle.Pointer == pointer && pointer.Rifle == rifle, null);
                Camera camera = DepthLabApp.Instance.headCamera;
                pointer.Ray = new Ray(camera.transform.position, camera.transform.forward);
                headBefore = HeadPose();
                AbsurdBody crate = Bodies().FirstOrDefault(b => b.id == AbsurdAnnex.CrateId);
                if (crate != null) crateBefore = new Pose(crate.transform.position, crate.transform.rotation);
                // What the shot's ray meets, with the rifle's own filter (for the report if the crate does not move).
                shotTarget = "nothing";
                float nearestShot = float.MaxValue;
                foreach (RaycastHit aimed in Physics.RaycastAll(pointer.Ray, AbsurdRifle.Range, Physics.DefaultRaycastLayers,
                             QueryTriggerInteraction.Ignore))
                {
                    if (aimed.collider is CharacterController || aimed.collider.transform.IsChildOf(DepthLabApp.Instance.playerRoot) ||
                        aimed.distance >= nearestShot) continue;
                    nearestShot = aimed.distance;
                    shotTarget = aimed.collider.name + " at " + aimed.distance.ToString("F1") + " m";
                }
                crateKinematic = crate != null && crate.Body.isKinematic;
                Invoke(rifle, "Fire", pointer);
            }, "12-rifle-fire");
            Add("rifle hit", .6f, () =>
            {
                Check("shot did not move or turn the camera", SamePose(headBefore, HeadPose()), PoseDelta(headBefore, HeadPose()));
                AbsurdBody crate = Bodies().FirstOrDefault(b => b.id == AbsurdAnnex.CrateId);
                // Moved or turned since the shot (a pushed crate can already be at rest again), or still moving.
                float moved = crate != null ? Vector3.Distance(crate.transform.position, crateBefore.position) : 0f;
                float turned = crate != null ? Quaternion.Angle(crate.transform.rotation, crateBefore.rotation) : 0f;
                Check("shot pushed the crate", crate != null && (moved > .02f || turned > 2f ||
                    crate.Body.linearVelocity.sqrMagnitude > .01f), crate != null
                    ? "moved " + (moved * 100f).ToString("F0") + " cm, turned " + turned.ToString("F0") + " deg; ray hit " +
                      shotTarget + (crateKinematic ? "; crate was kinematic" : "")
                    : "no crate");
            });
            Add("rifle drop", 1.5f, () =>
            {
                AbsurdRifle rifle = Annex().rifle;
                Invoke(rifle, "Drop", pointer);
                Check("rifle drops with physics", rifle.Dropped && rifle.Pointer == null, null);
                Look(0f, 55f);
            }, "13-rifle-dropped");
            Add("rifle lost", 3f, () =>
            {
                AbsurdRifle rifle = Annex().rifle;
                rifle.transform.position += Vector3.down * 6f;
            });
            Add("rifle back", .1f, () =>
            {
                AbsurdRifle rifle = Annex().rifle;
                Check("rifle out of reach returns to its stand", !rifle.Dropped && rifle.transform.parent == rifle.stand, null);
            });
            Add("gun sounds", 1f, () =>
            {
                Dictionary<string, AbsurdRifle> guns = Annex().GetComponentsInChildren<AbsurdRifle>(true)
                    .GroupBy(g => g.id).ToDictionary(g => g.Key, g => g.First());
                string Sound(string id) => guns.TryGetValue(id, out AbsurdRifle gun) && gun.shotClips != null &&
                    gun.shotClips.Length > 0 && gun.shotClips[0] != null ? gun.shotClips[0].name : "none";
                string found = "AK-12 " + Sound("rifle") + ", T24 " + Sound("t24") + ", AK-47 " + Sound("ak47") + ", gatling " +
                    Sound("nt1_gatling") + ", beam rifle " + Sound("nt1_beam_rifle");
                Check("each gun fires its own given sound (round 4)", Sound("rifle") == "Machinegun02" &&
                    Sound("t24") == "machinegun" && Sound("ak47") == "AK" && Sound("nt1_gatling") == "laser" &&
                    Sound("nt1_beam_rifle") == "laserAssultRifle", found);
                AbsurdRifle gatling = guns.TryGetValue("nt1_gatling", out AbsurdRifle g1) ? g1 : null;
                AbsurdRifle beam = guns.TryGetValue("nt1_beam_rifle", out AbsurdRifle g2) ? g2 : null;
                Check("the fished gatling and beam rifle are working guns (round 4)", gatling != null &&
                    gatling.floatingBody != null && beam != null && beam.floatingBody != null, null);
                TeleportLocal(new Vector3(3f, 0f, 12.4f));
                LookAtLocal(new Vector3(4.95f, .95f, 10.1f));
            }, "47-weapon-stands");
            Add("rod drop", 1.2f, () =>
            {
                FishingRod rod = Annex().rod;
                rod.Equip(pointer);
                rod.Drop(pointer);
                Check("rod drops with physics", rod.State == RodState.Dropped, rod.State.ToString());
                Look(0f, 55f);
            }, "14-rod-dropped");
            Add("rod pick up", .3f, () =>
            {
                FishingRod rod = Annex().rod;
                rod.Click(pointer, default);
                Check("dropped rod is picked up with a click", rod.State == RodState.Idle && rod.Pointer == pointer, rod.State.ToString());
                rod.Drop(pointer);
                rod.transform.position += new Vector3(80f, 0f, 0f);
            });
            Add("rod lost", 3f, () => { });
            Add("rod back", .1f, () =>
            {
                FishingRod rod = Annex().rod;
                Check("rod out of reach returns to the rack", rod.State == RodState.Stowed, rod.State.ToString());
            });
            Add("idol", 1.5f, () =>
            {
                TeleportLocal(new Vector3(.4f, 0f, 25.5f));
                LookAtLocal(new Vector3(-4.6f, 2.6f, 31.5f));
                AbsurdIdol idol = Idol("RX-78-2 Statue");
                idolYaw = idol != null ? idol.levitator.localEulerAngles.y : 0f;
            });
            Add("idol spins", .1f, () =>
            {
                AbsurdIdol idol = Idol("RX-78-2 Statue");
                float turned = idol != null ? Mathf.Abs(Mathf.DeltaAngle(idolYaw, idol.levitator.localEulerAngles.y)) : 0f;
                Check("deified statue floats and turns by itself (PROB06-2)", idol != null && turned > 5f &&
                    idol.levitator.localPosition.y > .4f, turned.ToString("F1") + " deg in 1.5 s");
            }, "15-idol");
            Add("idol shot", .6f, () =>
            {
                AbsurdIdol idol = Idol("RX-78-2 Statue");
                AbsurdRifle rifle = Annex().rifle;
                pointer = new AbsurdPointer(PointerKind.Mouse);
                rifle.Equip(pointer);
                for (int i = 0; i < idol.maxHealth; i++)
                {
                    AimAt(idol.levitator.position + Vector3.up * 2.3f);
                    Invoke(rifle, "Fire", pointer);
                }
                Check("enough rifle hits blow the statue apart", idol.Destroyed, idol.Health + " health");
            }, "31-idol-destroyed");
            Add("ak fished", 1f, () =>
            {
                AbsurdAnnex annex = Annex();
                annex.rifle.Stow();
                AbsurdRifle ak = annex.GetComponentsInChildren<AbsurdRifle>(true).FirstOrDefault(r => r.floatingBody != null);
                Check("a floating AK-47 hangs in the hall", ak != null && ak.floatingBody.Floating, null);
                if (ak == null) return;
                FishingRod rod = annex.rod;
                pointer = new AbsurdPointer(PointerKind.Mouse);
                rod.Equip(pointer);
                Invoke(rod, "Hook", pointer, ak.floatingBody, ak.transform.position);
                Invoke(rod, "Catch", pointer);
                Check("reeling in the AK-47 hands it over as a working rifle, rod back on its rack (PROB06-3)",
                    pointer.Rifle == ak && rod.State == RodState.Stowed && !ak.floatingBody.Floating,
                    rod.State + ", rifle " + (pointer.Rifle != null ? pointer.Rifle.id : "none"));
                TeleportLocal(new Vector3(.6f, 0f, 20f));
                LookAtLocal(new Vector3(2.7f, .3f, 24f));
                AimAt(annex.transform.TransformPoint(new Vector3(2.7f, .3f, 24f)));
                Invoke(ak, "Fire", pointer);
            }, "32-ak-fished-and-fired");
            Add("ak back afloat", .1f, () =>
            {
                AbsurdRifle ak = Annex().GetComponentsInChildren<AbsurdRifle>(true).FirstOrDefault(r => r.floatingBody != null);
                if (ak == null) return;
                ak.Stow();
                Check("a stowed AK-47 floats again", ak.floatingBody.Floating && ak.Pointer == null, null);
            });
            // ---- round 3: the guard goes everywhere, never into a pond; splashes; the duck reveal
            Add("guard corridor start", 3f, () =>
            {
                AbsurdAnnex annex = Annex();
                if (annex.hallDoor != null) annex.hallDoor.Open();
                if (annex.corridorDoor != null) annex.corridorDoor.Open();
                AbsurdGuard guard = Guard();
                guard.ResetState();
                guard.transform.position = annex.transform.TransformPoint(new Vector3(-1.5f, 0f, 15.2f));
                Physics.SyncTransforms();
                TeleportLocal(new Vector3(-3.4f, 0f, 16.75f));
                Look(-90f, 4f);
            });
            Add("guard corridor walk", 6.5f, () =>
            {
                walkDirection = -Annex().transform.right;
                walkUntil = EditorApplication.timeSinceStartup + 5.5;
            });
            Add("guard in corridor", .1f, () =>
            {
                walkUntil = 0;
                AbsurdGuard guard = Guard();
                AbsurdZone zone = AbsurdLayout.ZoneAt(Annex().transform.InverseTransformPoint(guard.transform.position));
                float distance = Flat(guard.transform.position - DepthLabApp.Instance.Head.position);
                Check("the guard follows into the corridor (PROB17)", zone == AbsurdZone.P1 && distance < 6f,
                    zone + ", " + distance.ToString("F2") + " m");
                Look(90f, 4f);
            }, "37-guard-in-corridor");
            Add("guard duck room walk", 5f, () =>
            {
                TeleportLocal(new Vector3(-11f, 0f, 16.8f));
                walkDirection = Annex().transform.forward;
                walkUntil = EditorApplication.timeSinceStartup + 1.8;
            });
            Add("guard at duck room", .1f, () =>
            {
                walkUntil = 0;
                AbsurdGuard guard = Guard();
                AbsurdZone zone = AbsurdLayout.ZoneAt(Annex().transform.InverseTransformPoint(guard.transform.position));
                float distance = Flat(guard.transform.position - DepthLabApp.Instance.Head.position);
                Check("the guard follows to the duck room (PROB17)", (zone == AbsurdZone.Room || zone == AbsurdZone.P1) &&
                    distance < 4.5f, zone + ", " + distance.ToString("F2") + " m");
                Look(180f, 10f);
            }, "38-guard-duck-room");
            Add("pond keep-out", 7f, () =>
            {
                AbsurdAnnex annex = Annex();
                pondWatch = annex.transform.Find("Hall/Pond")?.GetComponentInChildren<AbsurdPondWater>();
                AbsurdGuard guard = Guard();
                guard.ResetState();
                // Guard west of the pond, player east of it: the straight line runs through the water.
                guard.transform.position = annex.transform.TransformPoint(new Vector3(-.9f, 0f, 24f));
                Physics.SyncTransforms();
                TeleportLocal(new Vector3(5.4f, 0f, 24.4f));
                LookAtLocal(new Vector3(1f, .5f, 24f));
                pondGuard = guard;
                pondMin = float.MaxValue;
            }, "39-guard-round-pond");
            Add("pond keep-out read", .1f, () =>
            {
                float keep = pondWatch != null ? pondWatch.keepOutRadius : 0f;
                Check("the guard walks round the pond, never into it (PROB14)", pondWatch != null && pondMin >= keep - .05f,
                    "closest " + pondMin.ToString("F2") + " m, keep-out " + keep.ToString("F2") + " m");
                pondGuard = null;
                AbsurdAnnex annex = Annex();
                splashesBefore = pondWatch != null ? pondWatch.SplashCount : 0;
                AbsurdRifle rifle = annex.rifle;
                pointer = new AbsurdPointer(PointerKind.Mouse);
                rifle.Equip(pointer);
                Invoke(rifle, "Drop", pointer);
                // Over open water: the pond tank sits near the middle, so drop on the side away from it.
                if (pondWatch != null)
                {
                    Vector3 centre = pondWatch.transform.position;
                    AbsurdExplosive pondTank = Explosive("pond_tank");
                    Vector3 away = pondTank != null ? centre - pondTank.transform.position : Vector3.left;
                    away.y = 0f;
                    if (away.sqrMagnitude < .01f) away = Vector3.left;
                    float reach = pondWatch.radius * Mathf.Abs(pondWatch.transform.lossyScale.x) * .5f;
                    rifle.transform.position = centre + away.normalized * reach + Vector3.up * 1.2f;
                }
                Physics.SyncTransforms();
                TeleportLocal(new Vector3(.2f, 0f, 21.5f));
                LookAtLocal(new Vector3(2.7f, .3f, 24f));
            });
            Add("splash", 1.2f, () => { }, "40-pond-splash");
            Add("splash read", .1f, () =>
            {
                Vector3 drop = pondWatch != null ? Annex().rifle.transform.position - pondWatch.transform.position : Vector3.zero;
                Check("something dropped into the pond splashes (PROB14)", pondWatch != null &&
                    pondWatch.SplashCount > splashesBefore, (pondWatch != null ? pondWatch.SplashCount - splashesBefore : 0) +
                    " splashes, rifle " + (Annex().rifle.Dropped ? "dropped" : "not dropped") + " at " + drop.ToString("F2") + " from the pond centre");
                Annex().rifle.Stow();
            });
            Add("duck reveal", 3.2f, () =>
            {
                AbsurdAnnex annex = Annex();
                SetProperty(annex, "Stage", AbsurdStage.Ducks);
                DuckLineup lineup = annex.ducks;
                lineup.ResetState();
                lineup.Arm();
                if (annex.interaction != null) annex.interaction.StowAll();
                TeleportLocal(new Vector3(-11f, 0f, 17.6f));
                Look(0f, 12f);
                pointer = new AbsurdPointer(PointerKind.Mouse);
                Invoke(lineup, "Answer", lineup.ducks.First(d => d.correct), pointer);
            });
            Add("duck revealed", 1f, () =>
            {
                DuckLineup lineup = Annex().ducks;
                DuckTarget[] bySize = lineup.ducks.OrderBy(d => d.sizeRatio).ToArray();
                Transform frame = Annex().transform;
                bool row = bySize.All(d => Mathf.Abs(frame.InverseTransformPoint(d.transform.position).z - lineup.revealCentre.z) < .15f);
                bool ordered = true;
                for (int i = 1; i < bySize.Length; i++)
                    ordered &= frame.InverseTransformPoint(bySize[i].transform.position).x >
                               frame.InverseTransformPoint(bySize[i - 1].transform.position).x;
                Check("after the right answer the ducks line up side by side, smallest to largest (round 3)",
                    lineup.Solved && lineup.Revealed && row && ordered, null);
                Check("solved ducks stay clickable toys", bySize[2].CanClick(pointer, default), null);
                LookAtLocal(new Vector3(-11f, .25f, lineup.revealCentre.z));
            }, "41-duck-reveal");
            // The hop lasts 0.45 s, shorter than the gap between steps: the per-frame monitor keeps its peak.
            Add("duck click", .6f, () =>
            {
                DuckTarget toy = Annex().ducks.ducks.OrderBy(d => d.sizeRatio).ElementAt(2);
                duckY = duckPeak = toy.transform.position.y;
                duckWatch = toy;
                toy.Click(pointer, default);
            });
            Add("duck hop", .1f, () =>
            {
                duckWatch = null;
                Check("a click makes a duck quack and hop", duckPeak > duckY + .01f, (duckPeak - duckY).ToString("F3") + " m");
            });
            Add("hall perf", 3f, () => { TeleportLocal(new Vector3(0f, 0f, 12f)); Look(0f, -6f); frames.Clear(); });
            Add("hall perf read", .1f, () => Perf("annex hall"));

            Add("corridor arrows", 1f, () =>
            {
                AbsurdAnnex annex = Annex();
                SetProperty(annex, "Stage", AbsurdStage.Walk);
                TeleportLocal(new Vector3(-6.9f, 0f, 16.8f));
                LookAtLocal(new Vector3(-14.5f, 1.3f, 15.6f));
            }, "48-corridor-arrows");
            Add("finale tank early", 4.6f, () =>
            {
                AbsurdAnnex annex = Annex();
                Invoke(annex.room, "SetRoomB", true);
                SetProperty(annex, "Stage", AbsurdStage.Point);
                annex.finale.fuseTank.Explode("shot");
                Check("finale tank shot before the finale is gone for now", annex.finale.fuseTank.Current ==
                    AbsurdExplosive.State.Gone && !annex.finale.Blasted, annex.finale.fuseTank.Current.ToString());
            });
            Add("finale tank back", .1f, () =>
            {
                AbsurdAnnex annex = Annex();
                Check("... and grows back, so the finale can still be finished (round 4 softlock fix)",
                    annex.finale.fuseTank.Current == AbsurdExplosive.State.Idle && !annex.finale.Blasted,
                    annex.finale.fuseTank.Current.ToString());
            });
            Add("finale room", 1.5f, () =>
            {
                AbsurdAnnex annex = Annex();
                Invoke(annex.room, "SetRoomB", true);
                SetProperty(annex, "Stage", AbsurdStage.Point);
                TeleportLocal(new Vector3(-11f, 0f, 25.2f));
                Look(180f, 6f);
                // The pointing answer starts the finale (and sends the rod to the quiz room's rack).
                Invoke(annex, "OnPoint", 12f);
                Check("the rod waits on the quiz room's rack when the finale starts (PROB19)", annex.finaleRodRack != null &&
                    annex.rod.transform.parent == annex.finaleRodRack && annex.rod.State == RodState.Stowed,
                    annex.rod.transform.parent != null ? annex.rod.transform.parent.name : "none");
                AbsurdSignBoard board = Board("Terminal A-06");
                Check("quiz-room terminal shows the finale brief", board != null && board.Current == AbsurdCue.FinaleIntro, null);
                Check("breach plugged before the blast", annex.finale != null && annex.finale.breachPlug.activeInHierarchy, null);
            }, "16-finale-room");
            Add("finale rack", 1f, () =>
            {
                TeleportLocal(new Vector3(-10.2f, 0f, 23.6f));
                LookAtLocal(new Vector3(-8.9f, 1f, 24.5f));
            }, "35-finale-rod-rack");
            Add("finale jam aim", .5f, () =>
            {
                Guard()?.ResetState();
                TeleportRested(new Vector3(-12.6f, 0f, 21.6f));
                LookAtLocal(new Vector3(-11f, 1.1f, 19.8f));
            });
            Add("finale jam shots", .6f, () =>
            {
                AbsurdAnnex annex = Annex();
                AbsurdRifle rifle = annex.rifle;
                pointer = new AbsurdPointer(PointerKind.Mouse);
                rifle.Equip(pointer);
                Camera camera = DepthLabApp.Instance.headCamera;
                pointer.Ray = new Ray(camera.transform.position, camera.transform.forward);
                string aimed = "nothing";
                if (Physics.Raycast(pointer.Ray, out RaycastHit hit, AbsurdRifle.Range, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) aimed = hit.collider.name;
                for (int shot = 0; shot < annex.finale.jamHits; shot++) Invoke(rifle, "Fire", pointer);
                Check("shooting the jammed tank blows the exit open (round 4 softlock fix)", annex.finale.Blasted &&
                    annex.Stage == AbsurdStage.Escape, annex.Stage + ", aimed at " + aimed);
                rifle.Stow();
            }, "49-finale-jam-shot");
            Add("finale reset for fuse", .3f, () =>
            {
                AbsurdAnnex annex = Annex();
                annex.finale.ResetState();
                SetProperty(annex, "Stage", AbsurdStage.Finale);
                annex.finale.fuseTank.GetComponent<AbsurdBody>().ResetState();
                annex.finale.fuseTank.ResetState();
                TeleportLocal(new Vector3(-10.2f, 0f, 23.6f));
                LookAtLocal(new Vector3(-8.9f, 1f, 24.5f));
            });
            Add("finale fuse", 1.1f, () =>
            {
                headBefore = HeadPose();
                Annex().finale.fuseTank.Arm();
            }, "17-finale-blast");
            Add("finale breach", 1.6f, () =>
            {
                AbsurdAnnex annex = Annex();
                Check("finale blast opens the breach", annex.finale.Blasted && !annex.finale.breachPlug.activeSelf, null);
                Check("stage moved to escape", annex.Stage == AbsurdStage.Escape, annex.Stage.ToString());
                Check("finale blast did not move the camera", SamePose(headBefore, HeadPose()), null);
            }, "18-finale-breach");
            Add("finale exit", 1f, () =>
            {
                TeleportLocal(new Vector3(-11f, 0f, 16.6f));
                Look(0f, 0f);
            });
            Add("finale done", .1f, () =>
            {
                AbsurdAnnex annex = Annex();
                Check("walking out through the breach finishes the annex", annex.Stage == AbsurdStage.Done, annex.Stage.ToString());
                Check("clearing the annex starts the hub party", HubParty.Cleared, null);
                // PROB20: something in hand when the annex ends must not come along to the hub.
                AbsurdRifle ak = annex.GetComponentsInChildren<AbsurdRifle>(true).FirstOrDefault(r => r.floatingBody != null);
                if (ak != null) ak.TakeFromLine(annex.interaction.MousePointer);
                heldAk = ak;
            }, "19-finale-exit");
            Add("back in the hub", AbsurdAnnex.DoneDelay + 2.5f, () => { });
            Add("hub hands empty", .1f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                Check("back in the hub after clearing", app.ActiveActivity == null && app.menuSpace.activeSelf, null);
                bool held = app.Head.GetComponentsInChildren<AbsurdRifle>(true).Length > 0 ||
                            app.Head.GetComponentsInChildren<FishingRod>(true).Length > 0;
                Check("nothing from the annex is left in the hand in the hub (PROB20)", !held &&
                    (heldAk == null || heldAk.floatingBody.Floating && heldAk.Pointer == null), null);
                HubCrowd crowd = app.menuSpace.GetComponentInChildren<HubCrowd>(true);
                Check("everybody dances on the hub stage after clearing (round 3)", crowd != null && crowd.Partying &&
                    crowd.dancers.All(d => d == null || d.Dancing) && crowd.partyOnly.activeSelf &&
                    (crowd.brawlDancer == null || crowd.brawlDancer.Dancing), null);
                app.TeleportTo(app.menuSpace.transform.TransformPoint(new Vector3(-.6f, 0f, 1.6f)));
                LookAtWorld(app.menuSpace.transform.TransformPoint(new Vector3(-5.1f, 1.2f, 4.4f)));
            });
            Add("hub party", 1.6f, () => { }, "36-hub-party");
            Add("hub party beat", .1f, () =>
            {
                HubCrowd crowd = DepthLabApp.Instance.menuSpace.GetComponentInChildren<HubCrowd>(true);
                Check("the party has a beat from the pack's note sounds", crowd != null && crowd.BeatsPlayed > 0,
                    crowd != null ? crowd.BeatsPlayed + " eighths" : null);
                HubParty.Reset();
            });
            Add("hub sky flight", 1.2f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                HubSkyFlight flight = app.menuSpace.GetComponentInChildren<HubSkyFlight>(true);
                int shown = flight != null ? flight.flyers.Count(f => f != null && f.gameObject.activeSelf) : 0;
                Check("a Tu-22 circles the hub sky with one T-posing wingman, picked at random (round 4)", flight != null &&
                    flight.Flyer != null && shown == 1, flight != null && flight.Flyer != null ? flight.Flyer.name : "none");
                Transform turkmen = app.menuSpace.transform.Find("Hub Turkmen");
                int chatting = turkmen != null ? turkmen.GetComponentsInChildren<HubDancer>(true).Length : 0;
                Check("the two new Turkmen soldiers stand in the hub (round 4)", chatting == 2, chatting + " found");
                if (flight == null) return;
                skySpeed = flight.speed;
                flight.speed = 0f;
                app.TeleportTo(app.menuSpace.transform.TransformPoint(new Vector3(0f, 0f, -2.5f)));
                LookAtWorld(flight.plane.position);
            }, "44-hub-sky-flight");
            Add("hub turkmen", 1f, () =>
            {
                DepthLabApp app = DepthLabApp.Instance;
                HubSkyFlight flight = app.menuSpace.GetComponentInChildren<HubSkyFlight>(true);
                if (flight != null) flight.speed = skySpeed;
                LookAtWorld(app.menuSpace.transform.TransformPoint(new Vector3(-4f, 1.1f, -1.3f)));
            }, "50-hub-turkmen");
            return plan;
        }

        private static float idolYaw, guardStart, pondMin, duckY, duckPeak;
        private static float skySpeed;
        private static float[] birdSpeeds;
        private static DuckTarget duckWatch;
        private static int ambientBefore, splashesBefore;
        private static AbsurdPondWater pondWatch;
        private static AbsurdGuard pondGuard;
        private static AbsurdRifle heldAk;
        private static Vector3 roofFeet, walledFeet, walledDirection;
        private static readonly List<float> walkOffHeights = new List<float>();

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        private static double walkUntil;
        private static Vector3 walkDirection;

        private static AbsurdGuard Guard() => Annex().GetComponentInChildren<AbsurdGuard>(true);

        private static AbsurdIdol Idol(string name) =>
            Annex().GetComponentsInChildren<AbsurdIdol>(true).FirstOrDefault(i => i.name.StartsWith(name));

        /// <summary>How far the guard's hands hang below his shoulders (metres; the A-pose was about 0.3).</summary>
        private static float HandDrop(AbsurdGuard guard)
        {
            Transform Find(string name) => guard.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            Transform shoulder = Find("LeftArm"), hand = Find("LeftHand");
            return shoulder != null && hand != null ? shoulder.position.y - hand.position.y : 0f;
        }

        private static bool ArmsDown(AbsurdGuard guard) => HandDrop(guard) > .45f;

        private static void AimAt(Vector3 world)
        {
            Transform head = DepthLabApp.Instance.Head;
            LookAtWorld(world);
            pointer.Ray = new Ray(head.position, (world - head.position).normalized);
        }

        private static void LookAtWorld(Vector3 target)
        {
            DepthLabApp app = DepthLabApp.Instance;
            Vector3 to = target - app.Head.position;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            Look(yaw, pitch);
        }

        // ---------------------------------------------------------------- helpers

        private static void Check(string what, bool ok, string detail)
        {
            if (ok) passed++;
            else failed++;
            Line((ok ? "PASS  " : "FAIL  ") + what + (string.IsNullOrEmpty(detail) ? "" : "  [" + detail + "]"));
        }

        private static void Line(string text)
        {
            log.AppendLine(text);
            Debug.Log("[FinalReview] " + text);
        }

        private static void Perf(string where)
        {
            if (frames.Count == 0) return;
            float average = frames.Average() * 1000f, worst = frames.Max() * 1000f;
            Line(string.Format("PERF  {0}: {1:F1} ms average, {2:F1} ms worst over {3} frames (editor desktop); " +
                "draw calls {4}, SetPass {5}, triangles {6}", where, average, worst, frames.Count,
                drawCalls.LastValue, setPassCalls.LastValue, triangles.LastValue));
        }

        private static bool HubWallsClean()
        {
            DepthLabApp app = DepthLabApp.Instance;
            foreach (string name in new[] { "Far wall", "Arrival left wall", "Arrival right wall", "Arrival front wall" })
            {
                Renderer wall = app.menuSpace.transform.Find(name)?.GetComponent<Renderer>();
                if (wall == null || wall.sharedMaterial == null || wall.sharedMaterial.shader.name.Contains("Holographic")) return false;
            }
            return true;
        }

        private static AbsurdAnnex Annex() => UnityEngine.Object.FindAnyObjectByType<AbsurdAnnex>(FindObjectsInactive.Include);

        private static AbsurdSignBoard Board(string name) =>
            Annex().GetComponentsInChildren<AbsurdSignBoard>(true).FirstOrDefault(b => b.name == name);

        private static AbsurdExplosive Explosive(string id) =>
            Annex().GetComponentsInChildren<AbsurdExplosive>(true).FirstOrDefault(e => e.GetComponent<AbsurdBody>().id == id);

        private static IEnumerable<AbsurdBody> Bodies() => Annex().GetComponentsInChildren<AbsurdBody>(true);

        private static void TeleportLocal(Vector3 local) => DepthLabApp.Instance.TeleportTo(Annex().transform.TransformPoint(local));

        /// <summary>
        /// Teleport onto the floor at the height the character controller rests at (its skin width above the
        /// surface). A plain teleport puts the feet exactly on the floor and the controller lifts itself by that 15 mm
        /// at some later frame, which the camera-stability checks would otherwise read as movement.
        /// </summary>
        private static void TeleportRested(Vector3 local)
        {
            CharacterController motor = DepthLabApp.Instance.input.motor;
            float skin = motor != null ? motor.skinWidth * Mathf.Abs(motor.transform.lossyScale.y) : 0f;
            DepthLabApp.Instance.TeleportTo(Annex().transform.TransformPoint(local) + Vector3.up * skin);
        }

        private static void Look(float yaw, float pitch)
        {
            DepthLabApp app = DepthLabApp.Instance;
            app.playerRoot.rotation = Quaternion.identity;
            app.headCamera.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        private static void LookAtLocal(Vector3 local)
        {
            DepthLabApp app = DepthLabApp.Instance;
            Vector3 target = Annex().transform.TransformPoint(local);
            Vector3 to = target - app.Head.position;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            Look(yaw, pitch);
        }

        private static Pose HeadPose()
        {
            Transform head = DepthLabApp.Instance.Head;
            return new Pose(head.position, head.rotation);
        }

        private static string PoseDelta(Pose a, Pose b) =>
            ((b.position - a.position) * 1000f).ToString("F1") + " mm, " + Quaternion.Angle(a.rotation, b.rotation).ToString("F2") + " deg";

        private static bool SamePose(Pose a, Pose b) =>
            (a.position - b.position).sqrMagnitude < 1e-6f && Quaternion.Angle(a.rotation, b.rotation) < .01f;

        private static string Trim(string text) => text == null ? "" : text.Length > 70 ? text.Substring(0, 70) + "…" : text;

        private static void Invoke(object target, string method, params object[] args)
        {
            MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (info == null) throw new MissingMethodException(target.GetType().Name, method);
            info.Invoke(target, args);
        }

        private static void SetProperty(object target, string property, object value)
        {
            PropertyInfo info = target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            info.SetValue(target, value);
        }

        private static void SetStatic(Type type, string property, object value)
        {
            PropertyInfo info = type.GetProperty(property, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            info.SetValue(null, value);
        }
    }
}
