using System;
using System.IO;
using DepthLab.Absurd;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace DepthLab.Editor
{
    /// <summary>
    /// DEPTHLAB/Absurd Annex/Build Or Rebuild: generates the post-lab annex at x = 60 from primitives plus the
    /// project's own reference models (Models folder, via ReferenceModelTools), its Nova tutor and the hub portal
    /// console, then runs the pixel-texture pass. Re-running replaces only objects carrying AbsurdAnnex/AbsurdPortal;
    /// existing hierarchy names are never touched.
    /// </summary>
    public static partial class AbsurdAnnexBuilder
    {
        public const string RootName = "Absurd Annex";
        public const string PortalName = "Absurd Annex Portal";
        private const string FontPath = "Assets/DepthLab/Generated/DepthLab Latin SDF.asset";
        private const string MaterialFolder = "Assets/DepthLab/Generated/Absurd";
        private const float Wall = .2f;
        private const int IgnoreRaycastLayer = 2;
        // Behind the central arrival platform (6 x 6 m at the origin), facing it: reachable on foot on desktop and
        // by turning round and pointing in VR (the hub has no stick locomotion in VR).
        private static readonly Vector3 PortalPosition = new Vector3(0f, 1.45f, -3.35f);
        private static FinalRoundAssets.Kit kit;
        private static readonly Color Cyan = new Color(.22f, .94f, 1f);
        private static readonly Color Amber = new Color(1f, .77f, .35f);
        private static readonly Color Violet = new Color(.66f, .33f, .97f);
        private static readonly Color Paper = new Color(.92f, .98f, 1f);
        private static readonly Color Muted = new Color(.65f, .81f, .87f);

        private sealed class Palette
        {
            public Material floor, wall, ceiling, ledge, metal, door, plate, crate, rack, rod, gold, water, boot;
            public Material roomA, roomB, duck, beak, eye, silhouette, button, bobber, line, plaque;
            // Round 2: placards, robot arm, halo, riveted doors, low-poly pond.
            public Material trim, halo, joint, accent, doorUpper, doorLower, pondBank, pondBed, pondRock, lily, reeds;
            // Round 3: the user's texture palette (pixel pass patterns Cracked, Console, Speaker, Slot, Tnt, Hay).
            public Material cracked, housing, speaker, slot, tnt, wanted;
        }

        private static Palette palette;

        [MenuItem("DEPTHLAB/Absurd Annex/Build Or Rebuild")]
        public static void Build()
        {
            if (Application.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Leave Play Mode and finish compiling before building the annex.");
            Scene scene = SceneManager.GetActiveScene();
            DepthLabApp app = FindApp(scene);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null || font.material == null)
                throw new InvalidOperationException("Missing installed DepthLab font: " + FontPath);
            kit = FinalRoundAssets.Ensure();
            int models = BuildReferenceModels();

            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build absurd annex");
            RemoveExisting(scene);
            texturePairs.Clear();
            Palette p = CreatePalette();
            palette = p;

            var rootObject = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(rootObject, "Build absurd annex");
            Transform root = rootObject.transform;
            root.SetPositionAndRotation(AbsurdLayout.WorldOrigin, Quaternion.identity);
            AbsurdAnnex annex = rootObject.AddComponent<AbsurdAnnex>();
            AbsurdInteraction interaction = rootObject.AddComponent<AbsurdInteraction>();
            annex.app = app;
            annex.interaction = interaction;
            interaction.annex = annex;
            AssignRays(app, interaction);

            BuildLight(root);
            BuildLobby(root, annex, p, font);
            BuildHall(root, annex, p, font);
            BuildCorridors(root, p);
            annex.room = BuildRoom(root, annex, p, font);
            annex.pointing = Group(root, "Pointing Task").gameObject.AddComponent<PointingTask>();
            annex.pointing.annex = annex;
            // No following tutor any more: the lines live on wall terminals in each zone (final round, T3).
            annex.tutor = null;
            annex.signage = BuildSignage(root, annex, font);
            BuildOddities(root, annex, p);
            BuildGuideArrows(root, annex, annex.finale != null ? annex.finale.transform.parent : null);
            rootObject.SetActive(false);

            AbsurdPortal portal = BuildPortal(app, annex, font);
            int textured = ApplyPixelTextures();
            int paired = ReferenceModelTools.RegisterTextureCondition(scene,
                rootObject.GetComponentsInChildren<Renderer>(true));
            paired += RegisterTexturePairs(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undo);
            Selection.activeGameObject = rootObject;
            Debug.Log("Absurd annex built at x = 60 (inactive until entered) with portal '" + portal.name +
                "' beside the hub menu; " + models + " reference models built (" + paired +
                " flat/textured pairs added to the texture switch); pixel pass changed " + textured + " renderers. " +
                "Save the scene, then run DEPTHLAB/Localization/Apply Chinese In Place to pre-bake the new Chinese " +
                "glyphs.", rootObject);
        }

        [MenuItem("DEPTHLAB/Absurd Annex/Remove")]
        public static void Remove()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Leave Play Mode first.");
            Scene scene = SceneManager.GetActiveScene();
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Remove absurd annex");
            RemoveExisting(scene);
            Undo.CollapseUndoOperations(undo);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("DEPTHLAB/Absurd Annex/Open Telemetry Folder")]
        public static void OpenTelemetryFolder()
        {
            string folder = Path.Combine(Application.persistentDataPath, AbsurdTelemetry.FolderName);
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }

        private static int ApplyPixelTextures()
        {
            try
            {
                return PixelTextureTools.GenerateAndApply();
            }
            catch (Exception exception)
            {
                Debug.LogError("Annex built, but the pixel-texture pass failed: " + exception.Message +
                    " Run DEPTHLAB/Pixel Textures manually after fixing it.");
                return 0;
            }
        }

        /// <summary>Converts every model in Assets/DepthLab/ReferenceModels into meshes, materials and prefabs.</summary>
        private static int BuildReferenceModels()
        {
            try
            {
                return ReferenceModelTools.BuildAll();
            }
            catch (Exception exception)
            {
                Debug.LogError("Reference models could not be built; the annex is built without the ones that fail: " +
                    exception.Message);
                return 0;
            }
        }

        private static DepthLabApp FindApp(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Open the DepthLab scene first.");
            DepthLabApp found = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (DepthLabApp app in root.GetComponentsInChildren<DepthLabApp>(true))
                {
                    if (found != null) throw new InvalidOperationException("Expected exactly one DepthLabApp.");
                    found = app;
                }
            if (found == null || found.menuSpace == null || found.headCamera == null || found.playerRoot == null ||
                found.input == null || found.settings == null)
                throw new InvalidOperationException(
                    "The annex needs the installed DepthLabApp with its menu space, camera, rig, input and settings.");
            return found;
        }

        private static void RemoveExisting(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (AbsurdAnnex annex in root.GetComponentsInChildren<AbsurdAnnex>(true))
                    if (annex != null) Undo.DestroyObjectImmediate(annex.gameObject);
                if (root == null) continue;
                foreach (AbsurdPortal portal in root.GetComponentsInChildren<AbsurdPortal>(true))
                    if (portal != null) Undo.DestroyObjectImmediate(portal.gameObject);
            }
        }

        private static void AssignRays(DepthLabApp app, AbsurdInteraction interaction)
        {
            foreach (XRRayInteractor ray in app.playerRoot.GetComponentsInChildren<XRRayInteractor>(true))
            {
                Transform parent = ray.transform.parent;
                if (parent == null) continue;
                if (interaction.leftRay == null && parent.name == "Left Controller") interaction.leftRay = ray;
                else if (interaction.rightRay == null && parent.name == "Right Controller") interaction.rightRay = ray;
            }
        }

        private static Palette CreatePalette()
        {
            EnsureFolder(MaterialFolder);
            // Names drive the pixel pass keywords; "NoPixel" keeps stimuli and UI-like parts untextured.
            return new Palette
            {
                floor = Lit("Absurd Floor", new Color(.72f, .74f, .78f)),
                wall = Lit("Absurd Wall", new Color(.8f, .72f, .64f)),
                ceiling = Lit("Absurd Ceiling", new Color(.45f, .47f, .53f)),
                ledge = Lit("Absurd Ledge Structure", new Color(.58f, .6f, .66f)),
                metal = Lit("Absurd Metal", new Color(.62f, .66f, .72f), .3f, .4f),
                door = Lit("Absurd Door Metal", new Color(.36f, .52f, .64f), .3f, .4f),
                plate = Lit("Absurd Plate Amber", new Color(1f, .72f, .25f)),
                crate = Lit("Absurd Crate Wood", new Color(.74f, .52f, .3f)),
                rack = Lit("Absurd Rack Wood", new Color(.6f, .42f, .26f)),
                rod = Lit("Absurd Rod Wood", new Color(.5f, .33f, .18f)),
                gold = Lit("Absurd Key Gold", new Color(1f, .82f, .2f), .45f, .6f),
                water = WaterMaterial(),
                boot = Lit("Absurd Boot Cloth", new Color(.38f, .26f, .2f)),
                roomA = Lit("Absurd Room A Cream", new Color(.96f, .89f, .72f)),
                roomB = Lit("Absurd Room B Teal", new Color(.3f, .7f, .68f)),
                duck = Lit("Absurd Duck NoPixel", new Color(1f, .86f, .15f)),
                beak = Lit("Absurd Beak NoPixel", new Color(1f, .5f, .1f)),
                eye = Lit("Absurd Eye NoPixel", new Color(.05f, .05f, .06f)),
                silhouette = Lit("Absurd Silhouette NoPixel", new Color(.08f, .08f, .1f)),
                button = Lit("Absurd Button NoPixel", new Color(.1f, .3f, .36f)),
                bobber = Lit("Absurd Bobber NoPixel", new Color(.95f, .15f, .12f)),
                line = Unlit("Absurd Line", new Color(.95f, .97f, 1f)),
                // PROB05/06: dark enamel placards with an amber rule replace the wooden boards behind signs.
                plaque = Lit("Absurd Placard Panel NoPixel", new Color(.055f, .07f, .08f), .25f),
                trim = Unlit("Absurd Placard Trim", FinalRoundAssets.Style.Amber),
                halo = Unlit("Absurd Halo", new Color(1f, .83f, .4f)),
                joint = Lit("Absurd Arm Joint NoPixel", new Color(.13f, .14f, .16f), .3f),
                accent = Unlit("Absurd Arm Accent", FinalRoundAssets.Style.Amber),
                doorUpper = Textured("Absurd Door Upper", "altdoortop2.png", Color.white),
                doorLower = Textured("Absurd Door Lower", "altdoorbottom2.png", Color.white),
                pondBank = Textured("Absurd Pond Bank", "cobblestone_mossy.png", Color.white),
                pondBed = Textured("Absurd Pond Bed", "sand.png", new Color(.8f, .78f, .7f)),
                pondRock = Textured("Absurd Pond Rock", "Assets/DepthLab/Minecraft/Stone.png", new Color(.85f, .87f, .84f)),
                lily = Textured("Absurd Lily Pad", "waterlily.png", new Color(.75f, 1f, .7f), true, true),
                reeds = Textured("Absurd Reeds", "reeds.png", Color.white, true, true),
                cracked = Lit("Absurd Breach Cracked Stone", new Color(.66f, .64f, .62f)),
                housing = Lit("Absurd Terminal Housing", new Color(.72f, .72f, .68f)),
                speaker = Lit("Absurd Terminal Speaker", new Color(.6f, .55f, .5f)),
                slot = Lit("Absurd Socket Slot", new Color(.74f, .72f, .68f)),
                tnt = Lit("Absurd TNT Charge", Color.white),
                wanted = Lit("Absurd Wanted Poster", new Color(.96f, .93f, .86f))
            };
        }

        private static void BuildLight(Transform root)
        {
            Transform node = Group(root, "Absurd Key Light");
            node.localRotation = Quaternion.Euler(50f, -30f, 0f);
            Light light = node.gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, .96f, .9f);
            light.shadows = LightShadows.None;
        }

        private static void BuildLobby(Transform root, AbsurdAnnex annex, Palette p, TMP_FontAsset font)
        {
            Transform lobby = Group(root, "Lobby");
            float height = AbsurdLayout.LobbyWallHeight;
            Shell(lobby, AbsurdLayout.Lobby, height, p);
            WallX(lobby, "South Wall", -5f, -5.1f, 5.1f, height, p.wall);
            WallZ(lobby, "West Wall", -5f, -5.1f, 7f, height, p.wall);
            WallZ(lobby, "East Wall", 5f, -5.1f, 7f, height, p.wall);
            Label3D(lobby, "Annex Sign", "荒诞附馆", new Vector3(0f, 3.2f, 6.85f), Quaternion.identity, 4f, Cyan,
                font, new Vector2(6f, 1.2f));

            Prop(lobby, "Crate", AbsurdAnnex.CrateId, new Vector3(-1.5f, .25f, .5f), .5f, 10f, p.crate, annex);
            // T6: an armoured car rammed nose-first into the west wall. The upright blocker keeps the player off it.
            if (Model(lobby, "Wall-Stuck BTR-82", "btr82", new Vector3(-6f, 2.35f, 4.4f),
                    Quaternion.Euler(28f, -90f, 12f), 2, 6.6f, false, true) != null)
                Blocker(lobby, "BTR Blocker", new Vector3(-3.9f, 1.5f, 4.4f), new Vector3(2.4f, 3f, 3.2f));
            Prop(lobby, "Small Crate", "small_crate", new Vector3(-2.6f, .15f, 1.6f), .3f, 2f, p.crate, annex);

            Transform plateRoot = Group(lobby, "Pressure Plate", new Vector3(2f, 0f, 3f));
            Box(plateRoot, "Plate Base", new Vector3(0f, .05f, 0f), new Vector3(1.8f, .1f, 1.8f), p.metal, true);
            GameObject top = Box(plateRoot, "Plate Top", new Vector3(0f, .13f, 0f), new Vector3(1.6f, .06f, 1.6f), p.plate, true);
            top.AddComponent<Rigidbody>().isKinematic = true;
            PressurePlate plate = plateRoot.gameObject.AddComponent<PressurePlate>();
            plate.annex = annex;
            plate.top = top.transform;
            plate.readout = Label3D(plateRoot, "Plate Readout", "需要 60 kg / 当前 0 kg", new Vector3(0f, 1.7f, .95f),
                Quaternion.identity, 2.4f, Cyan, font, new Vector2(4f, 1f));

            // A 1.8 m human is the one familiar-size cue in the annex (the mobile suits in the hall have no true size).
            // PROB06/09: skinned and posed in code; he follows the player and can be shot down.
            Guard(lobby, annex, new Vector3(3.9f, 0f, 5.9f), Quaternion.Euler(0f, 180f, 0f));
            // Round 3 palette: the pack's bull "WANTED" bill pasted on the east wall.
            Box(lobby, "Wanted Poster", new Vector3(4.88f, 1.75f, 1.6f), new Vector3(.03f, 1f, 1f), p.wanted, false);
            Label3D(lobby, "Guard Sign", "保安：会跟着你（开枪可将其击倒）", new Vector3(3.9f, 2.25f, 6.85f),
                Quaternion.identity, 1.4f, Cyan, font, new Vector2(2.6f, .62f));
        }

        private static void BuildHall(Transform root, AbsurdAnnex annex, Palette p, TMP_FontAsset font)
        {
            Transform hall = Group(root, "Hall");
            float height = AbsurdLayout.HallWallHeight;
            Shell(hall, AbsurdLayout.Hall, height, p);
            WallX(hall, "South Wall", 7f, -6.1f, 6.1f, height, p.wall, 0f);
            WallX(hall, "North Wall", 40f, -6.1f, 6.1f, height, p.wall);
            WallZ(hall, "East Wall", 6f, 6.9f, 40.1f, height, p.wall);
            WallZ(hall, "West Wall", -6f, 6.9f, 40.1f, height, p.wall, 16.75f);
            Structure(hall, "Key Ledge", new Vector3(0f, 1.5f, 38f), new Vector3(12f, 3f, 4f), p.ledge);
            Label3D(hall, "Hall Sign", "钓鱼厅", new Vector3(0f, 4.6f, 39.85f), Quaternion.identity, 4f, Cyan, font,
                new Vector2(6f, 1.2f));
            annex.hallDoor = Door(hall, "Hall Door", "hall_door", new Vector3(0f, 0f, 7f),
                new Vector3(AbsurdLayout.DoorWidth, AbsurdLayout.DoorHeight, .15f), p.door, annex);
            annex.corridorDoor = Door(hall, "Corridor Door", "corridor_door", new Vector3(-6f, 0f, 16.75f),
                new Vector3(.15f, AbsurdLayout.DoorHeight, AbsurdLayout.DoorWidth), p.door, annex);

            DoorLamp(hall, "Hall Door Lamp", new Vector3(1.45f, 2.75f, 6.84f), annex.hallDoor);
            DoorLamp(hall, "Corridor Door Lamp", new Vector3(-5.84f, 2.75f, 18.1f), annex.corridorDoor);
            BuildKey(hall, annex, p);
            // PROB06-5: a low-poly pond (raised bank, faceted moving water, rocks, lilies, reeds) instead of a blue slab.
            BuildPond(hall, "Pond", new Vector3(2.7f, 0f, 24f), 1.9f, .75f, 7, true);
            BuildBoot(hall, annex, p);
            FuseTank(hall, annex, "Pond Tank", "pond_tank", new Vector3(3.3f, .02f, 23.4f), Quaternion.Euler(0f, -35f, 0f),
                1.7f, 10f, false);
            Label3D(hall, "Pond Sign", "请勿钓坦克", new Vector3(5.8f, 1.15f, 24f), Quaternion.Euler(0f, 90f, 0f), 1.8f,
                Cyan, font, new Vector2(1.9f, .55f));
            BuildRifle(hall, annex, p, font);
            Box(hall, "Wanted Poster", new Vector3(5.88f, 1.9f, 35.6f), new Vector3(.03f, 1.1f, 1.1f), p.wanted, false);
            annex.rod = BuildRod(hall, root, annex, p, font);
            BuildSocket(hall, annex, p, font);
            BuildExhibits(hall, annex, p, font);
        }

        private static void BuildKey(Transform hall, AbsurdAnnex annex, Palette p)
        {
            Transform key = Group(hall, "Key", new Vector3(0f, 3f, 38.4f));
            BoxCollider collider = key.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, .4f, 0f);
            collider.size = new Vector3(2.4f, .8f, .25f);
            key.gameObject.AddComponent<Rigidbody>();
            Box(key, "Bow", new Vector3(-.9f, .4f, 0f), new Vector3(.6f, .8f, .2f), p.gold, false);
            Box(key, "Shaft", new Vector3(.3f, .55f, 0f), new Vector3(1.8f, .18f, .18f), p.gold, false);
            Box(key, "Tooth A", new Vector3(.8f, .32f, 0f), new Vector3(.16f, .3f, .16f), p.gold, false);
            Box(key, "Tooth B", new Vector3(1.08f, .36f, 0f), new Vector3(.16f, .22f, .16f), p.gold, false);
            AbsurdBody body = key.gameObject.AddComponent<AbsurdBody>();
            body.annex = annex;
            body.id = AbsurdAnnex.KeyId;
            body.authoredMass = 40f;
            body.maxRatio = 2f;
            body.grabBeforeCatch = false;
            key.gameObject.AddComponent<ForcedPerspectiveGrab>();
        }

        private static void BuildBoot(Transform hall, AbsurdAnnex annex, Palette p)
        {
            Transform boot = Group(hall, "Boot", new Vector3(2f, .02f, 24.8f));
            BoxCollider collider = boot.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, .22f, .04f);
            collider.size = new Vector3(.3f, .44f, .52f);
            boot.gameObject.AddComponent<Rigidbody>();
            Box(boot, "Leg", new Vector3(0f, .27f, -.05f), new Vector3(.26f, .34f, .26f), p.boot, false);
            Box(boot, "Foot", new Vector3(0f, .07f, .08f), new Vector3(.28f, .14f, .48f), p.boot, false);
            AbsurdBody body = boot.gameObject.AddComponent<AbsurdBody>();
            body.annex = annex;
            body.id = "boot";
            body.authoredMass = 2f;
            body.decoy = true;
            boot.gameObject.AddComponent<ForcedPerspectiveGrab>();
        }

        private static FishingRod BuildRod(Transform hall, Transform root, AbsurdAnnex annex, Palette p, TMP_FontAsset font)
        {
            Transform rack = Group(hall, "Rod Rack", new Vector3(2.6f, 0f, 9.4f));
            Box(rack, "Rack Table", new Vector3(0f, .5f, 0f), new Vector3(1.7f, 1f, .7f), p.rack, true);
            Transform anchor = Group(rack, "Rod Anchor", new Vector3(.75f, 1.06f, 0f));
            anchor.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Label3D(rack, "Rack Sign", "钓竿架：点击装备", new Vector3(0f, 1.75f, 0f), Quaternion.identity, 2f, Cyan, font,
                new Vector2(2.1f, .6f));

            Transform rodRoot = Group(anchor, "Fishing Rod");
            // The grip is the project's beam-saber hilt; a wooden handle stands in when that model is missing.
            if (Model(rodRoot, "Beam Saber Handle", "EFS_beamsord_01", new Vector3(0f, 0f, .15f), Quaternion.identity, 2,
                    .3f, false, true) == null)
                Box(rodRoot, "Handle", new Vector3(0f, 0f, .15f), new Vector3(.05f, .05f, .3f), p.rod, false);
            Box(rodRoot, "Pole", new Vector3(0f, 0f, .75f), new Vector3(.025f, .025f, .9f), p.rod, false);
            Box(rodRoot, "Reel", new Vector3(0f, -.05f, .25f), new Vector3(.08f, .08f, .08f), p.metal, false);
            Transform tip = Group(rodRoot, "Tip", new Vector3(0f, 0f, 1.2f));
            LineRenderer line = Group(rodRoot, "Line").gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = p.line;
            line.widthMultiplier = .006f;
            line.positionCount = 12;
            line.useWorldSpace = true;
            line.numCapVertices = 0;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;

            GameObject bobber = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bobber.name = "Bobber";
            bobber.transform.SetParent(root, false);
            bobber.transform.localScale = Vector3.one * .08f;
            UnityEngine.Object.DestroyImmediate(bobber.GetComponent<Collider>());
            bobber.GetComponent<MeshRenderer>().sharedMaterial = p.bobber;
            bobber.SetActive(false);

            // Kinematic until dropped; the collider only exists so a dropped rod can be clicked and picked up.
            Rigidbody rodBody = rodRoot.gameObject.AddComponent<Rigidbody>();
            rodBody.isKinematic = true;
            rodBody.useGravity = false;
            rodBody.mass = 1f;
            BoxCollider rodPickup = rodRoot.gameObject.AddComponent<BoxCollider>();
            rodPickup.center = new Vector3(0f, 0f, .6f);
            rodPickup.size = new Vector3(.14f, .14f, 1.3f);
            rodPickup.enabled = false;
            FishingRod rod = rodRoot.gameObject.AddComponent<FishingRod>();
            rod.annex = annex;
            rod.tip = tip;
            rod.bobber = bobber.transform;
            rod.line = line;
            rod.rackAnchor = anchor;
            RodRack component = rack.gameObject.AddComponent<RodRack>();
            component.annex = annex;
            component.rod = rod;
            return rod;
        }

        private static void BuildSocket(Transform hall, AbsurdAnnex annex, Palette p, TMP_FontAsset font)
        {
            Transform socketRoot = Group(hall, "Key Socket", new Vector3(-4.6f, .9f, 14f));
            // Round 3 palette: the pack's slotted stone (stonebackground) says "something goes in here".
            Structure(socketRoot, "Socket Pedestal", new Vector3(0f, -.45f, 0f), new Vector3(1.2f, .9f, 1.2f), p.slot);
            Structure(socketRoot, "Socket Tray", new Vector3(0f, .01f, 0f), new Vector3(1.1f, .02f, 1.1f), p.plate);
            Box(socketRoot, "Key Silhouette 60cm", new Vector3(0f, .025f, 0f), new Vector3(.6f, .01f, .2f), p.silhouette, false);
            SizeSocket socket = socketRoot.gameObject.AddComponent<SizeSocket>();
            socket.annex = annex;
            socket.snapPoint = Group(socketRoot, "Snap Point", new Vector3(0f, .13f, 0f));
            socket.detectCenter = new Vector3(0f, .45f, 0f);
            socket.detectHalfExtents = new Vector3(.65f, .45f, .65f);
            Label3D(socketRoot, "Socket Sign", "钥匙插槽：仅限 60 厘米", new Vector3(0f, 1f, 0f),
                Quaternion.Euler(0f, -90f, 0f), 2f, Cyan, font, new Vector2(3f, .8f));
        }

        /// <summary>
        /// The project's own models as hall exhibits along the side walls, clear of the rack, socket, corridor door, pond,
        /// key ledge and the central sight line to the key: 5 m mobile suits and a tank, plus a 60 cm figure of the
        /// same RX-78 that forced perspective can blow up to statue size (a size-constancy joke). About 60k triangles.
        /// </summary>
        private static void BuildExhibits(Transform hall, AbsurdAnnex annex, Palette p, TMP_FontAsset font)
        {
            Transform exhibits = Group(hall, "Exhibits");
            Quaternion faceEast = Quaternion.Euler(0f, 90f, 0f), faceWest = Quaternion.Euler(0f, -90f, 0f);
            // TextMeshPro reads from its -Z side, so these turns make a sign readable from the east or west.
            Quaternion readFromEast = Quaternion.Euler(0f, -90f, 0f);

            // PROB06-2: the mobile suits are "deified": they float over glowing pedestals, turn by themselves, wear a
            // halo, and the rifle can blow them apart (they reform). 4.6 m tall so the float stays under the ceiling.
            if (Idol(exhibits, "RX-78-2 Statue", "rx78", "idol_rx78", new Vector3(-4.6f, 0f, 31.5f), faceEast, 4.6f, 12f,
                    annex) != null)
                Label3D(exhibits, "RX-78-2 Plaque", "RX-78-2（1:1 实物大）：禁止钓鱼", new Vector3(-3.3f, .9f, 31.5f),
                    readFromEast, 1.6f, Cyan, font, new Vector2(3.2f, .8f));
            // PROB10: nose-dived through the floor with its muzzle on the floor: walk up the barrel onto the turret
            // roof, from where the key ledge is in casting range.
            GameObject tank = Model(exhibits, "Challenger 2 Tank", "ENG_medium_tank_Challenger_2",
                new Vector3(-4.1f, -1.35f, 24.3f), Quaternion.Euler(30f, 160f, 8f), 2, 7.6f, false);
            if (tank != null)
            {
                ClimbableTank(exhibits, tank);
                Label3D(exhibits, "Tank Plaque", "炮管可以爬：站上炮塔去钓钥匙", new Vector3(-2f, 1.2f, 20.6f),
                    Quaternion.identity, 1.6f, Cyan, font, new Vector2(3f, .8f));
            }
            Idol(exhibits, "NT-1 Statue", "rx78nt1", "idol_nt1", new Vector3(4.6f, 0f, 15.5f), faceWest, 4.6f, -10f, annex);
            Idol(exhibits, "GM Cannon Statue", "rgc80", "idol_gm", new Vector3(4.3f, 0f, 31f), faceWest, 4.6f, 14f, annex);
            // PROB06-3: the loose parts drifting high above the hall can be fished down (or shot down); the AK-47,
            // once reeled in, is a working rifle.
            FloatingProp(exhibits, "Floating NT-1 Shield", "rx78nt1_shield", "nt1_shield", new Vector3(3.4f, 4.6f, 18.6f),
                Quaternion.Euler(20f, -60f, 15f), 1, 2.6f, 5f, 25f, annex, out _);
            // Round 4: every floating gun works once fished down, each with its own given sound: the three-barrel
            // gatling fires "laser", the Gundam's beam rifle "laserAssultRifle", the AK-47 "AK".
            FloatingGun(exhibits, annex, "Floating NT-1 Gatling", "rx78nt1_gatling", "nt1_gatling", new Vector3(-2.6f, 5f, 21.5f),
                Quaternion.Euler(0f, 30f, 70f), 1.6f, -6f, 18f, .7f, new Color(.45f, .9f, 1f), "laser");
            FloatingGun(exhibits, annex, "Floating NT-1 Beam Rifle", "rx78nt1_gun", "nt1_beam_rifle", new Vector3(1.8f, 5.2f, 30f),
                Quaternion.Euler(10f, 80f, 0f), 2.6f, 4f, 20f, .45f, new Color(1f, .55f, .9f), "laserAssultRifle");
            FloatingGun(exhibits, annex, "Floating AK-47", "SOV_AK47", "ak47", new Vector3(-1.4f, 4.3f, 14.2f),
                Quaternion.Euler(0f, 40f, 15f), 1.1f, 7f, 4f, 1f, new Color(1f, .86f, .4f), "AK");
            Label3D(exhibits, "AK Sign", "漂浮的 AK 可以钓下来用", new Vector3(-5.8f, 1.6f, 14.2f), readFromEast, 1.5f,
                Cyan, font, new Vector2(2.4f, .5f));
            BuildFigure(exhibits, annex, p, font);
        }

        /// <summary>A grabbable 60 cm RX-78 figure on a pedestal by the hall entrance (it only appears after the plate).</summary>
        private static void BuildFigure(Transform parent, AbsurdAnnex annex, Palette p, TMP_FontAsset font)
        {
            const float PedestalHeight = .9f;
            var spot = new Vector3(-3.6f, 0f, 10.2f);
            GameObject figure = Model(parent, "RX-78-2 Figure", "rx78", spot + Vector3.up * PedestalHeight,
                Quaternion.Euler(0f, 90f, 0f), 1, .6f, true);
            if (figure == null) return;
            Structure(parent, "Figure Pedestal", spot + Vector3.up * (PedestalHeight * .5f),
                new Vector3(.6f, PedestalHeight, .6f), p.metal);
            figure.AddComponent<Rigidbody>();
            AbsurdBody body = figure.AddComponent<AbsurdBody>();
            body.annex = annex;
            body.id = "gundam_figure";
            body.authoredMass = 1.5f;
            figure.AddComponent<ForcedPerspectiveGrab>();
            Label3D(parent, "Figure Sign", "1/144 模型：请勿放大", spot + new Vector3(0f, 2f, 0f),
                Quaternion.Euler(0f, -90f, 0f), 1.6f, Cyan, font, new Vector2(2.6f, .7f));
        }

        private static void BuildCorridors(Transform root, Palette p)
        {
            Transform corridors = Group(root, "Corridors");
            float height = AbsurdLayout.RoomWallHeight;
            Shell(corridors, AbsurdLayout.P1, height, p);
            Shell(corridors, AbsurdLayout.P2, height, p);
            Shell(corridors, AbsurdLayout.P3, height, p);
            WallX(corridors, "P1 South Wall", 15.5f, -18.6f, -6.1f, height, p.wall);
            WallZ(corridors, "West Wall", -18.5f, 15.4f, 28.6f, height, p.wall);
            WallX(corridors, "P1 North Wall West", 18f, -16f, -14f, height, p.wall);
            WallX(corridors, "P1 North Wall East", 18f, -8f, -6.1f, height, p.wall);
            WallZ(corridors, "P2 East Wall", -16f, 18f, 26f, height, p.wall);
            WallX(corridors, "P3 South Wall West", 26f, -16f, -14f, height, p.wall);
            WallX(corridors, "P3 North Wall", 28.5f, -18.6f, -7.9f, height, p.wall);
            WallZ(corridors, "P3 East Wall", -8f, 25.9f, 28.6f, height, p.wall);
        }

        private static ImpossibleRoom BuildRoom(Transform root, AbsurdAnnex annex, Palette p, TMP_FontAsset font)
        {
            Transform shell = Group(root, "Impossible Room");
            float height = AbsurdLayout.RoomWallHeight;
            Shell(shell, AbsurdLayout.Room, height, p);
            // The side walls stop at the inner faces of the swap walls (z 18 and 26 ± Wall/2). Running them through
            // the corners left their ends flush with the corridor walls, where they z-fought in 10 cm strips.
            WallZ(shell, "West Wall", -14f, 18f + Wall * .5f, 26f - Wall * .5f, height, p.wall);
            WallZ(shell, "East Wall", -8f, 18f + Wall * .5f, 26f - Wall * .5f, height, p.wall);

            Transform roomA = Group(shell, "Room A");
            WallX(roomA, "South Wall Door A", 18f, -14f, -8f, height, p.wall, -11f);
            WallX(roomA, "North Wall", 26f, -14f, -8f, height, p.wall);
            Panels(roomA, p.roomA);
            Label3D(roomA, "Duck Room Sign", "鸭子房间", new Vector3(-11f, 2.7f, 17.85f), Quaternion.identity, 2f, Cyan,
                font, new Vector2(2.5f, .6f));
            annex.ducks = BuildDucks(roomA, annex, p);
            BuildRailing(roomA, p);

            Transform roomB = Group(shell, "Room B");
            // The finale wall: same doorway as room A's, filled by a plug until the fuse tank blows it out.
            WallX(roomB, "South Wall Breach", 18f, -14f, -8f, height, p.wall, -11f);
            WallX(roomB, "North Wall Door B", 26f, -14f, -8f, height, p.wall, -11f);
            Panels(roomB, p.roomB);
            Label3D(roomB, "Quiz Room Sign", "测验室", new Vector3(-11f, 2.7f, 26.15f), Quaternion.Euler(0f, 180f, 0f), 2f,
                Cyan, font, new Vector2(2.5f, .6f));
            annex.probe = null;
            annex.finale = BuildFinale(roomB, annex, p, font);
            roomB.gameObject.SetActive(false);

            ImpossibleRoom room = shell.gameObject.AddComponent<ImpossibleRoom>();
            room.annex = annex;
            room.roomA = roomA.gameObject;
            room.roomB = roomB.gameObject;
            return room;
        }

        private static void Panels(Transform room, Material material)
        {
            Box(room, "Panel West", new Vector3(-13.87f, 1.4f, 22f), new Vector3(.05f, 2.4f, 7.4f), material, false);
            Box(room, "Panel East", new Vector3(-8.13f, 1.4f, 22f), new Vector3(.05f, 2.4f, 7.4f), material, false);
        }

        /// <summary>Five ducks with equal visual angle from the doorway eye point; only the farthest is the largest.</summary>
        private static DuckLineup BuildDucks(Transform roomA, AbsurdAnnex annex, Palette p)
        {
            Transform lineupRoot = Group(roomA, "Duck Lineup");
            DuckLineup lineup = lineupRoot.gameObject.AddComponent<DuckLineup>();
            lineup.annex = annex;
            float[] distances = { 2f, 3f, 4.2f, 5.6f, 7f };
            float[] bearings = { -20f, 12f, -6f, 18f, 3f };
            const float NearHeight = .3f;
            Vector3 eye = AbsurdLayout.DuckEye;
            float ratio = NearHeight / EyeDistance(distances[0], NearHeight, eye.y);
            var ducks = new DuckTarget[distances.Length];
            for (int i = 0; i < distances.Length; i++)
            {
                float height = NearHeight;
                for (int iteration = 0; iteration < 12; iteration++)
                    height = ratio * EyeDistance(distances[i], height, eye.y);
                float bearing = bearings[i] * Mathf.Deg2Rad;
                var position = new Vector3(eye.x + Mathf.Sin(bearing) * distances[i], 0f,
                    eye.z + Mathf.Cos(bearing) * distances[i]);
                DuckTarget duck = Duck(lineupRoot, i, position, height, p);
                duck.lineup = lineup;
                duck.correct = i == distances.Length - 1;
                duck.distanceFromEye = distances[i];
                duck.sizeRatio = height / NearHeight;
                duck.visualAngle = ForcedPerspectiveMath.VisualAngleDeg(height, EyeDistance(distances[i], height, eye.y));
                ducks[i] = duck;
            }
            lineup.ducks = ducks;
            return lineup;
        }

        private static float EyeDistance(float horizontal, float height, float eyeHeight)
        {
            float vertical = eyeHeight - height * .5f;
            return Mathf.Sqrt(horizontal * horizontal + vertical * vertical);
        }

        private static DuckTarget Duck(Transform parent, int index, Vector3 position, float height, Palette p)
        {
            Transform duck = Group(parent, "Duck " + (index + 1), position);
            Vector3 toEye = AbsurdLayout.DuckEye - position;
            toEye.y = 0f;
            duck.localRotation = Quaternion.LookRotation(toEye.normalized);
            duck.localScale = Vector3.one * height;
            BoxCollider collider = duck.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, .5f, .02f);
            collider.size = new Vector3(.66f, 1f, 1.12f);
            Box(duck, "Body", new Vector3(0f, .28f, 0f), new Vector3(.62f, .5f, .9f), p.duck, false);
            Box(duck, "Head", new Vector3(0f, .78f, .26f), new Vector3(.38f, .38f, .38f), p.duck, false);
            Box(duck, "Beak", new Vector3(0f, .74f, .5f), new Vector3(.24f, .1f, .2f), p.beak, false);
            Box(duck, "Eye L", new Vector3(-.12f, .84f, .45f), new Vector3(.06f, .06f, .04f), p.eye, false);
            Box(duck, "Eye R", new Vector3(.12f, .84f, .45f), new Vector3(.06f, .06f, .04f), p.eye, false);
            Box(duck, "Tail", new Vector3(0f, .5f, -.47f), new Vector3(.22f, .2f, .12f), p.duck, false);
            DuckTarget target = duck.gameObject.AddComponent<DuckTarget>();
            target.id = "duck_" + (index + 1);
            return target;
        }

        private static void BuildRailing(Transform roomA, Palette p)
        {
            Transform railing = Group(roomA, "Viewing Rail");
            // The bar is 1 cm deeper than the posts so their faces never meet where it caps them (no z-fighting).
            Box(railing, "Rail Bar", new Vector3(-11f, .95f, 19.2f), new Vector3(5.8f, .05f, .06f), p.metal, false);
            foreach (float x in new[] { -13.6f, -11f, -8.4f })
                Box(railing, "Rail Post", new Vector3(x, .475f, 19.2f), new Vector3(.05f, .95f, .05f), p.metal, false);
            // Blocks walking but sits on Ignore Raycast, so clicks and casts reach the ducks behind it.
            Transform blocker = Group(railing, "Rail Blocker", new Vector3(-11f, .6f, 19.2f));
            blocker.gameObject.layer = IgnoreRaycastLayer;
            blocker.gameObject.AddComponent<BoxCollider>().size = new Vector3(6f, 1.2f, .2f);
        }

        private static ProbeQuestion BuildProbe(Transform roomB, AbsurdAnnex annex, Palette p, TMP_FontAsset font)
        {
            Transform station = Group(roomB, "Probe Station", new Vector3(-11f, 0f, 20.4f));
            ProbeQuestion probe = station.gameObject.AddComponent<ProbeQuestion>();
            probe.annex = annex;
            Transform panel = Group(station, "Probe Panel");
            Quaternion facing = Quaternion.Euler(0f, 180f, 0f);
            probe.question = Label3D(panel, "Question", ProbeQuestion.QuestionKey, new Vector3(0f, 1.75f, 0f), facing, 1.5f,
                Paper, font, new Vector2(3.6f, .9f));
            probe.yesLabel = ProbeChoice(panel, probe, true, new Vector3(.6f, 1.05f, 0f), p, font);
            probe.noLabel = ProbeChoice(panel, probe, false, new Vector3(-.6f, 1.05f, 0f), p, font);
            probe.panel = panel.gameObject;
            panel.gameObject.SetActive(false);
            return probe;
        }

        private static TMP_Text ProbeChoice(Transform panel, ProbeQuestion probe, bool yes, Vector3 position, Palette p,
            TMP_FontAsset font)
        {
            GameObject button = Box(panel, yes ? "Yes Button" : "No Button", position, new Vector3(.8f, .4f, .12f),
                p.button, true);
            ProbeButton component = button.AddComponent<ProbeButton>();
            component.probe = probe;
            component.sameLocation = yes;
            return Label3D(panel, yes ? "Yes Label" : "No Label", yes ? ProbeQuestion.YesKey : ProbeQuestion.NoKey,
                position + new Vector3(0f, 0f, .07f), Quaternion.Euler(0f, 180f, 0f), 2.2f, Paper, font, new Vector2(.8f, .4f));
        }

        private static NovaAbsurdTutor BuildTutor(Transform root, AbsurdAnnex annex, DepthLabApp app, TMP_FontAsset font)
        {
            Transform guide = Group(root, "Absurd Nova Guide", AbsurdLayout.Spawn + new Vector3(1.1f, 1.3f, 1.3f));
            Vector3 toSpawn = AbsurdLayout.Spawn - guide.localPosition;
            toSpawn.y = 0f;
            guide.localRotation = Quaternion.LookRotation(-toSpawn.normalized);
            NovaAbsurdTutor tutor = guide.gameObject.AddComponent<NovaAbsurdTutor>();
            tutor.annex = annex;
            Transform model = Group(guide, "Robot", new Vector3(0f, -.5f, 0f));
            model.localScale = Vector3.one * .5f;
            DepthLabNova nova = DepthLabNovaBuilder.BuildGuideModel(model, font);
            tutor.nova = nova;
            BuildSpeech(tutor, guide, font);
            nova.dialogueCanvas = tutor.speechCanvas;
            nova.subtitle = tutor.speechText;
            nova.subtitlePanel = tutor.speechText.transform.parent.gameObject;
            nova.talkButton = (DepthLabButton)tutor.talkButton;
            nova.hintButton = (DepthLabButton)tutor.hintButton;
            nova.app = app;
            nova.settings = app.settings;
            nova.enabled = true;
            tutor.speechCanvas.worldCamera = app.headCamera;
            if (!nova.ValidateExternalConfiguration(out string error))
                throw new InvalidOperationException("Annex Nova: " + error);
            EditorUtility.SetDirty(nova);
            return tutor;
        }

        private static void BuildSpeech(NovaAbsurdTutor tutor, Transform guide, TMP_FontAsset font)
        {
            RectTransform rect = Rect(guide, "SpeechCanvas", Vector2.zero, new Vector2(620, 360));
            rect.localPosition = new Vector3(0, .86f, -.06f);
            rect.localScale = Vector3.one * .0016f;
            tutor.speechCanvas = WorldCanvas(rect, 25);
            RectTransform panel = Rect(rect, "SpeechPanel", Vector2.zero, new Vector2(620, 360));
            Glass(panel, Cyan);
            UiText(panel, "Identity", "诺娃 · 附馆讲解员", new Vector2(0, 145), new Vector2(564, 36), 25, Cyan, font);
            tutor.speechText = UiText(panel, "Speech", string.Empty, new Vector2(0, 28), new Vector2(564, 188), 27, Paper, font);
            tutor.speechText.alignment = TextAlignmentOptions.TopLeft;
            tutor.speechText.overflowMode = TextOverflowModes.Page;
            tutor.speechText.pageToDisplay = 1;
            UiText(panel, "ReadingNote", "长提示自动翻页", new Vector2(0, -89), new Vector2(564, 28), 20, Muted, font);
            tutor.talkButton = UiButton(panel, "TalkButton", "再说一遍", new Vector2(-146, -137), new Vector2(274, 58), font,
                tutor.Talk, Cyan);
            tutor.hintButton = UiButton(panel, "HintButton", "提示", new Vector2(146, -137), new Vector2(274, 58), font,
                tutor.Hint, Amber);
        }

        /// <summary>
        /// The annex console behind the hub's central platform, in the 90s console style (FinalRoundAssets.Style):
        /// bevelled bars and a framed panel cut from the pack's widgets.png, phosphor and amber text, lamps, UI clicks
        /// from the given sounds. A metal stand under it makes it a physical console, not a floating sheet.
        /// </summary>
        private static AbsurdPortal BuildPortal(DepthLabApp app, AbsurdAnnex annex, TMP_FontAsset font)
        {
            var portalObject = new GameObject(PortalName);
            Undo.RegisterCreatedObjectUndo(portalObject, "Build annex portal");
            Transform portal = portalObject.transform;
            portal.SetParent(app.menuSpace.transform, false);
            var away = new Vector3(PortalPosition.x, 0f, PortalPosition.z);
            portal.SetPositionAndRotation(PortalPosition, Quaternion.LookRotation(away.normalized));
            AbsurdPortal component = portalObject.AddComponent<AbsurdPortal>();
            component.annex = annex;

            // Stand: top at 0.85 m, just under the panel; matte metal block from the pixel pass. Its foot goes down to
            // the hub floor's real top (about -0.3 m off the platform), not y = 0 (PROB08: it floated).
            Transform hubFloor = app.menuSpace.transform.Find("Floor");
            float floorTop = hubFloor != null && hubFloor.GetComponent<Renderer>() != null
                ? hubFloor.GetComponent<Renderer>().bounds.max.y : 0f;
            const float StandTop = .85f;
            float standHeight = StandTop - floorTop;
            Box(portal, "Console Stand", new Vector3(0f, (StandTop + floorTop) * .5f - PortalPosition.y, .12f),
                new Vector3(1.1f, standHeight, .3f), MaterialAsset("Absurd Console Titanium", "Universal Render Pipeline/Lit"),
                true);

            RectTransform rect = Rect(portal, "PortalCanvas", Vector2.zero, new Vector2(760, 720));
            // 1.5 x 1.4 m at 3.35 m from the spawn: about 25° wide, body text about 1° tall.
            rect.localScale = Vector3.one * .002f;
            component.canvas = WorldCanvas(rect, 22);
            component.canvas.worldCamera = app.headCamera;
            RectTransform panel = Rect(rect, "PortalPanel", Vector2.zero, new Vector2(760, 720));
            RetroPanel(panel, "ANNEX LINK 07", font);
            component.title = UiText(panel, "Title", AbsurdPortal.TitleKey, new Vector2(0, 250), new Vector2(700, 56), 40,
                FinalRoundAssets.Style.Amber, font);
            component.status = UiText(panel, "Status", AbsurdPortal.LockedKey, new Vector2(0, 198), new Vector2(700, 40), 26,
                FinalRoundAssets.Style.Body, font);
            component.enterButton = RetroButton(panel, "EnterButton", AbsurdPortal.EnterKey, new Vector2(0, 130),
                new Vector2(440, 66), font, component.Enter, FinalRoundAssets.Style.Phosphor);
            component.enterLabel = Label(component.enterButton);
            RetroButton(panel, "ParticipantDown", "-", new Vector2(-250, 52), new Vector2(92, 60), font,
                component.ParticipantDown, FinalRoundAssets.Style.Amber);
            component.participantLabel = UiText(panel, "Participant", "受试者 P01", new Vector2(0, 52),
                new Vector2(360, 50), 28, FinalRoundAssets.Style.Body, font);
            RetroButton(panel, "ParticipantUp", "+", new Vector2(250, 52), new Vector2(92, 60), font,
                component.ParticipantUp, FinalRoundAssets.Style.Amber);
            component.textureLabel = Label(RetroButton(panel, "TextureToggle", AbsurdPortal.TextureOnKey, new Vector2(0, -24),
                new Vector2(440, 60), font, component.ToggleTexture, FinalRoundAssets.Style.Phosphor));
            component.toneLabel = Label(RetroButton(panel, "ToneToggle", AbsurdPortal.ToneAbsurdKey, new Vector2(0, -94),
                new Vector2(440, 60), font, component.ToggleTone, FinalRoundAssets.Style.Phosphor));
            component.unlockLabel = Label(RetroButton(panel, "UnlockToggle", AbsurdPortal.UnlockOffKey, new Vector2(0, -164),
                new Vector2(440, 60), font, component.ToggleUnlock, FinalRoundAssets.Style.Amber));
            UiText(panel, "DataNote", "每次进入生成一个 CSV 行为数据文件", new Vector2(0, -224), new Vector2(700, 34), 20,
                FinalRoundAssets.Style.Disabled, font);
            UiText(panel, "ControlsNote", "桌面：左键抓取或抛竿，滚轮或空格收线，F 放下；Quest：扳机、转腕或 A/X、B/Y",
                new Vector2(0, -276), new Vector2(700, 64), 20, FinalRoundAssets.Style.Disabled, font);
            return component;
        }

        /// <summary>Frame, dark face, CRT header with a code and a status lamp: the shared look of every console.</summary>
        private static UnityEngine.UI.Image RetroPanel(RectTransform panel, string code, TMP_FontAsset font)
        {
            Vector2 size = panel.sizeDelta;
            UnityEngine.UI.Image frame = Add<UnityEngine.UI.Image>(panel);
            frame.sprite = kit.frame;
            frame.type = UnityEngine.UI.Image.Type.Sliced;
            frame.color = Color.white;
            frame.raycastTarget = false;
            UnityEngine.UI.Image face = Add<UnityEngine.UI.Image>(Rect(panel, "Face", Vector2.zero, size - new Vector2(36, 36)));
            face.sprite = kit.barDark;
            face.type = UnityEngine.UI.Image.Type.Sliced;
            face.color = new Color(1f, 1f, 1f, .97f);
            face.raycastTarget = false;
            UnityEngine.UI.Image header = Add<UnityEngine.UI.Image>(
                Rect(panel, "Header", new Vector2(0, size.y * .5f - 58), new Vector2(size.x - 56, 64)));
            header.sprite = kit.crt;
            header.type = UnityEngine.UI.Image.Type.Sliced;
            header.raycastTarget = false;
            TMP_Text codeText = RetroText(header.transform, "Code", code, new Vector2(-40, 0), new Vector2(size.x - 160, 56),
                FinalRoundAssets.Style.HeaderSize, FinalRoundAssets.Style.Phosphor, font);
            codeText.alignment = TextAlignmentOptions.MidlineLeft;
            UnityEngine.UI.Image lamp = Add<UnityEngine.UI.Image>(
                Rect(header.transform, "Lamp", new Vector2((size.x - 56) * .5f - 40, 0), new Vector2(44, 44)));
            lamp.sprite = kit.lampGray;
            lamp.preserveAspect = true;
            lamp.raycastTarget = false;
            return lamp;
        }

        /// <summary>Header/button text in the pack's bitmap font (falls back to the project font for CJK and Hangul).</summary>
        private static TMP_Text RetroText(Transform parent, string name, string value, Vector2 position, Vector2 size,
            float fontSize, Color tint, TMP_FontAsset font)
        {
            TMP_Text text = UiText(parent, name, value, position, size, fontSize, tint, kit.pixelFont != null ? kit.pixelFont : font);
            text.characterSpacing = kit.pixelFont != null ? 2f : 0f;
            return text;
        }

        private static DepthLabButton RetroButton(Transform parent, string name, string label, Vector2 position, Vector2 size,
            TMP_FontAsset font, UnityAction callback, Color textColor)
        {
            DepthLabButton button = UiButton(parent, name, label, position, size, font, callback, textColor);
            var face = (UnityEngine.UI.Image)button.targetGraphic;
            face.sprite = kit.barNormal;
            face.type = UnityEngine.UI.Image.Type.Sliced;
            face.color = Color.white;
            if (button.halo != null) button.halo.gameObject.SetActive(false);
            button.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
            button.spriteState = new UnityEngine.UI.SpriteState
            {
                highlightedSprite = kit.barHover, selectedSprite = kit.barHover, pressedSprite = kit.barHover,
                disabledSprite = kit.barDark
            };
            TMP_Text text = Label(button);
            if (kit.pixelFont != null)
            {
                text.font = kit.pixelFont;
                text.fontSharedMaterial = kit.pixelFont.material;
                text.characterSpacing = 2f;
            }
            text.color = textColor;
            text.fontSize = FinalRoundAssets.Style.ButtonSize;
            return button;
        }

        // ---------------------------------------------------------------- T3: wall terminals instead of a follower

        private static AbsurdSignage BuildSignage(Transform root, AbsurdAnnex annex, TMP_FontAsset font)
        {
            AbsurdSignage signage = Group(root, "Wall Terminals").gameObject.AddComponent<AbsurdSignage>();
            signage.annex = annex;
            Vector3 spawnEye = AbsurdLayout.Spawn + Vector3.up * 1.6f;
            Transform roomA = root.Find("Impossible Room/Room A"), roomB = root.Find("Impossible Room/Room B");
            Transform corridors = root.Find("Corridors"), lobby = root.Find("Lobby"), hall = root.Find("Hall");
            signage.boards = new[]
            {
                Terminal(lobby, "Terminal A-01", annex, font, AbsurdZone.Lobby, false, new Vector3(-3.3f, 1.55f, .2f),
                    Facing(new Vector3(-3.3f, 1.55f, .2f), spawnEye), true),
                Terminal(hall, "Terminal A-02", annex, font, AbsurdZone.Hall, false, new Vector3(-2.1f, 1.55f, 12.6f),
                    Facing(new Vector3(-2.1f, 1.55f, 12.6f), new Vector3(0f, 1.6f, 7.5f)), true),
                Terminal(corridors, "Terminal A-03", annex, font, AbsurdZone.P1, false, new Vector3(-9.4f, 1.6f, 15.64f),
                    Quaternion.Euler(0f, 180f, 0f), false),
                Terminal(roomA, "Terminal A-04", annex, font, AbsurdZone.Room, false, new Vector3(-8.2f, 1.6f, 20.2f),
                    Quaternion.Euler(0f, 90f, 0f), false),
                Terminal(corridors, "Terminal A-05", annex, font, AbsurdZone.P2, false, new Vector3(-18.36f, 1.6f, 22f),
                    Quaternion.Euler(0f, -90f, 0f), false),
                Terminal(roomB, "Terminal A-06", annex, font, AbsurdZone.Room, true, new Vector3(-13.8f, 1.6f, 23.2f),
                    Quaternion.Euler(0f, -90f, 0f), false)
            };
            return signage;
        }

        /// <summary>Rotation for a canvas at <paramref name="at"/> that is read from <paramref name="viewer"/>.</summary>
        private static Quaternion Facing(Vector3 at, Vector3 viewer)
        {
            Vector3 away = at - viewer;
            away.y = 0f;
            return Quaternion.LookRotation(away.normalized);
        }

        /// <summary>
        /// A 1.6 x 1.0 m terminal: wall-mounted, or on a post when free-standing. Canvas faces -Z of
        /// <paramref name="rotation"/>'s reader; the hint button calls the stage's hint.
        /// </summary>
        private static AbsurdSignBoard Terminal(Transform parent, string name, AbsurdAnnex annex, TMP_FontAsset font,
            AbsurdZone zone, bool roomB, Vector3 position, Quaternion rotation, bool standing)
        {
            Transform node = Group(parent, name, position);
            node.localRotation = rotation;
            Material metal = MaterialAsset("Absurd Console Titanium", "Universal Render Pipeline/Lit");
            // Backing plate 4 cm deep, its front face 1 cm behind the canvas.
            // Round 3 palette: the casing is the pack's command block (gears and lamps), with a note-block speaker.
            Box(node, "Backing", new Vector3(0f, 0f, .03f), new Vector3(1.68f, 1.08f, .04f), palette.housing, standing);
            Box(node, "Speaker Grille", new Vector3(0f, -.62f, .035f), new Vector3(.5f, .14f, .05f), palette.speaker, false);
            // PROB06-1 / round 3: a free-standing terminal hangs from a ceiling arm that turns it toward the player.
            if (standing)
            {
                float ceiling = zone == AbsurdZone.Lobby ? AbsurdLayout.LobbyWallHeight
                    : zone == AbsurdZone.Hall ? AbsurdLayout.HallWallHeight : AbsurdLayout.RoomWallHeight;
                Transform pivot = RobotArm(node, ceiling - position.y, metal, out Renderer ring);
                AbsurdArmTracker tracker = node.gameObject.AddComponent<AbsurdArmTracker>();
                tracker.annex = annex;
                tracker.pivot = pivot;
                tracker.statusRing = ring;
            }
            RectTransform rect = Rect(node, "TerminalCanvas", Vector2.zero, new Vector2(800, 500));
            rect.localScale = Vector3.one * .002f;
            Canvas canvas = WorldCanvas(rect, 21);
            canvas.worldCamera = annex.app != null ? annex.app.headCamera : null;
            RectTransform panel = Rect(rect, "Panel", Vector2.zero, new Vector2(800, 500));
            UnityEngine.UI.Image lamp = RetroPanel(panel, name.Replace("Terminal", "TERMINAL"), font);
            TMP_Text message = UiText(panel, "Message", string.Empty, new Vector2(0, -12), new Vector2(730, 300),
                FinalRoundAssets.Style.BodySize, FinalRoundAssets.Style.Body, font);
            message.alignment = TextAlignmentOptions.TopLeft;
            message.enableAutoSizing = true;
            message.fontSizeMin = 18f;
            message.fontSizeMax = FinalRoundAssets.Style.BodySize;
            RetroButton(panel, "HintButton", "提示", new Vector2(250, -200), new Vector2(220, 60), font, annex.RequestHint,
                FinalRoundAssets.Style.Amber);
            AbsurdSignBoard board = node.gameObject.AddComponent<AbsurdSignBoard>();
            board.zone = zone;
            board.roomB = roomB;
            board.message = message;
            board.lamp = lamp;
            board.lampIdle = kit.lampGray;
            board.lampActive = kit.lampGreen;
            board.lampAlert = kit.lampRed;
            return board;
        }

        // ---------------------------------------------------------------- T6 / T4 set dressing

        private static void BuildOddities(Transform root, AbsurdAnnex annex, Palette p)
        {
            Transform hall = root.Find("Hall");
            // High in the north wall above the key ledge, out of reach and clear of the line to the key.
            Model(hall, "Wall-Stuck Challenger", "ENG_medium_tank_Challenger_2_desert", new Vector3(-3.6f, 4.7f, 39.3f),
                Quaternion.Euler(-18f, 0f, 22f), 2, 6.2f, false, true);
        }

        /// <summary>An invisible upright box that keeps the player off a slanted hull (no climbing, no snagging).</summary>
        private static void Blocker(Transform parent, string name, Vector3 center, Vector3 size)
        {
            Transform node = Group(parent, name, center);
            node.gameObject.AddComponent<BoxCollider>().size = size;
            GameObjectUtility.SetStaticEditorFlags(node.gameObject, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Redstone lamp block over a door: dark while shut, lit green once the door opens (stage cleared).</summary>
        private static AbsurdDoorLamp DoorLamp(Transform parent, string name, Vector3 position, AbsurdDoor door)
        {
            GameObject block = Box(parent, name, position, Vector3.one * .3f, kit.lampOff, false);
            Transform glowNode = Group(block.transform.parent, name + " Glow", position);
            Light glow = glowNode.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 3.5f;
            glow.intensity = 1.6f;
            glow.color = new Color(.45f, 1f, .4f);
            glow.shadows = LightShadows.None;
            glow.enabled = false;
            AbsurdDoorLamp lamp = block.AddComponent<AbsurdDoorLamp>();
            lamp.door = door;
            lamp.lamp = block.GetComponent<MeshRenderer>();
            lamp.offMaterial = kit.lampOff;
            lamp.onMaterial = kit.lampOn;
            lamp.glow = glow;
            return lamp;
        }

        /// <summary>
        /// A small tank that the rod can hook. Reeled into the hand it throbs for half a second and explodes; shot, it
        /// explodes at once. Round 4: no powder keg on it any more, it is one odd thing among many.
        /// </summary>
        private static AbsurdExplosive FuseTank(Transform parent, AbsurdAnnex annex, string name, string id, Vector3 position,
            Quaternion rotation, float length, float respawn, bool finale)
        {
            Transform node = Group(parent, name, position);
            node.localRotation = rotation;
            GameObject model = Model(node, name + " Model", "ENG_IFV_FV_101_Scorpion", Vector3.zero, Quaternion.identity, 2,
                length, false);
            if (model == null)
            {
                UnityEngine.Object.DestroyImmediate(node.gameObject);
                return null;
            }
            Bounds bounds = model.GetComponent<MeshFilter>().sharedMesh.bounds;
            float scale = model.transform.localScale.x;
            BoxCollider collider = node.gameObject.AddComponent<BoxCollider>();
            collider.center = model.transform.localPosition + bounds.center * scale;
            collider.size = bounds.size * scale;
            node.gameObject.AddComponent<Rigidbody>();
            AbsurdBody body = node.gameObject.AddComponent<AbsurdBody>();
            body.annex = annex;
            body.id = id;
            body.authoredMass = 30f;
            body.grabBeforeCatch = false;
            node.gameObject.AddComponent<ForcedPerspectiveGrab>();
            AbsurdExplosive explosive = node.gameObject.AddComponent<AbsurdExplosive>();
            explosive.annex = annex;
            explosive.finale = finale;
            explosive.respawnSeconds = respawn;
            explosive.fuseSeconds = .5f;
            Transform effects = annex.transform;
            explosive.blast = Particles(effects, name + " Blast", 14, .55f, new Vector2(1.5f, 3.5f), new Vector2(.45f, 1f),
                new Color(1f, .78f, .38f), .6f, 8, false);
            explosive.smoke = Particles(effects, name + " Smoke", 12, 1.6f, new Vector2(.4f, 1.2f), new Vector2(.8f, 1.6f),
                new Color(.33f, .31f, .28f, .85f), .8f, 8, false);
            Light flash = Group(effects, name + " Flash").gameObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 8f;
            flash.color = new Color(1f, .7f, .35f);
            flash.intensity = 0f;
            flash.shadows = LightShadows.None;
            flash.enabled = false;
            explosive.flash = flash;
            return explosive;
        }

        /// <summary>
        /// The AK-12 on its own stand beside the rod rack: take it, fire it, drop it (T4). Round 4: the first gun fires
        /// the given "Machinegun02"; the T24 on a second stand beside it fires "machinegun".
        /// </summary>
        private static void BuildRifle(Transform hall, AbsurdAnnex annex, Palette p, TMP_FontAsset font)
        {
            annex.rifle = StandGun(hall, annex, p, font, "Rifle Stand", new Vector3(4.95f, 0f, 9.4f), "Assault Rifle", "AK-12",
                "AK12", .94f, "rifle", "Machinegun02", true);
            StandGun(hall, annex, p, font, "T24 Stand", new Vector3(4.95f, 0f, 10.75f), "T24 Rifle", "T24", "T24_weapon", 1.1f,
                "t24", "machinegun", false);
        }

        private static AbsurdRifle StandGun(Transform hall, AbsurdAnnex annex, Palette p, TMP_FontAsset font, string name,
            Vector3 position, string rootName, string modelName, string source, float metres, string id, string sound,
            bool sign)
        {
            // Its plaque must not share the rod rack plaque's plane where they overlap (they z-fought at x 4.55).
            Transform stand = Group(hall, name, position);
            Box(stand, "Stand Table", new Vector3(0f, .45f, 0f), new Vector3(1f, .9f, .6f), p.rack, true);
            if (sign)
                Label3D(stand, "Rifle Sign", "突击步枪：点击装备", new Vector3(0f, 1.5f, 0f), Quaternion.identity, 1.7f, Cyan,
                    font, new Vector2(1.9f, .5f));
            // Lies on its side on the table; held, the same root points the barrel along the ray.
            Transform mount = Group(stand, "Rifle Mount", new Vector3(0f, .945f, 0f));
            mount.localRotation = Quaternion.Euler(0f, 90f, 90f);
            Transform rifleRoot = Group(mount, rootName);
            GameObject model = Model(rifleRoot, modelName, source, Vector3.zero, Quaternion.identity, 2, metres, false, true);
            if (model == null) return null;
            Bounds bounds = model.GetComponent<MeshFilter>().sharedMesh.bounds;
            float scale = model.transform.localScale.x;
            Vector3 centre = model.transform.localPosition + bounds.center * scale;
            BoxCollider collider = rifleRoot.gameObject.AddComponent<BoxCollider>();
            collider.center = centre;
            collider.size = bounds.size * scale;
            Rigidbody body = rifleRoot.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.mass = 3.5f;
            Transform muzzle = Group(rifleRoot, "Muzzle",
                new Vector3(centre.x, centre.y + bounds.extents.y * scale * .35f, centre.z + bounds.extents.z * scale));
            AbsurdRifle rifle = rifleRoot.gameObject.AddComponent<AbsurdRifle>();
            rifle.annex = annex;
            rifle.id = id;
            rifle.model = model.transform;
            rifle.muzzle = muzzle;
            rifle.stand = mount;
            rifle.shotClips = kit.Clips(sound);
            string prefix = id == "rifle" ? "" : rootName + " ";
            rifle.muzzleFlash = Particles(annex.transform, prefix + "Muzzle Flash", 3, .06f, new Vector2(0f, .4f),
                new Vector2(.08f, .14f), new Color(1f, .86f, .4f), .02f, 3, false);
            rifle.impact = Particles(annex.transform, prefix + "Bullet Impact", 6, .35f, new Vector2(.5f, 1.5f),
                new Vector2(.08f, .16f), new Color(.75f, .72f, .65f), .05f, 8, true);
            return rifle;
        }

        // ---------------------------------------------------------------- T5 finale

        private static AbsurdFinale BuildFinale(Transform roomB, AbsurdAnnex annex, Palette p, TMP_FontAsset font)
        {
            AbsurdFinale finale = Group(roomB, "Finale").gameObject.AddComponent<AbsurdFinale>();
            finale.annex = annex;
            float doorTop = AbsurdLayout.DoorHeight;
            // Cracked stone bricks among the whole ones: the part of the wall that can be blown (round 3 palette).
            GameObject plug = Box(roomB, "Breach Plug", new Vector3(-11f, doorTop * .5f, 18f),
                new Vector3(AbsurdLayout.DoorWidth, doorTop, Wall), p.cracked, true);
            finale.breachPlug = plug;
            // The exit blocker: a 3.4 m tank reversed into the wall, its nose a hand's width into the corridor.
            Transform jam = Group(roomB, "Jammed Tank", new Vector3(-11f, 0f, 19.55f));
            if (Model(jam, "Jammed Tank Model", "ENG_medium_tank_Challenger_2_desert", Vector3.zero,
                    Quaternion.Euler(-16f, 180f, 9f), 2, 3.4f, false) != null)
            {
                Transform blocker = Group(jam, "Jam Blocker", new Vector3(0f, 1f, 0f));
                blocker.gameObject.AddComponent<BoxCollider>().size = new Vector3(2.4f, 2f, 3.2f);
            }
            finale.jammedTank = jam;
            // Round 4: shooting the jammed tank (the obvious obstacle) also blows the exit open.
            jam.gameObject.AddComponent<AbsurdFinaleJam>().finale = finale;
            Label3D(roomB, "Exit Sign", "紧急出口（需爆破）", new Vector3(-11f, 2.72f, 18.13f), Quaternion.Euler(0f, 180f, 0f),
                1.5f, Cyan, font, new Vector2(2f, .4f));
            finale.lamp = DoorLamp(roomB, "Breach Lamp", new Vector3(-9.6f, 2.72f, 18.16f), null);
            BuildPond(roomB, "Finale Pool", new Vector3(-11f, 0f, 23.2f), .95f, .5f, 19, false);
            finale.fuseTank = FuseTank(roomB, annex, "Fuse Tank", "finale_tank", new Vector3(-11f, .02f, 23.2f),
                Quaternion.Euler(0f, 25f, 0f), 1.2f, 0f, true);
            finale.dust = Particles(roomB, "Breach Dust", 20, 2f, new Vector2(.3f, 1f), new Vector2(.8f, 1.8f),
                new Color(.55f, .5f, .45f, .8f), 1f, 8, false);
            finale.dust.transform.localPosition = new Vector3(-11f, 1.2f, 18.3f);
            // A second rack, so the rod left in the hall can be summoned here.
            Transform rack = Group(roomB, "Rod Rack B", new Vector3(-8.9f, 0f, 24.5f));
            Box(rack, "Rack Table", new Vector3(0f, .5f, 0f), new Vector3(.7f, 1f, 1.2f), p.rack, true);
            Label3D(rack, "Rack Sign", "钓竿架：点击装备", new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, 90f, 0f), 1.6f, Cyan,
                font, new Vector2(2.2f, .55f));
            RodRack component = rack.gameObject.AddComponent<RodRack>();
            component.annex = annex;
            component.rod = annex.rod;
            // PROB19: the rod itself is moved onto this rack when the finale starts (AbsurdAnnex.finaleRodRack).
            Transform anchor = Group(rack, "Rod Anchor", new Vector3(0f, 1.06f, .5f));
            anchor.localRotation = Quaternion.Euler(0f, 180f, 0f);
            annex.finaleRodRack = anchor;
            return finale;
        }

        /// <summary>
        /// Burst particles on the pack's particle sheet (16 x 16 cells; row 0 holds eight smoke puffs). Unlit, no
        /// shadows, world space, bounded counts (Quest budget).
        /// </summary>
        private static ParticleSystem Particles(Transform parent, string name, int count, float lifetime, Vector2 speed,
            Vector2 size, Color color, float spread, int frames, bool gravity, int row = 0)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            ParticleSystem system = node.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .7f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = color;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count * 2;
            main.gravityModifier = gravity ? .4f : -.05f;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(.01f, spread);
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.8f, .4f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystem.SizeOverLifetimeModule grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .6f, 1f, 1.4f));
            ParticleSystem.TextureSheetAnimationModule sheet = system.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 16;
            sheet.numTilesY = 16;
            sheet.animation = ParticleSystemAnimationType.SingleRow;
            sheet.rowMode = ParticleSystemAnimationRowMode.Custom;
            sheet.rowIndex = row;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, frames / 16f));
            ParticleSystemRenderer renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = kit.particles;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static Transform Group(Transform parent, string name, Vector3 localPosition = default)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = localPosition;
            return node;
        }

        private static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material material,
            bool collider)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = center;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!collider) UnityEngine.Object.DestroyImmediate(box.GetComponent<BoxCollider>());
            return box;
        }

        /// <summary>Immovable architecture: collider on, batching-static for fewer Quest draw calls.</summary>
        private static void Structure(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            GameObject box = Box(parent, name, center, size, material, true);
            GameObjectUtility.SetStaticEditorFlags(box, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Floor (named "Floor" so DepthLabPlayerSafety treats it as safe ground) and ceiling of a zone.</summary>
        private static void Shell(Transform parent, Rect rect, float height, Palette p)
        {
            Structure(parent, "Floor", new Vector3(rect.center.x, -.5f, rect.center.y), new Vector3(rect.width, 1f, rect.height), p.floor);
            Structure(parent, "Ceiling", new Vector3(rect.center.x, height + .1f, rect.center.y),
                new Vector3(rect.width, .2f, rect.height), p.ceiling);
        }

        private static void WallX(Transform parent, string name, float z, float x0, float x1, float height,
            Material material, float door = float.NaN)
        {
            if (float.IsNaN(door))
            {
                Structure(parent, name, new Vector3((x0 + x1) * .5f, height * .5f, z), new Vector3(x1 - x0, height, Wall), material);
                return;
            }
            float a = door - AbsurdLayout.DoorWidth * .5f, b = door + AbsurdLayout.DoorWidth * .5f;
            if (a - x0 > .01f)
                Structure(parent, name + " Left", new Vector3((x0 + a) * .5f, height * .5f, z), new Vector3(a - x0, height, Wall), material);
            if (x1 - b > .01f)
                Structure(parent, name + " Right", new Vector3((b + x1) * .5f, height * .5f, z), new Vector3(x1 - b, height, Wall), material);
            float lintel = height - AbsurdLayout.DoorHeight;
            if (lintel > .01f)
                Structure(parent, name + " Lintel", new Vector3(door, AbsurdLayout.DoorHeight + lintel * .5f, z),
                    new Vector3(AbsurdLayout.DoorWidth, lintel, Wall), material);
        }

        private static void WallZ(Transform parent, string name, float x, float z0, float z1, float height,
            Material material, float door = float.NaN)
        {
            if (float.IsNaN(door))
            {
                Structure(parent, name, new Vector3(x, height * .5f, (z0 + z1) * .5f), new Vector3(Wall, height, z1 - z0), material);
                return;
            }
            float a = door - AbsurdLayout.DoorWidth * .5f, b = door + AbsurdLayout.DoorWidth * .5f;
            if (a - z0 > .01f)
                Structure(parent, name + " South", new Vector3(x, height * .5f, (z0 + a) * .5f), new Vector3(Wall, height, a - z0), material);
            if (z1 - b > .01f)
                Structure(parent, name + " North", new Vector3(x, height * .5f, (b + z1) * .5f), new Vector3(Wall, height, z1 - b), material);
            float lintel = height - AbsurdLayout.DoorHeight;
            if (lintel > .01f)
                Structure(parent, name + " Lintel", new Vector3(x, AbsurdLayout.DoorHeight + lintel * .5f, door),
                    new Vector3(Wall, lintel, AbsurdLayout.DoorWidth), material);
        }

        private static AbsurdBody Prop(Transform parent, string name, string id, Vector3 position, float size, float mass,
            Material material, AbsurdAnnex annex)
        {
            GameObject box = Box(parent, name, position, Vector3.one * size, material, true);
            box.AddComponent<Rigidbody>();
            AbsurdBody body = box.AddComponent<AbsurdBody>();
            body.annex = annex;
            body.id = id;
            body.authoredMass = mass;
            box.AddComponent<ForcedPerspectiveGrab>();
            return body;
        }

        /// <summary>
        /// Places one of the project's reference models, uniformly scaled so its bounds measure
        /// <paramref name="metres"/> along local axis <paramref name="axis"/> (1 = height, 2 = length) and turned by
        /// <paramref name="rotation"/>. The bottom centre of the turned bounds lands on <paramref name="point"/>, or their
        /// centre when <paramref name="centred"/>. Returns null, and the annex still builds, when the model is missing.
        /// </summary>
        private static GameObject Model(Transform parent, string name, string model, Vector3 point, Quaternion rotation,
            int axis, float metres, bool collider, bool centred = false)
        {
            GameObject node;
            try
            {
                if (!ReferenceModelTools.Exists(model))
                    throw new FileNotFoundException("not in " + ReferenceModelTools.MeshSourceFolder);
                node = ReferenceModelTools.Create(model, name, parent);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Absurd annex: reference model '" + model + "' skipped (" + exception.Message + ").");
                return null;
            }
            Bounds bounds = node.GetComponent<MeshFilter>().sharedMesh.bounds;
            float scale = metres / Mathf.Max(bounds.size[axis], 1e-4f);
            Bounds turned = TurnedBounds(bounds, rotation, scale);
            node.transform.localRotation = rotation;
            node.transform.localScale = Vector3.one * scale;
            node.transform.localPosition = point -
                (centred ? turned.center : new Vector3(turned.center.x, turned.min.y, turned.center.z));
            if (collider)
            {
                BoxCollider box = node.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
            }
            return node;
        }

        private static Bounds TurnedBounds(Bounds bounds, Quaternion rotation, float scale)
        {
            var turned = new Bounds(rotation * (bounds.center * scale), Vector3.zero);
            for (int corner = 0; corner < 8; corner++)
            {
                var sign = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f,
                    (corner & 4) == 0 ? -1f : 1f);
                turned.Encapsulate(rotation * ((bounds.center + Vector3.Scale(bounds.extents, sign)) * scale));
            }
            return turned;
        }

        /// <summary>
        /// A riveted double door (PROB06-4): a dark core box and, on both faces, two leaves of the pack's door texture,
        /// each half mapped once. The leaf group carries the collider and sinks into the floor when opened.
        /// </summary>
        private static AbsurdDoor Door(Transform parent, string name, string id, Vector3 position, Vector3 size,
            Material material, AbsurdAnnex annex)
        {
            Transform door = Group(parent, name, position);
            bool alongZ = size.z > size.x;
            float width = alongZ ? size.z : size.x, depth = alongZ ? size.x : size.z;
            Transform leaf = Group(door, "Door Leaf");
            leaf.localRotation = alongZ ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            BoxCollider shape = leaf.gameObject.AddComponent<BoxCollider>();
            shape.center = new Vector3(0f, size.y * .5f, 0f);
            shape.size = new Vector3(width, size.y, depth);
            leaf.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            Box(leaf, "Door Core", new Vector3(0f, size.y * .5f, 0f), new Vector3(width, size.y, depth), palette.joint, false);
            DoorFaces(leaf, width, size.y, depth);
            AbsurdDoor component = door.gameObject.AddComponent<AbsurdDoor>();
            component.annex = annex;
            component.id = id;
            component.leaf = leaf;
            return component;
        }

        private static TextMeshPro Label3D(Transform parent, string name, string text, Vector3 position, Quaternion rotation,
            float fontSize, Color color, TMP_FontAsset font, Vector2 size)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            node.transform.localPosition = position;
            node.transform.localRotation = rotation;
            // Round 4 (user, 2026-12-11): the signs were too big and too loud and got in the way of play. They are now
            // small, dim museum labels: about half the size, softer text, a thin dim rule; the wall terminals still
            // carry the instructions.
            size *= SignScale;
            bool title = fontSize >= 3.5f;
            fontSize *= SignScale;
            TextMeshPro label = node.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = size;
            label.font = font;
            label.fontSharedMaterial = font.material;
            label.text = text;
            // PROB05/06: one console look for every sign: amber for big titles, phosphor body text otherwise, on a
            // dark enamel placard. Auto-size so long translations (Korean) never run off the plate.
            Color tone = title ? FinalRoundAssets.Style.Amber : FinalRoundAssets.Style.Body;
            label.color = new Color(tone.r * .82f, tone.g * .82f, tone.b * .82f, title ? .85f : .72f);
            label.enableAutoSizing = true;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = fontSize * .4f;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.margin = new Vector4(.05f, .02f, .05f, .02f);
            // Placard 1 cm behind the text, an amber rule along its top edge 3 mm in front of the plate (never coplanar).
            Vector3 behind = rotation * Vector3.forward;
            Vector3 up = rotation * Vector3.up;
            var plate = new Vector3(size.x + .06f, size.y + .05f, .02f);
            GameObject board = Box(parent, name + " Placard", position + behind * .02f, plate, palette.plaque, false);
            board.transform.localRotation = rotation;
            GameObject rule = Box(parent, name + " Placard Rule",
                position + behind * .007f + up * (plate.y * .5f - .014f), new Vector3(plate.x - .03f, .01f, .006f),
                QuietTrim(), false);
            rule.transform.localRotation = rotation;
            PlacardPost(parent, name, position, behind, up, plate);
            return label;
        }

        /// <summary>
        /// A free-standing placard gets a slim dark post down to whatever static surface is below it (floor, table,
        /// pedestal), so it no longer hangs in the air; one with a wall right behind it stays flush on the wall.
        /// No post when the first thing below is a movable prop (e.g. the figure) or nothing is within 4 m.
        /// </summary>
        private static void PlacardPost(Transform parent, string name, Vector3 position, Vector3 behind, Vector3 up,
            Vector3 plate)
        {
            Physics.SyncTransforms();
            Vector3 world = parent.TransformPoint(position);
            Vector3 back = parent.TransformDirection(behind).normalized;
            if (Physics.Raycast(world, back, .3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            Vector3 foot = parent.TransformPoint(position + behind * .025f - up * (plate.y * .5f)) - Vector3.up * .01f;
            if (!Physics.Raycast(foot, Vector3.down, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) return;
            if (hit.rigidbody != null && !hit.rigidbody.isKinematic) return;
            float height = foot.y - hit.point.y;
            if (height < .05f) return;
            Vector3 middle = parent.InverseTransformPoint((foot + hit.point) * .5f);
            Box(parent, name + " Placard Post", middle, new Vector3(.05f, height + .01f, .05f), palette.joint, false);
        }

        private static Canvas WorldCanvas(RectTransform rect, int sortingOrder)
        {
            Canvas canvas = Add<Canvas>(rect);
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = sortingOrder;
            Add<UnityEngine.UI.CanvasScaler>(rect).dynamicPixelsPerUnit = 1f;
            Add<UnityEngine.UI.GraphicRaycaster>(rect).blockingObjects = UnityEngine.UI.GraphicRaycaster.BlockingObjects.ThreeD;
            TrackedDeviceGraphicRaycaster xr = Add<TrackedDeviceGraphicRaycaster>(rect);
            xr.checkFor3DOcclusion = true;
            xr.checkFor2DOcclusion = false;
            return canvas;
        }

        private static void Glass(RectTransform panel, Color accent)
        {
            DepthLabHolographicGraphic glass = Add<DepthLabHolographicGraphic>(panel);
            glass.illustration = DepthLabHolographicGraphic.Illustration.Panel;
            glass.color = accent;
            glass.glassColor = new Color(.012f, .035f, .065f, .97f);
            glass.raycastTarget = false;
        }

        private static DepthLabButton UiButton(Transform parent, string name, string label, Vector2 position, Vector2 size,
            TMP_FontAsset font, UnityAction callback, Color accent)
        {
            RectTransform rect = Rect(parent, name, position, size);
            UnityEngine.UI.Image face = Add<UnityEngine.UI.Image>(rect);
            face.color = new Color(.055f, .15f, .20f);
            face.raycastTarget = true;
            UnityEngine.UI.Image halo = Add<UnityEngine.UI.Image>(
                Rect(rect, "Accent", new Vector2(-size.x * .5f + 5f, 0), new Vector2(4, size.y * .62f)));
            halo.color = accent;
            halo.raycastTarget = false;
            UiText(rect, "Label", label, Vector2.zero, new Vector2(size.x - 22f, size.y - 8f), 24, Paper, font);
            DepthLabButton button = Add<DepthLabButton>(rect);
            button.targetGraphic = face;
            button.halo = halo;
            button.accentColor = accent;
            button.tooltip = label;
            button.interactable = true;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            UnityEngine.UI.ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.6f, 1f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.35f, .65f, .8f);
            colors.disabledColor = new Color(.4f, .4f, .4f, .7f);
            button.colors = colors;
            button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            UnityEventTools.AddPersistentListener(button.onClick, callback);
            button.onClick.SetPersistentListenerState(0, UnityEventCallState.RuntimeOnly);
            return button;
        }

        private static TMP_Text Label(UnityEngine.UI.Button button)
        {
            return button.transform.Find("Label").GetComponent<TMP_Text>();
        }

        private static TMP_Text UiText(Transform parent, string name, string value, Vector2 position, Vector2 size,
            float fontSize, Color tint, TMP_FontAsset font)
        {
            TextMeshProUGUI text = Add<TextMeshProUGUI>(Rect(parent, name, position, size));
            text.font = font;
            text.fontSharedMaterial = font.material;
            text.text = value;
            text.fontSize = fontSize;
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.Center;
            text.color = tint;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition3D = new Vector3(position.x, position.y, 0f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            return rect;
        }

        private static T Add<T>(Transform transform) where T : Component
        {
            T component = transform.GetComponent<T>();
            return component != null ? component : transform.gameObject.AddComponent<T>();
        }

        private static Material Lit(string name, Color color, float smoothness = .15f, float metallic = 0f)
        {
            Material material = MaterialAsset(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Unlit(string name, Color color)
        {
            Material material = MaterialAsset(name, "Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material MaterialAsset(string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Shader not found: " + shaderName);
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader) material.shader = shader;
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
