using System;
using System.Collections.Generic;
using System.IO;
using DepthLab.Absurd;
using DepthLab.Pixel;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace DepthLab.Editor
{
    /// <summary>
    /// Round 2 of the annex (playtest PROB05–PROB10): placards instead of wooden boards, terminals held by a robot arm,
    /// riveted double doors mapped once per leaf, a low-poly pond, a tank whose barrel can be climbed, floating
    /// "deified" statues the rifle can destroy, floating parts the rod can fish (the AK-47 then fires), and a skinned
    /// guard that follows the player. Every texture is a given pack file (docs/asset-sources.csv); geometry is code.
    /// </summary>
    public static partial class AbsurdAnnexBuilder
    {
        private const string MeshFolder = MaterialFolder + "/Meshes";
        private static readonly List<(Material flat, Material textured)> texturePairs =
            new List<(Material flat, Material textured)>();

        // ---------------------------------------------------------------- textured materials (+ flat twins)

        /// <summary>
        /// A URP Lit material on a given texture ("NoPixel": the pixel pass leaves it alone) and, for opaque ones, an
        /// untextured twin in the texture's mean colour registered on the texture switch, so the flat condition strips it.
        /// </summary>
        private static Material Textured(string name, string texturePath, Color tint, bool cutout = false,
            bool twoSided = false, float smoothness = 0f)
        {
            string path = texturePath.StartsWith("Assets/", StringComparison.Ordinal)
                ? texturePath : FinalRoundAssets.PackFinal + "/" + texturePath;
            FinalRoundAssets.ConfigureTexture(path, true, !cutout);
            Texture2D map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (map == null) throw new InvalidOperationException("Missing given texture " + path +
                " (run Tools/import_final_round_assets.py).");
            Material textured = SurfaceMaterial(name + " NoPixel", tint, cutout, twoSided, smoothness);
            textured.SetTexture("_BaseMap", map);
            if (textured.HasProperty("_MainTex")) textured.SetTexture("_MainTex", map);
            EditorUtility.SetDirty(textured);
            if (cutout) return textured;
            Color mean = MeanColor(path) * tint;
            mean.a = 1f;
            Material flat = SurfaceMaterial(name + " Flat NoPixel", mean, false, twoSided, smoothness);
            flat.SetTexture("_BaseMap", null);
            if (flat.HasProperty("_MainTex")) flat.SetTexture("_MainTex", null);
            EditorUtility.SetDirty(flat);
            texturePairs.Add((flat, textured));
            return textured;
        }

        private static Material SurfaceMaterial(string name, Color color, bool cutout, bool twoSided, float smoothness)
        {
            Material material = MaterialAsset(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            material.SetFloat("_Cutoff", .5f);
            material.SetFloat("_Cull", twoSided ? (float)CullMode.Off : (float)CullMode.Back);
            if (cutout)
            {
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else
            {
                material.DisableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "Opaque");
                material.renderQueue = -1;
            }
            material.doubleSidedGI = twoSided;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material WaterMaterial()
        {
            Material material = MaterialAsset("Absurd Pond Water NoPixel", "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", new Color(.14f, .42f, .62f, .78f));
            material.SetTexture("_BaseMap", null);
            material.SetFloat("_Smoothness", .88f);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Back);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Mean colour of the opaque pixels, averaged in linear space.</summary>
        private static Color MeanColor(string assetPath)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(assetPath))) return Color.gray;
                double r = 0, g = 0, b = 0, n = 0;
                foreach (Color32 c in texture.GetPixels32())
                {
                    if (c.a < 128) continue;
                    r += Mathf.GammaToLinearSpace(c.r / 255f);
                    g += Mathf.GammaToLinearSpace(c.g / 255f);
                    b += Mathf.GammaToLinearSpace(c.b / 255f);
                    n++;
                }
                if (n <= 0) return Color.gray;
                return new Color(Mathf.LinearToGammaSpace((float)(r / n)), Mathf.LinearToGammaSpace((float)(g / n)),
                    Mathf.LinearToGammaSpace((float)(b / n)), 1f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        /// <summary>Adds this build's textured/flat pairs to the scene's texture switch (created when missing).</summary>
        private static int RegisterTexturePairs(Scene scene)
        {
            if (texturePairs.Count == 0) return 0;
            PixelTextureSwitch target = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                target = root.GetComponentInChildren<PixelTextureSwitch>(true);
                if (target != null) break;
            }
            if (target == null)
            {
                var holder = new GameObject(PixelTextureTools.SwitchName);
                if (holder.scene != scene) SceneManager.MoveGameObjectToScene(holder, scene);
                Undo.RegisterCreatedObjectUndo(holder, "Build absurd annex");
                target = Undo.AddComponent<PixelTextureSwitch>(holder);
            }
            Undo.RecordObject(target, "Build absurd annex");
            if (target.pairs == null) target.pairs = new List<PixelTextureSwitch.MaterialPair>();
            int changed = 0;
            foreach ((Material flat, Material textured) in texturePairs)
            {
                int index = target.pairs.FindIndex(existing => existing.flat == flat || existing.pixel == textured);
                var entry = new PixelTextureSwitch.MaterialPair { flat = flat, pixel = textured };
                if (index < 0) target.pairs.Add(entry);
                else target.pairs[index] = entry;
                changed++;
            }
            EditorUtility.SetDirty(target);
            texturePairs.Clear();
            return changed;
        }

        // ---------------------------------------------------------------- meshes (saved as assets)

        private sealed class FlatMesh
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<Color> colors = new List<Color>();
            public readonly List<int> triangles = new List<int>();

            /// <summary>One flat-shaded triangle, turned so its normal points along <paramref name="outward"/>.</summary>
            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Func<Vector3, Vector2> uv,
                Func<Vector3, Color> color = null)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f)
                {
                    Vector3 swap = b;
                    b = c;
                    c = swap;
                }
                int start = vertices.Count;
                foreach (Vector3 v in new[] { a, b, c })
                {
                    vertices.Add(v);
                    uvs.Add(uv(v));
                    colors.Add(color != null ? color(v) : Color.white);
                }
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
            }

            public void Apply(Mesh mesh)
            {
                mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
            }
        }

        private static Mesh MeshAsset(string name, Action<Mesh> fill)
        {
            EnsureFolder(MeshFolder);
            string path = MeshFolder + "/" + name + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = mesh == null;
            if (created) mesh = new Mesh();
            mesh.Clear();
            mesh.name = name;
            fill(mesh);
            mesh.RecalculateBounds();
            if (created) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>A 1 × 1 quad facing -Z (Unity's quad convention), optionally with the texture mirrored left-right.</summary>
        private static Mesh PanelMesh(bool mirrored)
        {
            return MeshAsset(mirrored ? "Door Panel Mirrored" : "Door Panel", mesh =>
            {
                mesh.SetVertices(new[]
                {
                    new Vector3(-.5f, -.5f, 0f), new Vector3(.5f, -.5f, 0f), new Vector3(-.5f, .5f, 0f), new Vector3(.5f, .5f, 0f)
                });
                float l = mirrored ? 1f : 0f, r = mirrored ? 0f : 1f;
                mesh.SetUVs(0, new[] { new Vector2(l, 0f), new Vector2(r, 0f), new Vector2(l, 1f), new Vector2(r, 1f) });
                mesh.SetTriangles(new[] { 0, 2, 3, 0, 3, 1 }, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
            });
        }

        /// <summary>A cylinder (axis Y, height 1, radius .5) whose UVs tile once per metre at <paramref name="scale"/>.</summary>
        internal static Mesh TiledCylinder(string name, Vector3 scale, int segments = 40)
        {
            return MeshAsset(name, mesh =>
            {
                var flat = new FlatMesh();
                float radius = .5f * scale.x, height = scale.y;
                Vector2 CapUV(Vector3 v) => new Vector2(v.x * scale.x, v.z * scale.z);
                for (int i = 0; i < segments; i++)
                {
                    float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                    var p0 = new Vector3(Mathf.Cos(a0) * .5f, 0f, Mathf.Sin(a0) * .5f);
                    var p1 = new Vector3(Mathf.Cos(a1) * .5f, 0f, Mathf.Sin(a1) * .5f);
                    Vector3 top = Vector3.up * .5f, bottom = Vector3.down * .5f;
                    Vector3 mid = (p0 + p1) * .5f;
                    // Side quad; the seam angle wraps, so map it from the quad's own start angle.
                    float u0 = a0 * radius, u1 = a1 * radius;
                    int start = flat.vertices.Count;
                    Vector3[] quad = { p0 + bottom, p1 + bottom, p0 + top, p1 + top };
                    Vector2[] quv = { new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u0, height), new Vector2(u1, height) };
                    flat.vertices.AddRange(quad);
                    flat.uvs.AddRange(quv);
                    for (int k = 0; k < 4; k++) flat.colors.Add(Color.white);
                    bool outward = Vector3.Dot(Vector3.Cross(quad[2] - quad[0], quad[3] - quad[0]), mid) > 0f;
                    flat.triangles.AddRange(outward
                        ? new[] { start, start + 2, start + 3, start, start + 3, start + 1 }
                        : new[] { start, start + 3, start + 2, start, start + 1, start + 3 });
                    flat.Triangle(top, p0 + top, p1 + top, Vector3.up, CapUV);
                    flat.Triangle(bottom, p0 + bottom, p1 + bottom, Vector3.down, CapUV);
                }
                // Smooth the side normals (the caps keep their flat normals).
                flat.Apply(mesh);
                Vector3[] normals = mesh.normals;
                Vector3[] vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; i++)
                    if (Mathf.Abs(normals[i].y) < .5f)
                        normals[i] = new Vector3(vertices[i].x, 0f, vertices[i].z).normalized;
                mesh.normals = normals;
                mesh.RecalculateTangents();
            });
        }

        /// <summary>A low-poly boulder: an icosahedron with jittered radii, flat-shaded, UVs planar per metre.</summary>
        private static Mesh RockMesh(string name, int seed)
        {
            return MeshAsset(name, mesh =>
            {
                var random = new Random(seed);
                float t = (1f + Mathf.Sqrt(5f)) * .5f;
                var v = new List<Vector3>
                {
                    new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                    new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                    new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
                };
                for (int i = 0; i < v.Count; i++)
                    v[i] = v[i].normalized * (.5f * (.8f + .35f * (float)random.NextDouble()));
                int[] faces =
                {
                    0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                    3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
                };
                var flat = new FlatMesh();
                for (int f = 0; f < faces.Length; f += 3)
                {
                    Vector3 a = v[faces[f]], b = v[faces[f + 1]], c = v[faces[f + 2]];
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    Vector2 UV(Vector3 p) => Mathf.Abs(n.y) > Mathf.Abs(n.x) && Mathf.Abs(n.y) > Mathf.Abs(n.z)
                        ? new Vector2(p.x, p.z) : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
                    flat.Triangle(a, b, c, (a + b + c) / 3f, UV);
                }
                flat.Apply(mesh);
            });
        }

        // ---------------------------------------------------------------- small geometry helpers

        private static GameObject MeshObject(Transform parent, string name, Mesh mesh, Material material, Vector3 position,
            Quaternion rotation, Vector3 scale, bool collider, bool convex = false)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.transform.localPosition = position;
            node.transform.localRotation = rotation;
            node.transform.localScale = scale;
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider)
            {
                MeshCollider shape = node.AddComponent<MeshCollider>();
                shape.sharedMesh = mesh;
                shape.convex = convex;
            }
            return node;
        }

        /// <summary>
        /// A cylinder primitive. <paramref name="tiled"/> swaps in a mesh whose UVs tile once per metre, for the pixel
        /// textures (the primitive stretches one texture once around the whole side).
        /// </summary>
        private static GameObject Cylinder(Transform parent, string name, Vector3 centre, float radius, float height,
            Material material, bool collider, Quaternion rotation = default, bool tiled = false)
        {
            GameObject node = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            node.name = name;
            node.transform.SetParent(parent, false);
            node.transform.localPosition = centre;
            // Quaternion == compares by dot product, so "== default" is never true: test the raw components.
            bool unset = rotation.x == 0f && rotation.y == 0f && rotation.z == 0f && rotation.w == 0f;
            node.transform.localRotation = unset ? Quaternion.identity : rotation;
            if (tiled)
            {
                var size = new Vector3(radius * 2f, height, radius * 2f);
                node.GetComponent<MeshFilter>().sharedMesh =
                    TiledCylinder("Tiled Cylinder " + size.x.ToString("F2") + "x" + size.y.ToString("F2"), size);
                node.transform.localScale = size;
            }
            else node.transform.localScale = new Vector3(radius * 2f, height * .5f, radius * 2f);
            node.GetComponent<MeshRenderer>().sharedMaterial = material;
            // The primitive's capsule would round a flat disc into a ball: a convex hull of the mesh instead.
            UnityEngine.Object.DestroyImmediate(node.GetComponent<Collider>());
            if (collider)
            {
                MeshCollider shape = node.AddComponent<MeshCollider>();
                shape.sharedMesh = node.GetComponent<MeshFilter>().sharedMesh;
                shape.convex = true;
            }
            return node;
        }

        /// <summary>A beam (cube) from <paramref name="a"/> to <paramref name="b"/>.</summary>
        private static GameObject Link(Transform parent, string name, Vector3 a, Vector3 b, float thickness, Material material)
        {
            Vector3 along = b - a;
            GameObject beam = Box(parent, name, (a + b) * .5f,
                new Vector3(thickness, thickness, along.magnitude + thickness * .4f), material, false);
            Vector3 up = Mathf.Abs(Vector3.Dot(along.normalized, Vector3.up)) > .95f ? Vector3.forward : Vector3.up;
            beam.transform.localRotation = Quaternion.LookRotation(along, up);
            return beam;
        }

        // ---------------------------------------------------------------- PROB06-1 / round 3: a ceiling arm holds the terminal

        /// <summary>
        /// Round 3: the terminal hangs from a ceiling-mounted servo boom, like a lab monitor arm (round 2 stood it on a
        /// floor turret, which read as furniture): a ceiling plate and turret, a telescopic drop column with lit collars
        /// and a cable loom, a shoulder servo above the screen, a lower link with a hydraulic ram swinging out past the
        /// screen's right edge, an elbow, an upper link back in to the wrist and the mount plate. All in the terminal's
        /// local space (screen half-size 0.84 x 0.54 m, read from -Z); nothing reaches the floor, so nothing snags the
        /// player. Returns the ceiling pivot (for AbsurdArmTracker) and the status ring that pulses while it turns.
        /// </summary>
        private static Transform RobotArm(Transform node, float ceilingY, Material metal, out Renderer statusRing)
        {
            Transform arm = Group(node, "Robot Arm");
            Quaternion alongX = Quaternion.Euler(0f, 0f, 90f);
            var top = new Vector3(.3f, ceilingY, .5f);
            Transform pivot = Group(arm, "Ceiling Pivot", top);
            Cylinder(arm, "Ceiling Plate", top - Vector3.up * .03f, .32f, .06f, palette.joint, false);
            Cylinder(arm, "Ceiling Turret", top - Vector3.up * .19f, .17f, .26f, metal, false, default, true);
            statusRing = Cylinder(arm, "Arm Status Ring", top - Vector3.up * .33f, .175f, .025f, palette.accent, false)
                .GetComponent<Renderer>();
            var shoulder = new Vector3(.3f, 1.02f, .5f);
            float columnTop = ceilingY - .34f, columnBottom = shoulder.y + .14f;
            float column = Mathf.Max(.2f, columnTop - columnBottom);
            // Two telescoping stages: a wide sleeve from the turret, a slimmer rod into the shoulder.
            float sleeve = column * .55f;
            Cylinder(arm, "Drop Sleeve", new Vector3(top.x, columnTop - sleeve * .5f, top.z), .1f, sleeve, metal, false, default, true);
            Cylinder(arm, "Drop Rod", new Vector3(top.x, columnBottom + (column - sleeve) * .5f + .03f, top.z), .065f,
                column - sleeve + .06f, palette.joint, false);
            for (int i = 1; i <= 2; i++)
                Cylinder(arm, "Column Collar " + i, new Vector3(top.x, columnTop - sleeve * i / 2.2f, top.z), .115f, .03f,
                    palette.accent, false);
            // A cable loom hanging beside the column, tied to it at the collars.
            Link(arm, "Cable Loom", new Vector3(top.x + .16f, columnTop, top.z - .04f),
                new Vector3(top.x + .14f, columnBottom + .05f, top.z - .06f), .035f, palette.joint);
            Cylinder(arm, "Shoulder Servo", shoulder, .13f, .3f, palette.joint, false, alongX);
            Cylinder(arm, "Shoulder Ring", shoulder + Vector3.right * .16f, .135f, .02f, palette.accent, false, alongX);
            var elbow = new Vector3(1.12f, .3f, .58f);
            var wrist = new Vector3(.58f, -.1f, .22f);
            var mount = new Vector3(0f, 0f, .075f);
            Link(arm, "Lower Arm", shoulder, elbow, .12f, metal);
            Link(arm, "Lower Arm Ram", shoulder + new Vector3(.1f, -.14f, -.06f), elbow + new Vector3(-.13f, .12f, -.03f), .045f,
                palette.joint);
            Cylinder(arm, "Elbow Servo", elbow, .11f, .26f, palette.joint, false, alongX);
            Cylinder(arm, "Elbow Ring", elbow + Vector3.right * .14f, .115f, .02f, palette.accent, false, alongX);
            Link(arm, "Upper Arm", elbow, wrist, .09f, metal);
            Cylinder(arm, "Wrist Servo", wrist, .075f, .2f, palette.joint, false, alongX);
            Link(arm, "Wrist Link", wrist, mount + new Vector3(.08f, 0f, .03f), .065f, metal);
            Box(arm, "Mount Plate", mount, new Vector3(.38f, .3f, .04f), palette.joint, false);
            return pivot;
        }

        // ---------------------------------------------------------------- PROB06-4: riveted double doors

        /// <summary>
        /// Two 1 m leaves of the pack's riveted door (alt door 2: top and bottom halves) on each face, the right leaf
        /// mirrored, each half mapped exactly once (the old box UVs tiled the iron block across the door).
        /// </summary>
        private static void DoorFaces(Transform leaf, float width, float height, float depth)
        {
            Mesh panel = PanelMesh(false), mirrored = PanelMesh(true);
            foreach (bool back in new[] { false, true })
            {
                Transform face = Group(leaf, back ? "Back Face" : "Front Face");
                face.localRotation = back ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                float z = -(depth * .5f + .004f);
                for (int side = 0; side < 2; side++)
                {
                    float x = (side == 0 ? -.25f : .25f) * width;
                    for (int half = 0; half < 2; half++)
                    {
                        float y = (half == 0 ? .25f : .75f) * height;
                        MeshObject(face, (side == 0 ? "Left " : "Right ") + (half == 0 ? "Lower" : "Upper"),
                            side == 0 ? panel : mirrored, half == 0 ? palette.doorLower : palette.doorUpper,
                            new Vector3(x, y, z), Quaternion.identity, new Vector3(width * .5f, height * .5f, 1f), false);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- PROB06-5: a low-poly pond

        /// <summary>
        /// A raised low-poly pond on the floor (the floor cannot be dug): an irregular bank of mossy stone rising to a
        /// lip 30 cm high and sloping back down outside, a sandy bed, faceted water that moves (AbsurdPondWater),
        /// boulders on the crest and, when <paramref name="dressing"/>, lily pads and reeds. The bank's mesh collider
        /// keeps the player out; whatever sits inside (the fuse tank, the boot) is fished.
        /// </summary>
        private static Transform BuildPond(Transform parent, string name, Vector3 centre, float radius, float bank,
            int seed, bool dressing)
        {
            Transform pond = Group(parent, name, centre);
            var random = new Random(seed);
            float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
            const int Segments = 30;
            const float WaterY = .24f;
            float phaseA = Range(0f, 6.28f), phaseB = Range(0f, 6.28f);
            var edge = new float[Segments];
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                edge[i] = radius * (1f + .08f * Mathf.Sin(3f * a + phaseA) + .05f * Mathf.Sin(5f * a + phaseB)) + Range(-.03f, .03f);
            }
            Vector3 Ring(int i, float offset, float y)
            {
                float a = (i % Segments) * Mathf.PI * 2f / Segments;
                float r = edge[i % Segments] + offset;
                return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            }
            Vector2 Planar(Vector3 v) => new Vector2(v.x, v.z);

            // Bank: four rings (under-water foot, lip, crest, outer foot), flat-shaded.
            var lipJitter = new float[Segments];
            var crestJitter = new float[Segments];
            for (int i = 0; i < Segments; i++)
            {
                lipJitter[i] = Range(-.035f, .035f);
                crestJitter[i] = Range(-.04f, .05f);
            }
            Vector3[] RingSet(int i) => new[]
            {
                Ring(i, -.06f, .015f), Ring(i, .02f, .30f + lipJitter[i % Segments]),
                Ring(i, bank * .45f, .34f + crestJitter[i % Segments]), Ring(i, bank, -.01f)
            };
            Mesh bankMesh = MeshAsset(name + " Bank", mesh =>
            {
                var flat = new FlatMesh();
                for (int i = 0; i < Segments; i++)
                {
                    Vector3[] a = RingSet(i), b = RingSet(i + 1);
                    for (int k = 0; k < 3; k++)
                    {
                        flat.Triangle(a[k], b[k], b[k + 1], Vector3.up, Planar);
                        flat.Triangle(a[k], b[k + 1], a[k + 1], Vector3.up, Planar);
                    }
                }
                flat.Apply(mesh);
            });
            GameObject bankObject = MeshObject(pond, "Bank", bankMesh, palette.pondBank, Vector3.zero, Quaternion.identity,
                Vector3.one, true);
            GameObjectUtility.SetStaticEditorFlags(bankObject, StaticEditorFlags.BatchingStatic);

            // Bed: a sandy disc just above the floor, under the water.
            Mesh bedMesh = MeshAsset(name + " Bed", mesh =>
            {
                var flat = new FlatMesh();
                for (int i = 0; i < Segments; i++)
                    flat.Triangle(new Vector3(0f, .012f, 0f), Ring(i, .0f, .012f), Ring(i + 1, .0f, .012f), Vector3.up, Planar);
                flat.Apply(mesh);
            });
            GameObjectUtility.SetStaticEditorFlags(
                MeshObject(pond, "Bed", bedMesh, palette.pondBed, Vector3.zero, Quaternion.identity, Vector3.one, false),
                StaticEditorFlags.BatchingStatic);

            // Water: centre plus five rings, jittered inside, vertex colour = wave weight (0 at the bank).
            const int Rings = 5;
            var points = new Vector3[Rings + 1, Segments];
            for (int ring = 1; ring <= Rings; ring++)
                for (int i = 0; i < Segments; i++)
                {
                    float rho = ring / (float)Rings;
                    Vector3 p = Ring(i, .03f, 0f) * rho;
                    if (ring < Rings) p += new Vector3(Range(-.05f, .05f), 0f, Range(-.05f, .05f));
                    points[ring, i] = p;
                }
            Mesh waterMesh = MeshAsset(name + " Water", mesh =>
            {
                var flat = new FlatMesh();
                Color Weight(Vector3 v)
                {
                    float rho = v.magnitude / Mathf.Max(.01f, radius);
                    return new Color(1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.62f, .98f, rho)), 0f, 0f, 1f);
                }
                for (int i = 0; i < Segments; i++)
                {
                    int j = (i + 1) % Segments;
                    flat.Triangle(Vector3.zero, points[1, i], points[1, j], Vector3.up, Planar, Weight);
                    for (int ring = 1; ring < Rings; ring++)
                    {
                        flat.Triangle(points[ring, i], points[ring + 1, i], points[ring + 1, j], Vector3.up, Planar, Weight);
                        flat.Triangle(points[ring, i], points[ring + 1, j], points[ring, j], Vector3.up, Planar, Weight);
                    }
                }
                flat.Apply(mesh);
            });
            GameObject water = MeshObject(pond, "Water", waterMesh, palette.water, new Vector3(0f, WaterY, 0f),
                Quaternion.identity, Vector3.one, false);
            water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            AbsurdPondWater waves = water.AddComponent<AbsurdPondWater>();
            // Round 3 (PROB14): a keep-out circle for the guard, and a splash when anything drops in.
            waves.radius = radius;
            waves.keepOutRadius = radius + bank;
            waves.splash = Particles(pond, "Splash", 22, .8f, new Vector2(1.4f, 3f), new Vector2(.05f, .13f),
                new Color(.78f, .9f, 1f, .85f), radius * .12f, 4, true);
            ParticleSystem.ShapeModule spout = waves.splash.shape;
            spout.shapeType = ParticleSystemShapeType.Cone;
            spout.angle = 28f;
            spout.radius = .12f;
            spout.rotation = new Vector3(-90f, 0f, 0f);

            // Boulders on the crest.
            Mesh[] rocks = { RockMesh("Pond Rock A", 11), RockMesh("Pond Rock B", 23), RockMesh("Pond Rock C", 37) };
            int rockCount = Mathf.RoundToInt(radius * 4.5f);
            for (int k = 0; k < rockCount; k++)
            {
                int i = (k * Segments / rockCount + random.Next(0, 3)) % Segments;
                Vector3 at = Ring(i, bank * Range(.3f, .62f), .28f);
                float size = Range(.26f, .5f) * Mathf.Clamp(radius / 1.8f, .65f, 1f);
                GameObjectUtility.SetStaticEditorFlags(MeshObject(pond, "Rock " + k, rocks[k % rocks.Length], palette.pondRock, at,
                    Quaternion.Euler(Range(-12f, 12f), Range(0f, 360f), Range(-12f, 12f)),
                    new Vector3(size * Range(.9f, 1.3f), size * Range(.55f, .8f), size * Range(.9f, 1.25f)), false),
                    StaticEditorFlags.BatchingStatic);
            }

            if (!dressing) return pond;
            // Lily pads ride the waves; reeds stand on the lip.
            Mesh quad = PanelMesh(false);
            var floaters = new List<Transform>();
            for (int k = 0; k < 5; k++)
            {
                float a = Range(0f, Mathf.PI * 2f);
                float r = radius * Range(.35f, .75f);
                Transform pad = Group(water.transform, "Lily Pad " + k, new Vector3(Mathf.Cos(a) * r, .03f, Mathf.Sin(a) * r));
                float size = Range(.32f, .5f);
                MeshObject(pad, "Leaf", quad, palette.lily, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), Vector3.one * size, false)
                    .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                floaters.Add(pad);
            }
            waves.floaters = floaters.ToArray();
            // A few short reed clumps on the far arc only (east to north), so they never hide what is to be fished.
            for (int k = 0; k < 4; k++)
            {
                float degrees = Mathf.Lerp(-35f, 95f, (k + .5f) / 4f) + Range(-8f, 8f);
                int i = Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) / 360f * Segments) % Segments;
                Transform clump = Group(pond, "Reeds " + k, Ring(i, .06f, .27f));
                float height = Range(.5f, .8f), width = height * .6f;
                for (int q = 0; q < 2; q++)
                    MeshObject(clump, "Reed " + q, quad, palette.reeds, new Vector3(0f, height * .5f, 0f),
                        Quaternion.Euler(0f, q * 90f + Range(-15f, 15f), 0f), new Vector3(width, height, 1f), false)
                        .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            return pond;
        }

        // ---------------------------------------------------------------- PROB10: climb the tank's barrel

        /// <summary>
        /// Lowers the nose-dived Challenger until its muzzle rests on the floor, and gives it colliders: hull and turret
        /// boxes in model units, plus an invisible ramp from the floor along the barrel onto the turret roof (≈34°,
        /// under the 45° slope limit). From the roof the key ledge is in casting range. Barrel and roof heights were
        /// measured on ENG_medium_tank_Challenger_2.mesh (model faces +Z; barrel axis y 1.55 from z 2.6 to 5.0).
        /// </summary>
        private static void ClimbableTank(Transform parent, GameObject tank)
        {
            Transform t = tank.transform;
            float unit = t.lossyScale.x;
            Vector3 tip = t.TransformPoint(new Vector3(0f, 1.55f, 5f));
            t.position += Vector3.down * (tip.y - parent.position.y - .095f * unit - .01f);
            Physics.SyncTransforms();
            BoxCollider Part(string name, Vector3 centre, Vector3 size)
            {
                Transform node = Group(t, name);
                BoxCollider box = node.gameObject.AddComponent<BoxCollider>();
                box.center = centre;
                box.size = size;
                GameObjectUtility.SetStaticEditorFlags(node.gameObject, StaticEditorFlags.BatchingStatic);
                return box;
            }
            Part("Hull Collider", new Vector3(0f, .72f, -.73f), new Vector3(3.28f, 1.44f, 6.18f));
            Part("Turret Collider", new Vector3(0f, 1.45f, -.8f), new Vector3(2.5f, .9f, 3.6f));

            Vector3 muzzleTop = t.TransformPoint(new Vector3(0f, 1.64f, 5f));
            Vector3 roofFront = t.TransformPoint(new Vector3(0f, 1.9f, 1f));
            Vector3 along = (roofFront - muzzleTop).normalized;
            float floor = parent.position.y;
            Vector3 start = muzzleTop - along * ((muzzleTop.y - floor) / Mathf.Max(.1f, along.y));
            Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
            Vector3 up = Vector3.Cross(along, side).normalized;
            float length = Vector3.Distance(start, roofFront);
            Transform ramp = Group(parent, "Barrel Ramp");
            ramp.SetPositionAndRotation((start + roofFront) * .5f - up * .05f, Quaternion.LookRotation(along, up));
            BoxCollider walk = ramp.gameObject.AddComponent<BoxCollider>();
            walk.size = new Vector3(.5f, .1f, length + .3f);
            GameObjectUtility.SetStaticEditorFlags(ramp.gameObject, StaticEditorFlags.BatchingStatic);
            float slope = 90f - Vector3.Angle(along, Vector3.up);
            if (slope > 44f) Debug.LogWarning("Absurd annex: the barrel ramp is " + slope.ToString("F0") + "°, too steep to walk.");
            Debug.Log("Absurd annex: tank barrel ramp " + length.ToString("F2") + " m at " + slope.ToString("F1") +
                "°, turret roof front at " + (roofFront.y - floor).ToString("F2") + " m.");
        }

        // ---------------------------------------------------------------- PROB06-2: deified statues

        private static AbsurdIdol Idol(Transform parent, string name, string model, string id, Vector3 foot, Quaternion facing,
            float metres, float spin, AbsurdAnnex annex)
        {
            Transform root = Group(parent, name, foot);
            root.localRotation = facing;
            Transform levitator = Group(root, "Levitator");
            GameObject statue = Model(levitator, name + " Model", model, Vector3.zero, Quaternion.identity, 1, metres, false);
            if (statue == null)
            {
                UnityEngine.Object.DestroyImmediate(root.gameObject);
                return null;
            }
            const float PedestalHeight = .3f;
            GameObjectUtility.SetStaticEditorFlags(
                Cylinder(root, "Idol Pedestal", Vector3.up * (PedestalHeight * .5f), 1f, PedestalHeight, palette.metal, true,
                    default, true),
                StaticEditorFlags.BatchingStatic);
            // A thin gold ring round the pedestal's top edge (a filled disc read as a cheap yellow plate).
            Transform ring = Group(root, "Idol Pedestal Ring", Vector3.up * (PedestalHeight + .006f));
            ring.localRotation = Quaternion.Euler(90f, 0f, 0f);
            HaloLine(ring, "Ring", 64, i => .97f);

            CapsuleCollider hitBox = levitator.gameObject.AddComponent<CapsuleCollider>();
            hitBox.center = new Vector3(0f, metres * .5f, 0f);
            hitBox.radius = .7f;
            hitBox.height = metres;
            Rigidbody body = levitator.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            Transform halo = Group(levitator, "Halo", new Vector3(0f, metres * .85f, -.55f));
            HaloLine(halo, "Halo Ring", 48, i => .72f);
            HaloLine(halo, "Halo Rays", 32, i => i % 2 == 0 ? .86f : 1.18f);

            Light glow = Group(root, "Idol Light", new Vector3(0f, 1.1f, .6f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 6.5f;
            glow.intensity = 2.6f;
            glow.color = new Color(1f, .8f, .45f);
            glow.shadows = LightShadows.None;

            AbsurdIdol idol = root.gameObject.AddComponent<AbsurdIdol>();
            idol.annex = annex;
            idol.id = id;
            idol.levitator = levitator;
            idol.model = statue.transform;
            idol.halo = halo;
            idol.glow = glow;
            idol.hoverHeight = PedestalHeight + .45f;
            idol.spinDegreesPerSecond = spin;
            idol.debrisMaterial = statue.GetComponent<MeshRenderer>().sharedMaterial;
            idol.aura = AuraParticles(root, name + " Aura", .95f, PedestalHeight + .05f);
            Transform effects = annex.transform;
            idol.sparks = Particles(effects, name + " Sparks", 10, .4f, new Vector2(1.5f, 3.5f), new Vector2(.12f, .22f),
                new Color(1f, .9f, .55f), .05f, 8, true, 9);
            idol.blast = Particles(effects, name + " Blast", 22, .7f, new Vector2(2f, 5f), new Vector2(.6f, 1.3f),
                new Color(1f, .78f, .38f), 1f, 8, false);
            idol.smoke = Particles(effects, name + " Smoke", 16, 2f, new Vector2(.5f, 1.4f), new Vector2(1f, 2f),
                new Color(.33f, .31f, .28f, .85f), 1.2f, 8, false);
            Light flash = Group(effects, name + " Flash").gameObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 10f;
            flash.intensity = 0f;
            flash.color = new Color(1f, .75f, .4f);
            flash.shadows = LightShadows.None;
            flash.enabled = false;
            idol.flash = flash;
            return idol;
        }

        private static void HaloLine(Transform parent, string name, int points, Func<int, float> radius)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            LineRenderer line = node.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = points;
            for (int i = 0; i < points; i++)
            {
                float a = i * Mathf.PI * 2f / points;
                line.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius(i));
            }
            line.widthMultiplier = .045f;
            line.sharedMaterial = palette.halo;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.alignment = LineAlignment.TransformZ;
        }

        /// <summary>Glyphs from the pack's particle sheet (rows 14–15) rising slowly around a pedestal: the divine aura.</summary>
        private static ParticleSystem AuraParticles(Transform parent, string name, float radius, float height)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.transform.localPosition = Vector3.up * height;
            node.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem system = node.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.duration = 5f;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.25f, .5f);
            main.startSize = new ParticleSystem.MinMaxCurve(.16f, .28f);
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 30;
            main.gravityModifier = -.02f;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 4.5f;
            // A flat cone emits from a ring straight along its axis (turned to point up).
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 3f;
            shape.radius = radius;
            shape.radiusThickness = .2f;
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .2f), new GradientAlphaKey(1f, .7f),
                    new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystem.TextureSheetAnimationModule sheet = system.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 16;
            sheet.numTilesY = 16;
            sheet.animation = ParticleSystemAnimationType.SingleRow;
            sheet.rowMode = ParticleSystemAnimationRowMode.Custom;
            sheet.rowIndex = 14;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(1f / 16f, 15f / 16f);
            ParticleSystemRenderer renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = kit.particles;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play(true);
            return system;
        }

        // ---------------------------------------------------------------- PROB06-3: parts to fish out of the air

        /// <summary>
        /// A part that drifts high in the hall until the rod hooks it (or the rifle knocks it down); after that it is a
        /// normal prop. A reset floats it again. Centred model under a root carrying the box collider.
        /// </summary>
        private static AbsurdBody FloatingProp(Transform parent, string name, string model, string id, Vector3 centre,
            Quaternion rotation, int axis, float metres, float spin, float mass, AbsurdAnnex annex, out GameObject mesh)
        {
            mesh = null;
            Transform root = Group(parent, name, centre);
            root.localRotation = rotation;
            GameObject node = Model(root, name + " Model", model, Vector3.zero, Quaternion.identity, axis, metres, false, true);
            if (node == null)
            {
                UnityEngine.Object.DestroyImmediate(root.gameObject);
                return null;
            }
            mesh = node;
            Bounds bounds = node.GetComponent<MeshFilter>().sharedMesh.bounds;
            BoxCollider box = root.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = bounds.size * node.transform.localScale.x;
            root.gameObject.AddComponent<Rigidbody>();
            AbsurdBody body = root.gameObject.AddComponent<AbsurdBody>();
            body.annex = annex;
            body.id = id;
            body.authoredMass = mass;
            body.floatsUntilHooked = true;
            body.maxRatio = 2f;
            AbsurdFloat drift = root.gameObject.AddComponent<AbsurdFloat>();
            drift.spinDegreesPerSecond = spin;
            drift.bobAmplitude = .12f;
            drift.bobPeriod = 9f + Mathf.Abs(spin);
            drift.body = body;
            return body;
        }

        /// <summary>
        /// A gun floating in the hall: fish it down and it is a working gun in the hand (fires like the AK-12 on the
        /// stand), with its own given shot sound and muzzle colour. <paramref name="heldRatio"/> brings a mobile-suit gun
        /// down to a size a person can hold.
        /// </summary>
        private static AbsurdRifle FloatingGun(Transform parent, AbsurdAnnex annex, string name, string model, string id,
            Vector3 centre, Quaternion rotation, float metres, float spin, float mass, float heldRatio, Color flash,
            string sound)
        {
            AbsurdBody body = FloatingProp(parent, name, model, id, centre, rotation, 2, metres, spin, mass, annex,
                out GameObject mesh);
            if (body == null) return null;
            Vector3 extents = body.GetComponent<BoxCollider>().size * .5f;
            Transform muzzle = Group(body.transform, "Muzzle", new Vector3(0f, extents.y * .35f, extents.z));
            AbsurdRifle rifle = body.gameObject.AddComponent<AbsurdRifle>();
            rifle.annex = annex;
            rifle.id = id;
            rifle.model = mesh.transform;
            rifle.muzzle = muzzle;
            rifle.floatingBody = body;
            rifle.heldRatio = heldRatio;
            rifle.shotClips = kit.Clips(sound);
            string label = id == "ak47" ? "AK-47" : name.Replace("Floating ", "");
            rifle.muzzleFlash = Particles(annex.transform, label + " Muzzle Flash", 3, .06f, new Vector2(0f, .4f),
                new Vector2(.08f, .14f), flash, .02f, 3, false);
            rifle.impact = Particles(annex.transform, label + " Bullet Impact", 6, .35f, new Vector2(.5f, 1.5f),
                new Vector2(.08f, .16f), new Color(.75f, .72f, .65f), .05f, 8, true);
            return rifle;
        }

        // ---------------------------------------------------------------- PROB06 / PROB09: the guard

        /// <summary>
        /// The militia guard, skinned from the model's own skeleton and posed in code (AbsurdGuard): no T/A-pose, he
        /// follows the player through lobby and hall, flashes red when shot and goes down after five hits.
        /// Falls back to the static model when no skeleton was converted.
        /// </summary>
        private static AbsurdGuard Guard(Transform parent, AbsurdAnnex annex, Vector3 position, Quaternion facing)
        {
            const string Source = "AGL_militia_infantry";
            if (!ReferenceModelTools.HasSkin(Source) || !ReferenceModelTools.Exists(Source))
            {
                Debug.LogWarning("Absurd annex: no skeleton for " + Source + "; run Tools/pdx_to_unity.py. Static guard used.");
                Model(parent, "Militia Guard", Source, position, facing, 1, 1.8f, true);
                return null;
            }
            Transform root = Group(parent, "Militia Guard", position);
            root.localRotation = facing;
            GameObject model = ReferenceModelTools.CreateSkinned(Source, "Guard Model", root);
            SkinnedMeshRenderer skin = model.GetComponent<SkinnedMeshRenderer>();
            Bounds bounds = skin.sharedMesh.bounds;
            float scale = 1.8f / Mathf.Max(1e-4f, bounds.size.y);
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);
            CapsuleCollider capsule = root.gameObject.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, .9f, 0f);
            capsule.radius = .3f;
            capsule.height = 1.8f;
            Rigidbody body = root.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            AudioSource voice = Group(root, "Guard Voice", new Vector3(0f, 1.6f, 0f)).gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 1.5f;
            voice.maxDistance = 16f;
            voice.dopplerLevel = 0f;
            AbsurdGuard guard = root.gameObject.AddComponent<AbsurdGuard>();
            guard.annex = annex;
            guard.model = model.transform;
            guard.skin = skin;
            guard.body = capsule;
            guard.voice = voice;
            guard.grunts = kit.Clips("igimob", "igimof");
            // Round 3: Hurt01 when one hit is left, Hitdown when he lands.
            guard.lastHitClips = kit.Clips("Hurt01");
            guard.downClips = kit.Clips("Hitdown");
            return guard;
        }
    }
}
