using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DepthLab.Absurd;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DepthLab.Editor
{
    /// <summary>
    /// The final-round pass over the main scene, using only the given assets (docs/asset-sources.csv):
    /// hub lobby without the glyph-rain shader, Minecraft brick walls, the robot-vs-soldier brawl, wall-stuck tank and
    /// floating parts, ambience; the annex rebuilt (wall terminals, finale, rifle, fuse tanks, watchers, plaques,
    /// retro console behind the platform); either-or reflectance on every generated material; world-aligned box UVs
    /// and normal maps (pixel pass); the known z-fighting fixes re-applied and audited. Safe to run again.
    /// Menu: DEPTHLAB ▸ Final Round ▸ Apply All (Open Scene). Batch: -executeMethod DepthLab.Editor.DepthLabFinalRound.RunBatch
    /// </summary>
    public static partial class DepthLabFinalRound
    {
        public const string ScenePath = "Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity";
        private const string FontPath = "Assets/DepthLab/Generated/DepthLab Latin SDF.asset";
        private const string WallMaterialPath = FinalRoundAssets.Folder + "/Arrival Wall.mat";
        private static readonly string[] ArrivalWalls = { "Far wall", "Arrival left wall", "Arrival right wall", "Arrival front wall" };

        [MenuItem("DEPTHLAB/Final Round/Apply All (Open Scene)")]
        public static void ApplyMenu()
        {
            Apply(SceneManager.GetActiveScene());
        }

        /// <summary>-executeMethod entry: opens the main scene, applies everything, audits and saves.</summary>
        public static void RunBatch()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            Apply(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Main scene could not be saved.");
            AssetDatabase.SaveAssets();
        }

        public static void Apply(Scene scene)
        {
            if (Application.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Leave Play Mode and finish compiling first.");
            FinalRoundAssets.Kit kit = FinalRoundAssets.Ensure();
            DepthLabApp app = FindApp(scene);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            int walls = ReplaceGlyphRain(app);
            BuildBrawl(app, kit, font);
            BuildHubOddities(app);
            HubAudio(app, kit);
            // Round 3: the hub crowd and its stage, new models, Lab 04 decals, the comfort vignette.
            Round3(app, kit, font);
            // Round 4: the plane and its T-posing wingman, the new Turkmen soldiers, human birds over Lab 02.
            Round4(app);
            // Round 2 (PROB05, PROB07, PROB08).
            CoreLightning(app, kit);
            int grounded = GroundHubProps(app);
            int seedLights = ForestSeedLights(app);
            Debug.Log("FINAL_ROUND_2_HUB: core lightning on, " + grounded + " hub props grounded/retiled, " + seedLights +
                " seed lights in Lab 02.");
            AbsurdAnnexBuilder.Build();
            int matte = SetGeneratedReflectance(scene);
            int fixes = DepthLabZFightingFixes.Apply(scene, false);
            int pixel = PixelTextureTools.GenerateAndApply();
            var findings = DepthLabZFightingAudit.Audit(new[] { scene });
            Directory.CreateDirectory("Logs");
            DepthLabZFightingAudit.WriteReport("Logs/ZFightingReport.tsv", findings);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("FINAL_ROUND_APPLIED: walls " + walls + ", reflectance set on " + matte + " materials, z-fixes " +
                fixes + ", pixel renderers " + pixel + ", " + DepthLabZFightingAudit.Summary(findings) +
                ", bitmap font " + (kit.pixelFont != null ? "built" : "missing (project font used)"));
        }

        private static DepthLabApp FindApp(Scene scene)
        {
            DepthLabApp found = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DepthLabApp>(true))
                .FirstOrDefault();
            if (found == null || found.menuSpace == null) throw new InvalidOperationException("DepthLabApp with a menu space is required.");
            return found;
        }

        // ---------------------------------------------------------------- T1 lobby

        /// <summary>The four hub walls lose the procedural glyph-rain shader and become brick (pixel pass: Bricks).</summary>
        private static int ReplaceGlyphRain(DepthLabApp app)
        {
            Material wall = AssetDatabase.LoadAssetAtPath<Material>(WallMaterialPath);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (wall == null)
            {
                wall = new Material(lit) { name = "Arrival Wall" };
                AssetDatabase.CreateAsset(wall, WallMaterialPath);
            }
            wall.shader = lit;
            wall.SetColor("_BaseColor", new Color(.86f, .8f, .76f));
            EditorUtility.SetDirty(wall);
            int changed = 0;
            foreach (string name in ArrivalWalls)
            {
                Transform node = app.menuSpace.transform.Find(name);
                MeshRenderer renderer = node != null ? node.GetComponent<MeshRenderer>() : null;
                if (renderer == null) continue;
                if (renderer.sharedMaterial != null && !renderer.sharedMaterial.shader.name.Contains("Holographic") &&
                    !renderer.sharedMaterial.name.StartsWith("Arrival Wall")) continue;
                Undo.RecordObject(renderer, "Final round walls");
                renderer.sharedMaterial = wall;
                changed++;
            }
            return changed;
        }

        /// <summary>
        /// The tutorial robot and the new militia soldier fight on the right of the lobby, inside the rib line, about
        /// 5 m from the spawn: visible from the platform, off every walking line, with 3D hit sounds.
        /// </summary>
        private static void BuildBrawl(DepthLabApp app, FinalRoundAssets.Kit kit, TMP_FontAsset font)
        {
            Transform group = Recreate(app.menuSpace.transform, "Lobby Brawl", new Vector3(4.8f, 0f, 4.9f));
            Transform robotRoot = Node(group, "Brawl Robot", new Vector3(0f, 0f, -.75f));
            // Nova faces her local -Z; turned round she faces the soldier at +Z.
            robotRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Transform robotModel = Node(robotRoot, "Robot");
            robotModel.localScale = Vector3.one * .55f;
            DepthLabNova nova = DepthLabNovaBuilder.BuildGuideModel(robotModel, font);
            // A stand-in body for the fight: no dialogue, no tones, no following.
            nova.enabled = false;
            if (nova.toneSource != null) nova.toneSource.gameObject.SetActive(false);
            Transform humanRoot = Node(group, "Brawl Soldier", new Vector3(0f, 0f, .75f));
            humanRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            // Round 2: skinned from his own skeleton and posed in code (boxing guard, jab), not frozen in the A-pose.
            DepthLabBrawlerPose pose = null;
            GameObject human;
            if (ReferenceModelTools.HasSkin("TAI_militia_infantry"))
            {
                human = ReferenceModelTools.CreateSkinned("TAI_militia_infantry", "TAI Militia", humanRoot);
                Bounds bounds = human.GetComponent<SkinnedMeshRenderer>().sharedMesh.bounds;
                float scale = 1.8f / Mathf.Max(1e-4f, bounds.size.y);
                human.transform.localScale = Vector3.one * scale;
                human.transform.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);
                pose = humanRoot.gameObject.AddComponent<DepthLabBrawlerPose>();
                pose.model = human.transform;
            }
            else human = PlaceModel(humanRoot, "TAI Militia", "TAI_militia_infantry", 1, 1.8f, Vector3.zero, Quaternion.identity, false);
            Transform voiceNode = Node(group, "Brawl Voice", new Vector3(0f, 1.2f, 0f));
            AudioSource voice = voiceNode.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 1.5f;
            voice.maxDistance = 14f;
            voice.dopplerLevel = 0f;
            LobbyBrawl brawl = group.gameObject.AddComponent<LobbyBrawl>();
            brawl.robot = robotRoot;
            brawl.human = human != null ? humanRoot : null;
            brawl.voice = voice;
            brawl.punches = kit.Clips("damage_hit1", "damage_hit2", "damage_hit3");
            brawl.grunts = kit.Clips("igimob", "igimof");
            brawl.clanks = kit.Clips("random_lever", "damage_fallbig");
            // Round 3: Hurt01 on the hit that leaves him one point, Hitdown when he is knocked flat.
            brawl.hurtClips = kit.Clips("Hurt01");
            brawl.downClips = kit.Clips("Hitdown");
            if (pose != null)
            {
                pose.brawl = brawl;
                // He joins the dance on the stage after the annex is cleared (HubCrowd turns this on).
                HubDancer dancer = humanRoot.gameObject.AddComponent<HubDancer>();
                dancer.model = human.transform;
                dancer.danceStyle = 3;
                dancer.enabled = false;
            }
        }

        /// <summary>T6 in the hub: a tank rammed into the left wall above head height, and three parts drifting high up.</summary>
        private static void BuildHubOddities(DepthLabApp app)
        {
            Transform group = Recreate(app.menuSpace.transform, "Hub Oddities", Vector3.zero);
            PlaceModel(group, "Wall-Stuck Challenger", "ENG_medium_tank_Challenger_2", 2, 7f, new Vector3(-7.6f, 3.9f, 5.4f),
                Quaternion.Euler(15f, -90f, -10f), true);
            Drift(PlaceModel(group, "Floating NT-1 Shield", "rx78nt1_shield", 1, 2.2f, new Vector3(-4.3f, 5.5f, 5.6f),
                Quaternion.Euler(15f, 30f, 25f), true), 5f);
            Drift(PlaceModel(group, "Floating NT-1 Gatling", "rx78nt1_gatling", 2, 1.5f, new Vector3(4.1f, 5.3f, 6.4f),
                Quaternion.Euler(0f, -40f, 60f), true), -6f);
            Drift(PlaceModel(group, "Floating AK-47", "SOV_AK47", 2, 1.1f, new Vector3(-2.3f, 6f, 3f),
                Quaternion.Euler(0f, 70f, 20f), true), 7f);
        }

        private static void Drift(GameObject node, float spin)
        {
            if (node == null) return;
            AbsurdFloat drift = node.AddComponent<AbsurdFloat>();
            drift.spinDegreesPerSecond = spin;
            drift.bobAmplitude = .12f;
            drift.bobPeriod = 9f + Mathf.Abs(spin);
        }

        // ---------------------------------------------------------------- T10 audio

        private static void HubAudio(DepthLabApp app, FinalRoundAssets.Kit kit)
        {
            DepthLabSoundscape soundscape = app.GetComponentInChildren<DepthLabSoundscape>(true);
            if (soundscape != null)
            {
                Undo.RecordObject(soundscape, "Final round audio");
                // Round 3: ambient one-shots per area (never looped, no long gaps), the new clips included.
                soundscape.laboratoryAmbience = kit.Clips("aurb01a", "aurb01b", "atra01c", "atra01f", "gbroamba");
                soundscape.forestAmbience = kit.Clips("abirj01a", "abirj01b", "abirj01c", "abirm01a");
                soundscape.illusionAmbience = kit.Clips("atra01c", "atra01d", "atra01e", "atra01f");
                soundscape.opticsAmbience = kit.Clips("atra01d", "atra01e", "aurb01b", "gbroamba");
                soundscape.annexAmbience = kit.Clips("gbroamba", "aurb01a", "aurb01b", "atra01c", "atra01f");
                soundscape.laboratoryMusic = soundscape.forestMusic = soundscape.illusionMusic = soundscape.opticsMusic =
                    soundscape.annexMusic = null;
                EditorUtility.SetDirty(soundscape);
            }
            // Round 3: every button press is the given clickbutton; clearing a lab or the annex plays Succession.
            Undo.RecordObject(app, "Final round audio");
            app.confirmSound = kit.Clip("clickbutton") ?? app.confirmSound;
            app.successSound = kit.Clip("Succession");
            EditorUtility.SetDirty(app);
            Transform ambience = Recreate(app.menuSpace.transform, "Hub Ambience", Vector3.zero);
            AmbientOneShots oneShots = ambience.gameObject.AddComponent<AmbientOneShots>();
            oneShots.clips = kit.Clips("ambient_cave_cave1", "ambient_cave_cave3", "ambient_cave_cave7", "ambient_cave_cave11");
            oneShots.intervalSeconds = new Vector2(14f, 30f);
            oneShots.distance = 6f;
            oneShots.volume = .3f;
        }

        // ---------------------------------------------------------------- round 2: hub core, grounding, forest lights

        /// <summary>
        /// PROB05: the suspended core loses its cyan emitter cube (its corners poked through the sphere) and throws
        /// lightning instead (DepthLabCoreLightning): arcs around the shell, strikes on the outer orbit ring, the rib
        /// tops and the floor, a light inside the core, a crackle per strike and rare distant thunder.
        /// </summary>
        private static void CoreLightning(DepthLabApp app, FinalRoundAssets.Kit kit)
        {
            Transform space = app.menuSpace.transform;
            Transform core = space.Find("Suspended perception core");
            if (core == null)
            {
                Debug.LogWarning("Final round: no suspended perception core in the hub; lightning skipped.");
                return;
            }
            Transform emitter = core.Find("Core emitter");
            if (emitter != null) Undo.DestroyObjectImmediate(emitter.gameObject);
            Transform node = Recreate(core, "Core Lightning", Vector3.zero);
            Material boltMaterial = UnlitMaterial("Core Bolt", new Color(.8f, .97f, 1f));
            var bolts = new LineRenderer[7];
            var taper = new AnimationCurve(new Keyframe(0f, .5f), new Keyframe(.4f, 1f), new Keyframe(1f, .25f));
            for (int i = 0; i < bolts.Length; i++)
            {
                LineRenderer line = Node(node, "Bolt " + i).gameObject.AddComponent<LineRenderer>();
                line.sharedMaterial = boltMaterial;
                line.widthMultiplier = i == 0 ? .04f : .022f;
                line.widthCurve = taper;
                line.positionCount = 12;
                line.useWorldSpace = true;
                line.numCapVertices = 0;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.enabled = false;
                bolts[i] = line;
            }
            Light light = Node(node, "Core Light").gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(.62f, .9f, 1f);
            light.range = 9f;
            light.intensity = 2.4f;
            light.shadows = LightShadows.None;
            AudioSource voice = Node(node, "Core Voice").gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = .85f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 2f;
            voice.maxDistance = 22f;
            voice.dopplerLevel = 0f;

            // Strike points stay still in the hub (the core itself turns slowly).
            Transform targets = Recreate(space, "Core Strike Targets", Vector3.zero);
            Renderer floor = space.Find("Floor") != null ? space.Find("Floor").GetComponent<Renderer>() : null;
            float floorTop = floor != null ? floor.bounds.max.y : 0f;
            var points = new List<Vector3>();
            foreach (float angle in new[] { 25f, 150f, 215f, 320f })
            {
                float a = angle * Mathf.Deg2Rad;
                points.Add(new Vector3(Mathf.Cos(a) * 1.92f, 2.9f + Mathf.Sin(a) * 1.92f, 5.6f));
            }
            points.Add(new Vector3(-3.6f, 4.2f, 3.3f));
            points.Add(new Vector3(3.6f, 4.2f, 3.3f));
            points.Add(new Vector3(0f, floorTop + .01f, 5.4f));
            var strike = new Transform[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                strike[i] = Node(targets, "Strike " + i);
                strike[i].position = space.TransformPoint(points[i]);
            }

            DepthLabCoreLightning lightning = node.gameObject.AddComponent<DepthLabCoreLightning>();
            lightning.bolts = bolts;
            lightning.coreLight = light;
            lightning.coreRadius = .37f;
            lightning.targets = strike;
            lightning.source = voice;
            lightning.crackles = kit.Clips("fire_ignite");
            lightning.thunder = kit.Clips("ambient_weather_thunder1", "ambient_weather_thunder3");
            EditorUtility.SetDirty(lightning);
        }

        /// <summary>
        /// PROB08: hub props that stood on y = 0 although the hub floor's top is lower (the menu plinths off the
        /// platform, and anything else resting there) are extended down to the floor; the arrival platform and the
        /// plinths get cylinder meshes whose UVs tile per metre (the primitive stretched one texture round 19 m).
        /// </summary>
        private static int GroundHubProps(DepthLabApp app)
        {
            Transform space = app.menuSpace.transform;
            Transform floorNode = space.Find("Floor");
            Renderer floor = floorNode != null ? floorNode.GetComponent<Renderer>() : null;
            if (floor == null) return 0;
            float floorTop = floor.bounds.max.y;
            int changed = 0;
            foreach (Transform child in space)
            {
                bool platform = child.name == "Central arrival platform";
                if (!platform && child.name != "Menu plinth") continue;
                Renderer renderer = child.GetComponent<Renderer>();
                if (renderer == null) continue;
                float top = renderer.bounds.max.y;
                float bottom = Mathf.Min(renderer.bounds.min.y, floorTop - .02f);
                Undo.RecordObject(child, "Final round hub grounding");
                float diameter = child.lossyScale.x;
                float height = top - bottom;
                Mesh mesh = AbsurdAnnexBuilder.TiledCylinder("Hub Cylinder " + diameter.ToString("F2") + "x" +
                    height.ToString("F2"), new Vector3(diameter, height, child.lossyScale.z));
                MeshFilter filter = child.GetComponent<MeshFilter>();
                Undo.RecordObject(filter, "Final round hub grounding");
                filter.sharedMesh = mesh;
                child.localScale = new Vector3(child.localScale.x, height, child.localScale.z);
                Vector3 position = child.position;
                position.y = (top + bottom) * .5f;
                child.position = position;
                Collider collider = child.GetComponent<Collider>();
                if (collider != null && !(collider is MeshCollider))
                {
                    Undo.DestroyObjectImmediate(collider);
                    collider = null;
                }
                if (platform || collider != null)
                {
                    MeshCollider shape = collider as MeshCollider ?? Undo.AddComponent<MeshCollider>(child.gameObject);
                    shape.sharedMesh = mesh;
                    shape.convex = true;
                }
                changed++;
            }
            return changed;
        }

        /// <summary>
        /// PROB07: the glowing seeds in Lab 02 now light their trees: one soft point light per side of each layer
        /// (six in all), coloured like the seeds, at the centre of that cluster.
        /// </summary>
        private static int ForestSeedLights(DepthLabApp app)
        {
            if (app.chapters == null || app.chapters.Length < 2 || app.chapters[1] == null) return 0;
            Transform chapter = app.chapters[1].transform;
            var clusters = new Dictionary<string, (Vector3 sum, Color color, int count)>();
            foreach (Transform tree in chapter)
            {
                if (!tree.name.StartsWith("Layer ") || !tree.name.EndsWith(" alien tree")) continue;
                string key = tree.name + (tree.localPosition.x < 0f ? " west" : " east");
                foreach (Transform part in tree)
                {
                    if (part.name != "Bioluminescent seed") continue;
                    Renderer renderer = part.GetComponent<Renderer>();
                    Color color = renderer != null && renderer.sharedMaterial != null &&
                        renderer.sharedMaterial.HasProperty("_BaseColor")
                        ? renderer.sharedMaterial.GetColor("_BaseColor") : Color.cyan;
                    clusters.TryGetValue(key, out (Vector3 sum, Color color, int count) entry);
                    clusters[key] = (entry.sum + part.position, color, entry.count + 1);
                }
            }
            Transform group = Recreate(chapter, "Seed Glow Lights", Vector3.zero);
            int made = 0;
            foreach (KeyValuePair<string, (Vector3 sum, Color color, int count)> cluster in clusters)
            {
                if (cluster.Value.count == 0) continue;
                Light light = Node(group, "Seed Glow " + cluster.Key).gameObject.AddComponent<Light>();
                light.transform.position = cluster.Value.sum / cluster.Value.count + Vector3.up * .15f;
                light.type = LightType.Point;
                light.color = cluster.Value.color;
                light.range = 3.4f;
                light.intensity = 1.6f;
                light.shadows = LightShadows.None;
                made++;
            }
            // Other bright solid-colour panels in the lab (the white slab overhead, the red bar over the exit) light
            // their surroundings too. Thin trim lines and the seeds are left out; at most six extra lights.
            var panels = new List<string>();
            foreach (Renderer renderer in chapter.GetComponentsInChildren<Renderer>(true))
            {
                if (panels.Count >= 6) break;
                if (!(renderer is MeshRenderer) || renderer.name == "Bioluminescent seed") continue;
                // Task stimuli keep their own look: the landing pads and decoy islands must not gain a light cue.
                string lower = renderer.name.ToLowerInvariant();
                if (lower.Contains("island") || lower.Contains("pad") || lower.Contains("platform") || lower.Contains("rim") ||
                    lower.Contains("marker") || lower.Contains("target") || lower.Contains("readiness")) continue;
                Material material = renderer.sharedMaterial;
                if (material == null || material.shader == null || material.shader.name != "Universal Render Pipeline/Unlit" ||
                    !material.HasProperty("_BaseColor")) continue;
                Color color = material.GetColor("_BaseColor");
                float luminance = .2126f * color.r + .7152f * color.g + .0722f * color.b;
                Vector3 size = renderer.bounds.size;
                float largest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                float smallest = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
                if (luminance < .45f || largest < .5f || smallest < .03f || largest > 6f) continue;
                Light light = Node(group, "Panel Glow " + renderer.name).gameObject.AddComponent<Light>();
                light.transform.position = renderer.bounds.center - Vector3.up * (size.y * .5f + .1f);
                light.type = LightType.Point;
                light.color = color;
                light.range = Mathf.Clamp(largest * 2.2f, 2.5f, 5f);
                light.intensity = 1.1f;
                light.shadows = LightShadows.None;
                panels.Add(renderer.name);
                made++;
            }
            if (panels.Count > 0) Debug.Log("Final round: Lab 02 panel lights for " + string.Join(", ", panels));
            return made;
        }

        private static Material UnlitMaterial(string name, Color color)
        {
            string path = FinalRoundAssets.Folder + "/" + name + ".mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------------------------------------------------------------- T11 reflectance on non-pixel materials

        /// <summary>
        /// Every generated Lit material in the scene outside the pixel pass (annex stimuli, reference models, the robot,
        /// lamps) gets the same either-or rule: bare metal reflects clearly, everything else is fully matte. Lab 04's
        /// material samples and mirror are the task's own cue and are left untouched.
        /// </summary>
        private static int SetGeneratedReflectance(Scene scene)
        {
            string[] roots = { "Assets/DepthLab/Generated/Absurd/", "Assets/DepthLab/Generated/ReferenceModels/",
                "Assets/DepthLab/Generated/Nova/", FinalRoundAssets.Folder + "/" };
            string[] excluded = { "Sample", "Reflector", "Mirror" };
            string[] metal = { "Graphite", "Titanium", "Metal", "Iron" };
            int count = 0;
            var materials = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>(true))
                .SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct();
            foreach (Material material in materials)
            {
                string path = AssetDatabase.GetAssetPath(material);
                if (!roots.Any(path.StartsWith) || material.shader == null ||
                    material.shader.name != "Universal Render Pipeline/Lit") continue;
                if (excluded.Any(e => material.name.IndexOf(e, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                bool reflective = metal.Any(k => material.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) &&
                    material.name.IndexOf("Lamp", StringComparison.OrdinalIgnoreCase) < 0;
                PixelTextureTools.SetReflectance(material, reflective, reflective ? 4 : 0);
                EditorUtility.SetDirty(material);
                count++;
            }
            return count;
        }

        // ---------------------------------------------------------------- helpers

        private static Transform Recreate(Transform parent, string name, Vector3 localPosition)
        {
            Transform old = parent.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            Transform node = Node(parent, name, localPosition);
            Undo.RegisterCreatedObjectUndo(node.gameObject, "Final round");
            return node;
        }

        private static Transform Node(Transform parent, string name, Vector3 localPosition = default)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = localPosition;
            return node;
        }

        /// <summary>
        /// A reference model scaled so its bounds measure <paramref name="metres"/> along <paramref name="axis"/>; its
        /// bottom centre (or centre when <paramref name="centred"/>) lands on <paramref name="point"/>.
        /// </summary>
        private static GameObject PlaceModel(Transform parent, string name, string model, int axis, float metres,
            Vector3 point, Quaternion rotation, bool centred)
        {
            if (!ReferenceModelTools.Exists(model))
            {
                Debug.LogWarning("Final round: model '" + model + "' is missing; skipped.");
                return null;
            }
            GameObject node = ReferenceModelTools.Create(model, name, parent);
            Bounds bounds = node.GetComponent<MeshFilter>().sharedMesh.bounds;
            float scale = metres / Mathf.Max(bounds.size[axis], 1e-4f);
            node.transform.localRotation = rotation;
            node.transform.localScale = Vector3.one * scale;
            Vector3 offset = rotation * (bounds.center * scale);
            if (!centred)
            {
                float lowest = float.MaxValue;
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                    lowest = Mathf.Min(lowest, (rotation * ((bounds.center + Vector3.Scale(bounds.extents, sign)) * scale)).y);
                }
                offset.y = lowest;
            }
            node.transform.localPosition = point - offset;
            return node;
        }
    }
}
