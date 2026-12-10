using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace DepthLab.Editor
{
    /// <summary>
    /// Round 3 of the final-round pass (playtest notes of 2026-12-10), hub and labs side:
    /// <list type="bullet">
    /// <item>the hub crowd: four new soldiers from the Models folder (ENG infantry, light infantry, marine, air
    /// assault; skinned from their own skeletons) cheer the robot fight, patrol, salute at the annex console; a stage
    /// on the left of the lobby where everybody dances once the annex is cleared (HubCrowd, HubParty);</item>
    /// <item>the other new models as hub oddities (Big Ben on a dome rock, a Type 20 nose-dived into the floor, an
    /// Sd.Kfz. 234 rammed into the right wall);</item>
    /// <item>Lab 04 decals from the user's palette: the dispenser eye behind the receiver, glowstone behind the
    /// emitter;</item>
    /// <item>the VR comfort vignette (the pack's misc/vignette.png) on the head camera, and the settings text that
    /// said there was none.</item>
    /// </list>
    /// </summary>
    public static partial class DepthLabFinalRound
    {
        private const string OldComfortText = "桌面 WASD 连续移动，Q/E 连续转向。\nVR 模式设置不影响桌面。此版本没有暗角舒适遮罩。";
        public const string ComfortText = "桌面 WASD 连续移动，Q/E 连续转向。\nVR 模式设置不影响桌面。VR 中移动或转向时，视野边缘会短暂变暗（舒适遮罩）。";
        private static readonly Vector3 StageCentre = new Vector3(-5.3f, 0f, 4.4f);
        private static readonly Vector3 StageSize = new Vector3(2f, .3f, 3.6f);

        private static void Round3(DepthLabApp app, FinalRoundAssets.Kit kit, TMP_FontAsset font)
        {
            float floor = HubFloorY(app);
            BuildHubCrowd(app, kit, floor);
            BuildNewModels(app, floor);
            int plates = Lab04Decals(app);
            bool vignette = ComfortVignette(app, kit);
            int texts = ComfortSettingsText(app);
            string gravity = PlayerGravity(app);
            string chinese = ChineseFont();
            Debug.Log("FINAL_ROUND_3_HUB: crowd and stage built, Lab 04 decals " + plates + ", vignette " +
                (vignette ? "on" : "missing (no misc/vignette.png)") + ", settings texts updated " + texts + ", " +
                gravity + ", " + chinese + ".");
        }

        private const string UnifontPath = "Assets/Localization/Fonts/unifont-18.0.02.otf";
        private const string LocalizationSettingsPath = "Assets/Localization/Resources/DistortedSpaceLocalization.asset";

        /// <summary>
        /// Chinese text in GNU Unifont (the user's choice, 2026-12-10): a dynamic font import of the project copy,
        /// assigned to the localization settings; LocalizedTextApplier puts it first while Chinese is selected.
        /// </summary>
        private static string ChineseFont()
        {
            var importer = AssetImporter.GetAtPath(UnifontPath) as TrueTypeFontImporter;
            if (importer == null) return "Chinese font missing (" + UnifontPath + ")";
            if (importer.fontTextureCase != FontTextureCase.Dynamic || !importer.includeFontData)
            {
                importer.fontTextureCase = FontTextureCase.Dynamic;
                importer.includeFontData = true;
                importer.SaveAndReimport();
            }
            Font unifont = AssetDatabase.LoadAssetAtPath<Font>(UnifontPath);
            var settings = AssetDatabase.LoadAssetAtPath<DistortedSpace.Localization.LocalizationSettings>(LocalizationSettingsPath);
            if (unifont == null || settings == null) return "Chinese font not assigned (font or settings missing)";
            if (settings.chineseFont != unifont)
            {
                settings.chineseFont = unifont;
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssetIfDirty(settings);
            }
            return "Chinese font " + unifont.name;
        }

        /// <summary>
        /// PROB11: this scene's player rig never had <see cref="DepthLabPlayerSafety"/>, the component that pulls the
        /// collision capsule down (and brings back a player who fell out of the world), so whatever the player climbed
        /// (the tank's barrel ramp) they stayed at that height. Adds it for free-roam activities only (the annex): the
        /// hub's round arrival platform is 0.3 m high, more than the capsule's step, so gravity there would strand a
        /// tutorial player on the floor beside it. Checks that the annex floors the player walks on have colliders.
        /// </summary>
        private static string PlayerGravity(DepthLabApp app)
        {
            DepthLabPlayerSafety safety = app.GetComponent<DepthLabPlayerSafety>();
            bool added = safety == null;
            if (added) safety = app.gameObject.AddComponent<DepthLabPlayerSafety>();
            safety.app = app;
            safety.freeRoamOnly = true;
            EditorUtility.SetDirty(safety);

            Absurd.AbsurdAnnex annex = Object.FindAnyObjectByType<Absurd.AbsurdAnnex>(FindObjectsInactive.Include);
            if (annex == null) return "player gravity " + (added ? "added" : "kept") + " (no annex to probe)";
            // Spawn, hall, pond side, corridor, duck room, back corridor, hall end (annex-local, on the floor).
            Vector3[] spots =
            {
                Absurd.AbsurdLayout.Spawn, new Vector3(0f, 0f, 12f), new Vector3(-.4f, 0f, 19.6f),
                new Vector3(-12f, 0f, 16.7f), new Vector3(-11f, 0f, 21f), new Vector3(-13f, 0f, 27.2f),
                new Vector3(0f, 0f, 34f)
            };
            bool wasActive = annex.gameObject.activeSelf;
            if (!wasActive) annex.gameObject.SetActive(true);
            Physics.SyncTransforms();
            var missing = new List<string>();
            foreach (Vector3 spot in spots)
            {
                Vector3 world = annex.transform.TransformPoint(spot);
                bool floor = false;
                foreach (RaycastHit hit in Physics.RaycastAll(world + Vector3.up * .6f, Vector3.down, 1.4f,
                             Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!hit.collider.transform.IsChildOf(app.playerRoot) && hit.normal.y > .8f)
                        floor = true;
                if (!floor) missing.Add(spot.ToString("F1"));
            }
            if (!wasActive) annex.gameObject.SetActive(false);
            Physics.SyncTransforms();
            if (missing.Count > 0)
                Debug.LogWarning("FINAL_ROUND_3_GRAVITY: no floor collider under annex " + string.Join(", ", missing) +
                    "; gravity would drop the player there.");
            return "player gravity " + (added ? "added" : "kept") + " for the annex (" + (spots.Length - missing.Count) +
                "/" + spots.Length + " probes on a floor)";
        }

        /// <summary>Top of the hub floor in the menu space's local frame.</summary>
        private static float HubFloorY(DepthLabApp app)
        {
            Transform floor = app.menuSpace.transform.Find("Floor");
            Renderer renderer = floor != null ? floor.GetComponent<Renderer>() : null;
            return renderer != null ? app.menuSpace.transform.InverseTransformPoint(renderer.bounds.max).y : 0f;
        }

        // ---------------------------------------------------------------- the crowd and the stage

        private static void BuildHubCrowd(DepthLabApp app, FinalRoundAssets.Kit kit, float floor)
        {
            Transform space = app.menuSpace.transform;
            Transform group = Recreate(space, "Hub Crowd", Vector3.zero);
            LobbyBrawl brawl = space.GetComponentInChildren<LobbyBrawl>(true);

            // The stage: a planked platform on the left of the lobby, between the ribs and the wall, facing the spawn.
            Transform stage = Node(group, "Hub Stage", new Vector3(StageCentre.x, floor, StageCentre.z));
            Material planks = HubMaterial("Hub Stage Planks", new Color(.72f, .56f, .38f));
            Material trim = UnlitMaterial("Hub Stage Trim", FinalRoundAssets.Style.Amber);
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "Stage Deck";
            deck.transform.SetParent(stage, false);
            deck.transform.localPosition = new Vector3(0f, StageSize.y * .5f, 0f);
            deck.transform.localScale = StageSize;
            deck.GetComponent<MeshRenderer>().sharedMaterial = planks;
            GameObjectUtility.SetStaticEditorFlags(deck, StaticEditorFlags.BatchingStatic);
            GameObject edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            edge.name = "Stage Edge Light";
            Object.DestroyImmediate(edge.GetComponent<Collider>());
            edge.transform.SetParent(stage, false);
            // 1 cm proud of the deck's front face and top, so the two never share a plane.
            edge.transform.localPosition = new Vector3(StageSize.x * .5f + .01f, StageSize.y - .03f, 0f);
            edge.transform.localScale = new Vector3(.03f, .05f, StageSize.z - .02f);
            edge.GetComponent<MeshRenderer>().sharedMaterial = trim;

            // Eight spots in two staggered rows, each turned toward the middle of the lobby.
            var spots = new List<Transform>();
            float top = StageSize.y;
            Vector3 audience = new Vector3(0f, 0f, 2f) - new Vector3(StageCentre.x, 0f, StageCentre.z);
            void Spot(float x, float z)
            {
                Transform slot = Node(stage, "Stage Spot " + (spots.Count + 1), new Vector3(x, top, z));
                Vector3 look = audience - new Vector3(x, 0f, z);
                look.y = 0f;
                slot.localRotation = Quaternion.LookRotation(look.normalized);
                spots.Add(slot);
            }
            Spot(.55f, -.45f);   // the robot, front centre
            Spot(.55f, .45f);    // the brawl soldier
            Spot(.55f, -1.35f);
            Spot(.55f, 1.35f);
            Spot(-.45f, -.9f);
            Spot(-.45f, 0f);
            Spot(-.45f, .9f);
            Spot(-.45f, 1.6f);

            // Party only: the off-duty annex guard and two coloured stage lights.
            Transform party = Node(group, "Party Only");
            foreach ((string name, Color color, float z) in new[] { ("Stage Light A", new Color(1f, .3f, .75f), -1f),
                         ("Stage Light B", new Color(.3f, .85f, 1f), 1f) })
            {
                Light light = Node(party, name, stage.localPosition + new Vector3(1.2f, 2.6f, z)).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = color;
                light.range = 5f;
                light.intensity = 2.2f;
                light.shadows = LightShadows.None;
            }

            var dancers = new List<HubDancer>();
            Transform fight = brawl != null ? brawl.transform : null;
            HubDancer Soldier(Transform parent, string name, string model, Vector3 position, float yaw, HubIdle idle, int style,
                string texture = null)
            {
                if (!ReferenceModelTools.HasSkin(model) || !ReferenceModelTools.Exists(model))
                {
                    Debug.LogWarning("Final round 3: no skeleton for " + model + "; run Tools/pdx_to_unity.py. Skipped.");
                    return null;
                }
                Transform root = Node(parent, name, new Vector3(position.x, floor, position.z));
                root.localRotation = Quaternion.Euler(0f, yaw, 0f);
                GameObject skinned = ReferenceModelTools.CreateSkinned(model, name + " Model", root);
                SkinnedMeshRenderer skin = skinned.GetComponent<SkinnedMeshRenderer>();
                Bounds bounds = skin.sharedMesh.bounds;
                float scale = 1.8f / Mathf.Max(1e-4f, bounds.size.y);
                skinned.transform.localScale = Vector3.one * scale;
                skinned.transform.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);
                if (texture != null)
                {
                    Material uniform = UniformMaterial(skin.sharedMaterial, texture);
                    if (uniform != null) skin.sharedMaterial = uniform;
                }
                HubDancer dancer = root.gameObject.AddComponent<HubDancer>();
                dancer.model = skinned.transform;
                dancer.idle = idle;
                dancer.danceStyle = style;
                dancer.watch = fight;
                dancers.Add(dancer);
                return dancer;
            }

            float Yaw(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
            Vector3 fightCentre = fight != null ? fight.localPosition : new Vector3(4.8f, 0f, 4.9f);
            var cheerA = new Vector3(3.35f, 0f, 3.2f);
            var cheerB = new Vector3(5.95f, 0f, 3.05f);
            Soldier(group, "Spectator Infantry", "ENG_infantry", cheerA, Yaw(cheerA, fightCentre), HubIdle.Cheer, 0);
            Soldier(group, "Spectator Light Infantry", "ENG_light_infantry", cheerB, Yaw(cheerB, fightCentre), HubIdle.Cheer, 2);
            HubDancer patrol = Soldier(group, "Patrolling Marine", "ENG_marine", new Vector3(-5.35f, 0f, -3.1f), 0f,
                HubIdle.Patrol, 1, "tno_ENG_marine_diffuse");
            if (patrol != null)
            {
                patrol.patrolA = new Vector3(-5.35f, floor, -3.1f);
                patrol.patrolB = new Vector3(-5.35f, floor, 1.7f);
            }
            var consoleGuard = new Vector3(1.75f, 0f, -3.85f);
            Soldier(group, "Console Air Assault", "ENG_air_assault", consoleGuard, Yaw(consoleGuard, new Vector3(0f, 0f, 0f)),
                HubIdle.Salute, 4);
            Soldier(party, "Off-Duty Guard", "AGL_militia_infantry", new Vector3(StageCentre.x, 0f, StageCentre.z), 90f,
                HubIdle.Chat, 0);

            AudioSource beat = Node(stage, "Stage Beat", new Vector3(0f, 1.6f, 0f)).gameObject.AddComponent<AudioSource>();
            beat.playOnAwake = false;
            beat.spatialBlend = .9f;
            beat.rolloffMode = AudioRolloffMode.Linear;
            beat.minDistance = 4f;
            beat.maxDistance = 26f;
            beat.dopplerLevel = 0f;

            HubCrowd crowd = group.gameObject.AddComponent<HubCrowd>();
            crowd.dancers = dancers.ToArray();
            crowd.stageSlots = spots.ToArray();
            crowd.brawl = brawl;
            if (brawl != null && brawl.human != null)
            {
                crowd.brawlPose = brawl.human.GetComponent<DepthLabBrawlerPose>();
                crowd.brawlDancer = brawl.human.GetComponent<HubDancer>();
            }
            crowd.partyOnly = party.gameObject;
            crowd.beatSource = beat;
            crowd.kick = kit.Clip("note_bass");
            crowd.tick = kit.Clip("random_click");
            crowd.melody = kit.Clips("note_pling");
            party.gameObject.SetActive(false);
        }

        /// <summary>The marine wears his own uniform (tno_ENG_marine_diffuse): a copy of the shared soldier material.</summary>
        private static Material UniformMaterial(Material shared, string texture)
        {
            Texture2D map = AssetDatabase.LoadAssetAtPath<Texture2D>(ReferenceModelTools.TextureFolder + "/" + texture + ".png");
            if (shared == null || map == null) return null;
            string path = ReferenceModelTools.OutputFolder + "/Materials/" + texture + " NoPixel.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shared) { name = texture + " NoPixel" };
                AssetDatabase.CreateAsset(material, path);
            }
            else material.CopyPropertiesFromMaterial(shared);
            foreach (string property in new[] { "_BaseMap", "_MainTex" })
                if (material.HasProperty(property)) material.SetTexture(property, map);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------------------------------------------------------------- new models as hub oddities (T6/T8)

        private static void BuildNewModels(DepthLabApp app, float floor)
        {
            Transform group = Recreate(app.menuSpace.transform, "Hub Oddities 2", Vector3.zero);
            // Back right: a 4.6 m Big Ben leaning out of a dome of rock.
            GameObject rock = PlaceModel(group, "Dome Rock", "DomeRock", 0, 2.8f, new Vector3(5.2f, floor - .55f, 6.8f),
                Quaternion.Euler(0f, 35f, 0f), false);
            Solid(rock);
            GameObject ben = PlaceModel(group, "Leaning Big Ben", "big_ben", 1, 4.6f, new Vector3(5.35f, floor + .2f, 7.05f),
                Quaternion.Euler(-7f, -145f, 9f), false);
            Solid(ben);
            // Front right, behind the spawn: a Type 20 that dived nose-first into the floor.
            GameObject type20 = PlaceModel(group, "Floor-Dived Type 20", "Type20", 2, 4.6f, new Vector3(4.7f, floor - 1.1f, -3.1f),
                Quaternion.Euler(28f, -125f, 7f), false);
            Solid(type20);
            // Right wall, above head height: an armoured car rammed in nose first, rear wheels in the air.
            PlaceModel(group, "Wall-Rammed Sd.Kfz. 234", "SdKfz2345", 2, 4.4f, new Vector3(5.6f, floor + 2.35f, .9f),
                Quaternion.Euler(18f, 92f, -6f), true);
        }

        /// <summary>A box collider on the model's mesh bounds, so the desktop player cannot walk through it.</summary>
        private static void Solid(GameObject node)
        {
            if (node == null) return;
            Bounds bounds = node.GetComponent<MeshFilter>().sharedMesh.bounds;
            BoxCollider box = node.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
        }

        // ---------------------------------------------------------------- Lab 04 decals

        /// <summary>
        /// The palette's dispenser eye on a plate behind the receiver ("shine the light into the eye") and glowstone
        /// behind the emitter (a light source at a glance). Behind, so neither hides the sphere or blocks the beam
        /// (the hit test is geometric anyway).
        /// </summary>
        private static int Lab04Decals(DepthLabApp app)
        {
            ReflectionChapter lab = app.chapters != null ? app.chapters.OfType<ReflectionChapter>().FirstOrDefault() : null;
            if (lab == null || lab.receiver == null || lab.emitter == null) return 0;
            Material eye = HubMaterial("CH04_Receiver Eye Decal", Color.white);
            Material glow = HubMaterial("CH04_Emitter Glow Decal", Color.white);
            Vector3 mirror = lab.reflectorAnchor != null ? lab.reflectorAnchor.position : lab.transform.position;
            Plate(lab.transform, "Receiver Eye Plate", lab.receiver.position, mirror, .48f, .78f, eye);
            Plate(lab.transform, "Emitter Glow Plate", lab.emitter.position, mirror, .2f, .34f, glow);
            return 2;
        }

        private static void Plate(Transform parent, string name, Vector3 at, Vector3 facing, float behind, float size, Material material)
        {
            Transform old = parent.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            Vector3 toward = facing - at;
            toward.y = 0f;
            toward = toward.sqrMagnitude > 1e-4f ? toward.normalized : Vector3.forward;
            GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = name;
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            plate.transform.SetParent(parent, true);
            plate.transform.SetPositionAndRotation(at - toward * behind, Quaternion.LookRotation(toward));
            plate.transform.localScale = new Vector3(size, size, .03f);
            plate.GetComponent<MeshRenderer>().sharedMaterial = material;
            Undo.RegisterCreatedObjectUndo(plate, "Final round 3");
        }

        // ---------------------------------------------------------------- comfort vignette

        private static bool ComfortVignette(DepthLabApp app, FinalRoundAssets.Kit kit)
        {
            if (kit.vignette == null || app.headCamera == null) return false;
            GameObject camera = app.headCamera.gameObject;
            DepthLabComfortVignette vignette = camera.GetComponent<DepthLabComfortVignette>();
            if (vignette == null) vignette = Undo.AddComponent<DepthLabComfortVignette>(camera);
            Undo.RecordObject(vignette, "Final round 3");
            vignette.app = app;
            vignette.material = kit.vignette;
            EditorUtility.SetDirty(vignette);
            return true;
        }

        /// <summary>The settings page said "this build has no comfort vignette"; it has one now.</summary>
        private static int ComfortSettingsText(DepthLabApp app)
        {
            int changed = 0;
            foreach (TMP_Text text in app.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.text != OldComfortText) continue;
                Undo.RecordObject(text, "Final round 3");
                text.text = ComfortText;
                EditorUtility.SetDirty(text);
                changed++;
            }
            return changed;
        }

        // ---------------------------------------------------------------- materials

        private static Material HubMaterial(string name, Color color)
        {
            string path = FinalRoundAssets.Folder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (material == null)
            {
                material = new Material(lit) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = lit;
            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
