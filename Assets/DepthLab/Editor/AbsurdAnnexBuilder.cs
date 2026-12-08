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
    public static class AbsurdAnnexBuilder
    {
        public const string RootName = "Absurd Annex";
        public const string PortalName = "Absurd Annex Portal";
        private const string FontPath = "Assets/DepthLab/Generated/DepthLab Latin SDF.asset";
        private const string MaterialFolder = "Assets/DepthLab/Generated/Absurd";
        private const float Wall = .2f;
        private const int IgnoreRaycastLayer = 2;
        private static readonly Vector3 PortalPosition = new Vector3(-2.6f, 1.3f, 2.3f);
        private static readonly Color Cyan = new Color(.22f, .94f, 1f);
        private static readonly Color Amber = new Color(1f, .77f, .35f);
        private static readonly Color Violet = new Color(.66f, .33f, .97f);
        private static readonly Color Paper = new Color(.92f, .98f, 1f);
        private static readonly Color Muted = new Color(.65f, .81f, .87f);

        private sealed class Palette
        {
            public Material floor, wall, ceiling, ledge, metal, door, plate, crate, rack, rod, gold, water, boot;
            public Material roomA, roomB, duck, beak, eye, silhouette, button, bobber, line;
        }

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
            int models = BuildReferenceModels();

            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build absurd annex");
            RemoveExisting(scene);
            Palette p = CreatePalette();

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
            annex.tutor = BuildTutor(root, annex, app, font);
            rootObject.SetActive(false);

            AbsurdPortal portal = BuildPortal(app, annex, font);
            int textured = ApplyPixelTextures();
            int paired = ReferenceModelTools.RegisterTextureCondition(scene,
                rootObject.GetComponentsInChildren<Renderer>(true));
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
                water = Lit("Absurd Pond Water", new Color(.25f, .55f, .9f), .6f),
                boot = Lit("Absurd Boot Cloth", new Color(.38f, .26f, .2f)),
                roomA = Lit("Absurd Room A Cream", new Color(.96f, .89f, .72f)),
                roomB = Lit("Absurd Room B Teal", new Color(.3f, .7f, .68f)),
                duck = Lit("Absurd Duck NoPixel", new Color(1f, .86f, .15f)),
                beak = Lit("Absurd Beak NoPixel", new Color(1f, .5f, .1f)),
                eye = Lit("Absurd Eye NoPixel", new Color(.05f, .05f, .06f)),
                silhouette = Lit("Absurd Silhouette NoPixel", new Color(.08f, .08f, .1f)),
                button = Lit("Absurd Button NoPixel", new Color(.1f, .3f, .36f)),
                bobber = Lit("Absurd Bobber NoPixel", new Color(.95f, .15f, .12f)),
                line = Unlit("Absurd Line", new Color(.95f, .97f, 1f))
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
            if (Model(lobby, "Militia Guard", "AGL_militia_infantry", new Vector3(3.9f, 0f, 6.1f),
                    Quaternion.Euler(0f, 180f, 0f), 1, 1.8f, true) != null)
                Label3D(lobby, "Guard Sign", "保安：已就位（姿势仅供参考）", new Vector3(3.9f, 2.25f, 6.1f),
                    Quaternion.identity, 1.4f, Cyan, font, new Vector2(2.4f, .7f));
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

            BuildKey(hall, annex, p);
            Structure(hall, "Pond", new Vector3(3f, .02f, 24f), new Vector3(4f, .04f, 4f), p.water);
            BuildBoot(hall, annex, p);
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
            Transform boot = Group(hall, "Boot", new Vector3(3f, .04f, 24f));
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
                new Vector2(3f, .8f));
            // Decor only (no collider): clicks still land on the rack table and equip the rod. It floats 5 mm above
            // the table top: its flat side lying exactly on the table z-fought with it.
            Model(rack, "AK-12 Display", "AK12", new Vector3(0f, 1.005f, -.21f),
                Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, 90f), 2, .94f, false);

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
            Structure(socketRoot, "Socket Pedestal", new Vector3(0f, -.45f, 0f), new Vector3(1.2f, .9f, 1.2f), p.metal);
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

            if (Model(exhibits, "RX-78-2 Statue", "rx78", new Vector3(-4.6f, 0f, 31.5f), faceEast, 1, 5f, true) != null)
                Label3D(exhibits, "RX-78-2 Plaque", "RX-78-2（1:1 实物大）：禁止钓鱼", new Vector3(-3.4f, .9f, 31.5f),
                    readFromEast, 1.6f, Cyan, font, new Vector2(3.2f, .8f));
            if (Model(exhibits, "Challenger 2 Tank", "ENG_medium_tank_Challenger_2", new Vector3(-4.35f, 0f, 24.3f),
                    Quaternion.Euler(0f, 180f, 0f), 2, 7.6f, true) != null)
                Label3D(exhibits, "Tank Plaque", "此坦克并非钓上来的", new Vector3(-2.7f, 1.2f, 24.3f), readFromEast, 1.6f,
                    Cyan, font, new Vector2(3f, .8f));
            Model(exhibits, "NT-1 Statue", "rx78nt1", new Vector3(4.6f, 0f, 15.5f), faceWest, 1, 5f, true);
            Model(exhibits, "NT-1 Shield", "rx78nt1_shield", new Vector3(5.2f, 0f, 18.3f), faceWest, 1, 3.5f, true);
            Model(exhibits, "NT-1 Gatling", "rx78nt1_gatling", new Vector3(3.3f, 0f, 12.4f), faceWest, 2, 1.1f, true);
            Model(exhibits, "GM Cannon Statue", "rgc80", new Vector3(4.3f, 0f, 31f), faceWest, 1, 5f, true);
            Model(exhibits, "NT-1 Beam Rifle", "rx78nt1_gun", new Vector3(5.25f, 0f, 34.2f), Quaternion.Euler(0f, 0f, 90f),
                2, 3f, true);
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
            WallX(roomB, "South Wall", 18f, -14f, -8f, height, p.wall);
            WallX(roomB, "North Wall Door B", 26f, -14f, -8f, height, p.wall, -11f);
            Panels(roomB, p.roomB);
            Label3D(roomB, "Quiz Room Sign", "测验室", new Vector3(-11f, 2.7f, 26.15f), Quaternion.Euler(0f, 180f, 0f), 2f,
                Cyan, font, new Vector2(2.5f, .6f));
            Box(roomB, "Quiz Pedestal", new Vector3(-11f, .5f, 23.4f), new Vector3(.5f, 1f, .5f), p.metal, true);
            annex.probe = BuildProbe(roomB, annex, p, font);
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

            RectTransform rect = Rect(portal, "PortalCanvas", Vector2.zero, new Vector2(760, 720));
            rect.localScale = Vector3.one * .0012f;
            component.canvas = WorldCanvas(rect, 22);
            component.canvas.worldCamera = app.headCamera;
            RectTransform panel = Rect(rect, "PortalPanel", Vector2.zero, new Vector2(760, 720));
            Glass(panel, Violet);
            component.title = UiText(panel, "Title", AbsurdPortal.TitleKey, new Vector2(0, 300), new Vector2(700, 60), 40, Cyan, font);
            component.status = UiText(panel, "Status", AbsurdPortal.LockedKey, new Vector2(0, 245), new Vector2(700, 40), 24, Paper, font);
            component.enterButton = UiButton(panel, "EnterButton", AbsurdPortal.EnterKey, new Vector2(0, 175),
                new Vector2(420, 64), font, component.Enter, Cyan);
            component.enterLabel = Label(component.enterButton);
            UiButton(panel, "ParticipantDown", "-", new Vector2(-250, 95), new Vector2(90, 58), font,
                component.ParticipantDown, Amber);
            component.participantLabel = UiText(panel, "Participant", "受试者 P01", new Vector2(0, 95),
                new Vector2(360, 50), 28, Paper, font);
            UiButton(panel, "ParticipantUp", "+", new Vector2(250, 95), new Vector2(90, 58), font,
                component.ParticipantUp, Amber);
            component.textureLabel = Label(UiButton(panel, "TextureToggle", AbsurdPortal.TextureOnKey, new Vector2(0, 15),
                new Vector2(420, 58), font, component.ToggleTexture, Cyan));
            component.toneLabel = Label(UiButton(panel, "ToneToggle", AbsurdPortal.ToneAbsurdKey, new Vector2(0, -55),
                new Vector2(420, 58), font, component.ToggleTone, Cyan));
            component.unlockLabel = Label(UiButton(panel, "UnlockToggle", AbsurdPortal.UnlockOffKey, new Vector2(0, -125),
                new Vector2(420, 58), font, component.ToggleUnlock, Violet));
            UiText(panel, "DataNote", "每次进入生成一个 CSV 行为数据文件", new Vector2(0, -200), new Vector2(700, 40), 20,
                Muted, font);
            UiText(panel, "ControlsNote", "桌面：左键抓取或抛竿，滚轮或空格收线，F 放下；Quest：扳机、转腕或 A/X、B/Y",
                new Vector2(0, -262), new Vector2(700, 70), 20, Muted, font);
            return component;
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

        private static AbsurdDoor Door(Transform parent, string name, string id, Vector3 position, Vector3 size,
            Material material, AbsurdAnnex annex)
        {
            Transform door = Group(parent, name, position);
            GameObject leaf = Box(door, "Door Leaf", new Vector3(0f, size.y * .5f, 0f), size, material, true);
            leaf.AddComponent<Rigidbody>().isKinematic = true;
            AbsurdDoor component = door.gameObject.AddComponent<AbsurdDoor>();
            component.annex = annex;
            component.id = id;
            component.leaf = leaf.transform;
            return component;
        }

        private static TextMeshPro Label3D(Transform parent, string name, string text, Vector3 position, Quaternion rotation,
            float fontSize, Color color, TMP_FontAsset font, Vector2 size)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            node.transform.localPosition = position;
            node.transform.localRotation = rotation;
            TextMeshPro label = node.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = size;
            label.font = font;
            label.fontSharedMaterial = font.material;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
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
