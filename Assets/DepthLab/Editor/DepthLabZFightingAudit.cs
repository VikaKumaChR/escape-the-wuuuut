using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DepthLab.Absurd;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DepthLab.Editor
{
    /// <summary>
    /// Finds surfaces that z-fight: faces of two different renderers (or 3D text and world-space UI) that lie in
    /// the same plane, can be seen from the same side and overlap. Inactive objects are included, because most of
    /// the scene (labs, annex) is switched on only while it is played. Faces that can never be shown together are
    /// skipped: the two swap rooms of <see cref="ImpossibleRoom"/>, and anything on the tracked XR rig.
    /// </summary>
    public static class DepthLabZFightingAudit
    {
        public const string MainScenePath = "Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity";
        private const string MenuPath = "DEPTHLAB/Diagnostics/Report Z-Fighting (Open Scenes)";

        /// <summary>Two faces closer than this (metres) count as one plane. 2 mm still fights at 40 m with the
        /// 5 cm near plane and a 24-bit depth buffer; batch runs can widen it with -zfTolerance.</summary>
        public static float PlaneTolerance = .002f;

        /// <summary>Overlaps smaller than this (m²) are ignored: 2 cm × 2 cm.</summary>
        public const float MinimumArea = .0004f;

        public enum Kind
        {
            /// <summary>Two opaque faces: they flicker through each other.</summary>
            Mesh,
            /// <summary>Text, UI or a transparent face lying on an opaque face: it flickers or vanishes in patches.</summary>
            Decal,
            /// <summary>Neither writes depth: no z-fighting, only draw-order popping where they overlap.</summary>
            Sorting,
        }

        public sealed class Surface
        {
            public Component owner;
            public string path;
            public string materials;
            public bool isUI;
            public Canvas rootCanvas;
            /// <summary>Visible now: active in the hierarchy and enabled.</summary>
            public bool live;
            /// <summary>Ancestors (or itself) that are switched off in the scene, outermost first.</summary>
            public string switchedOff;
            /// <summary>Opaque: writes depth. Text, UI and transparent effects do not.</summary>
            public bool writesDepth;
            /// <summary>Surfaces with the same group and a different side are never shown together (swap rooms).</summary>
            public GameObject exclusiveGroup;
            public int exclusiveSide;
            /// <summary>Set for box meshes (cubes and box-UV cubes): lets the audit tell when a face is sealed inside one.</summary>
            public Matrix4x4 worldToLocal;
            public Bounds localBox;
            public bool isBox;
            /// <summary>Unity's cylinder primitive: radius 0.5, height 2, about the local y axis.</summary>
            public bool isCylinder;
        }

        public sealed class Finding
        {
            public Surface a, b;
            public Kind kind;
            public float area;
            /// <summary>Centre, normal and plane gap (metres) of the largest overlapping piece.</summary>
            public Vector3 point, normal;
            public float gap;
            /// <summary>1 or 2: the side of <see cref="normal"/> both faces are seen from (1 = along it); 3: either.</summary>
            public int sides;
            /// <summary>Whether a player could see it, and why not when they could not.</summary>
            public bool visible;
            public string hiddenBecause = "";
        }

        private struct Triangle
        {
            public int surface;
            public Vector3 p0, p1, p2;
            /// <summary>1: seen along the canonical normal, 2: against it, 3: both (culling off).</summary>
            public int sides;
            public float distance;
            public Bounds bounds;
        }

        /// <summary>Meshes that could not be read during the last audit (they were left out).</summary>
        public static readonly List<string> Unreadable = new List<string>();

        [MenuItem(MenuPath)]
        private static void ReportOpenScenes()
        {
            var scenes = new List<Scene>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isLoaded) scenes.Add(SceneManager.GetSceneAt(i));
            List<Finding> findings = Audit(scenes);
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Logs", "ZFightingReport.tsv");
            WriteReport(path, findings);
            Debug.Log(Summary(findings) + " Report: " + path);
            foreach (Finding finding in Visible(findings).Take(40))
                Debug.LogWarning(Describe(finding), finding.a.owner);
        }

        /// <summary>Batch entry: -executeMethod DepthLab.Editor.DepthLabZFightingAudit.RunBatch [-zfScene path] [-zfOut file]</summary>
        public static void RunBatch()
        {
            string scenePath = Argument("-zfScene") ?? MainScenePath;
            string outPath = Argument("-zfOut") ?? Path.Combine("Logs", "ZFightingReport.tsv");
            if (float.TryParse(Argument("-zfTolerance"), NumberStyles.Float, CultureInfo.InvariantCulture, out float tolerance))
                PlaneTolerance = tolerance;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            List<Finding> findings = Audit(new[] { scene });
            WriteReport(outPath, findings);
            Debug.Log($"Z-fighting audit of {scenePath} ({clock.ElapsedMilliseconds} ms): {Summary(findings)} " +
                      $"Unreadable meshes: {Unreadable.Count}. Report: {outPath}");
            foreach (string unreadable in Unreadable.Take(20)) Debug.Log("Unreadable mesh: " + unreadable);
        }

        public static string Summary(List<Finding> findings)
        {
            List<Finding> fighting = findings.Where(f => f.kind != Kind.Sorting).ToList();
            return $"{fighting.Count(f => f.visible)} visible z-fighting pairs ({fighting.Count(f => f.visible && f.kind == Kind.Mesh)} " +
                   $"opaque, {fighting.Count(f => f.visible && f.kind == Kind.Decal)} text/UI on opaque), " +
                   $"{fighting.Count(f => !f.visible)} hidden, {findings.Count(f => f.kind == Kind.Sorting)} sorting-only overlaps.";
        }

        /// <summary>The pairs a player could see flicker.</summary>
        public static List<Finding> Visible(List<Finding> findings) =>
            findings.Where(f => f.visible && f.kind != Kind.Sorting).ToList();

        public static List<Finding> Audit(IEnumerable<Scene> scenes)
        {
            var surfaces = new List<Surface>();
            var triangles = new List<Triangle>();
            Unreadable.Clear();
            foreach (Scene scene in scenes)
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (OnTrackedRig(renderer.transform)) continue;
                    if (renderer.TryGetComponent(out TextMeshPro text)) AddText(text, renderer, surfaces, triangles);
                    else if (!renderer.TryGetComponent(out TMP_SubMesh _)) AddRenderer(renderer, surfaces, triangles);
                }
                foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
                    if (!OnTrackedRig(graphic.transform)) AddGraphic(graphic, surfaces, triangles);
            }
            MarkSwapRooms(scenes, surfaces);
            List<Finding> findings = Compare(surfaces, triangles);
            var ground = new Ground(surfaces, triangles);
            foreach (Finding finding in findings) Classify(finding, surfaces, ground);
            return findings.OrderByDescending(f => f.visible).ThenBy(f => f.kind).ThenByDescending(f => f.area).ToList();
        }

        /// <summary>
        /// A face is hidden when it rests on the floor facing down, faces up above every eye (2.5 m), is sealed inside
        /// another box, or has no floor in front of it to stand on (the outside of a room). Anything else may be seen.
        /// </summary>
        private static void Classify(Finding finding, List<Surface> surfaces, Ground ground)
        {
            finding.visible = false;
            for (int side = 1; side <= 2; side++)
            {
                if ((finding.sides & side) == 0) continue;
                Vector3 n = side == 1 ? finding.normal : -finding.normal;
                Vector3 p = finding.point;
                string reason;
                if (n.y < -.7f && p.y <= .05f) reason = "faces down at floor level";
                else if (n.y > .7f && p.y > 2.5f) reason = "faces up above eye height";
                else if (SealedIn(p + n * .002f, finding, surfaces) is Surface seal) reason = "sealed inside " + seal.path;
                else if (!ground.Below(p + n * .3f, 8f)) reason = "no floor in front (outside the rooms)";
                else
                {
                    finding.visible = true;
                    finding.hiddenBecause = "";
                    return;
                }
                finding.hiddenBecause = reason;
            }
        }

        private static Surface SealedIn(Vector3 point, Finding finding, List<Surface> surfaces)
        {
            foreach (Surface s in surfaces)
            {
                if (!(s.isBox || s.isCylinder) || !s.writesDepth || s == finding.a || s == finding.b) continue;
                if (s.exclusiveGroup != null && (s.exclusiveGroup == finding.a.exclusiveGroup && s.exclusiveSide != finding.a.exclusiveSide ||
                                                 s.exclusiveGroup == finding.b.exclusiveGroup && s.exclusiveSide != finding.b.exclusiveSide)) continue;
                Vector3 local = s.worldToLocal.MultiplyPoint3x4(point);
                if (s.isCylinder)
                {
                    if (Mathf.Abs(local.y) < .9999f && local.x * local.x + local.z * local.z < .2499f) return s;
                    continue;
                }
                Bounds box = s.localBox;
                box.Expand(-1e-4f);
                if (box.Contains(local)) return s;
            }
            return null;
        }

        /// <summary>Up-facing opaque triangles, indexed on a 2 m grid: where a player could stand.</summary>
        private sealed class Ground
        {
            private const float Cell = 2f;
            private readonly List<Triangle> floors = new List<Triangle>();
            private readonly Dictionary<(int, int), List<int>> cells = new Dictionary<(int, int), List<int>>();

            public Ground(List<Surface> surfaces, List<Triangle> triangles)
            {
                foreach (Triangle t in triangles)
                {
                    if (!surfaces[t.surface].writesDepth) continue;
                    Vector3 n = Vector3.Cross(t.p1 - t.p0, t.p2 - t.p0).normalized;
                    if (n.y < .7f) continue;
                    int index = floors.Count;
                    floors.Add(t);
                    for (int x = Key(t.bounds.min.x); x <= Key(t.bounds.max.x); x++)
                    for (int z = Key(t.bounds.min.z); z <= Key(t.bounds.max.z); z++)
                    {
                        if (!cells.TryGetValue((x, z), out List<int> list)) cells[(x, z)] = list = new List<int>();
                        list.Add(index);
                    }
                }
            }

            private static int Key(float v) => Mathf.FloorToInt(v / Cell);

            /// <summary>Is there a floor under <paramref name="probe"/>, at most <paramref name="drop"/> below it?</summary>
            public bool Below(Vector3 probe, float drop)
            {
                if (!cells.TryGetValue((Key(probe.x), Key(probe.z)), out List<int> list)) return false;
                foreach (int i in list)
                {
                    Triangle t = floors[i];
                    if (!HeightAt(t, probe.x, probe.z, out float height)) continue;
                    if (height <= probe.y + .05f && height >= probe.y - drop) return true;
                }
                return false;
            }

            private static bool HeightAt(Triangle t, float x, float z, out float height)
            {
                height = 0f;
                Vector2 a = new Vector2(t.p0.x, t.p0.z), b = new Vector2(t.p1.x, t.p1.z), c = new Vector2(t.p2.x, t.p2.z);
                float det = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
                if (Mathf.Abs(det) < 1e-9f) return false;
                float u = ((b.y - c.y) * (x - c.x) + (c.x - b.x) * (z - c.y)) / det;
                float v = ((c.y - a.y) * (x - c.x) + (a.x - c.x) * (z - c.y)) / det;
                float w = 1f - u - v;
                if (u < -1e-4f || v < -1e-4f || w < -1e-4f) return false;
                height = u * t.p0.y + v * t.p1.y + w * t.p2.y;
                return true;
            }
        }

        /// <summary>Controllers and the headset move at run time; their pose in the scene file means nothing.</summary>
        private static bool OnTrackedRig(Transform transform) =>
            transform.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>(true) != null;

        private static void MarkSwapRooms(IEnumerable<Scene> scenes, List<Surface> surfaces)
        {
            foreach (Scene scene in scenes)
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (ImpossibleRoom room in root.GetComponentsInChildren<ImpossibleRoom>(true))
            foreach (Surface surface in surfaces)
            {
                Transform t = surface.owner.transform;
                if (room.roomA != null && t.IsChildOf(room.roomA.transform)) (surface.exclusiveGroup, surface.exclusiveSide) = (room.gameObject, 1);
                else if (room.roomB != null && t.IsChildOf(room.roomB.transform)) (surface.exclusiveGroup, surface.exclusiveSide) = (room.gameObject, 2);
            }
        }

        /// <summary>3D text is measured by its text box: its glyph mesh only exists once the object has been enabled.</summary>
        private static void AddText(TextMeshPro text, MeshRenderer renderer, List<Surface> surfaces, List<Triangle> triangles)
        {
            if (string.IsNullOrWhiteSpace(text.text) || text.color.a < .01f) return;
            var corners = new Vector3[4];
            text.rectTransform.GetWorldCorners(corners);
            Material material = text.fontSharedMaterial;
            int index = surfaces.Count;
            surfaces.Add(new Surface
            {
                owner = text,
                path = PathOf(text.transform),
                materials = material != null ? material.name : "TMP",
                live = text.enabled && renderer.enabled && text.gameObject.activeInHierarchy,
                switchedOff = SwitchedOff(text.transform, text.enabled && renderer.enabled),
                writesDepth = false,
            });
            int cull = material != null ? CullMode(material) : 0;
            AddTriangle(index, corners[0], corners[1], corners[2], cull, triangles);
            AddTriangle(index, corners[0], corners[2], corners[3], cull, triangles);
        }

        private static void AddRenderer(MeshRenderer renderer, List<Surface> surfaces, List<Triangle> triangles)
        {
            if (renderer.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) return;
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null) return;
            if (!TryRead(mesh, out Vector3[] vertices, out List<int[]> submeshes))
            {
                Unreadable.Add(PathOf(renderer.transform) + " (" + mesh.name + ")");
                return;
            }
            Material[] materials = renderer.sharedMaterials;
            int index = surfaces.Count;
            surfaces.Add(new Surface
            {
                owner = renderer,
                path = PathOf(renderer.transform),
                materials = string.Join(" + ", materials.Select(m => m != null ? m.name : "none")),
                live = renderer.enabled && renderer.gameObject.activeInHierarchy,
                switchedOff = SwitchedOff(renderer.transform, renderer.enabled),
                writesDepth = materials.Any(WritesDepth),
                isBox = vertices.Length <= 24 && submeshes.Sum(i => i.Length) == 36,
                isCylinder = mesh.name == "Cylinder",
                worldToLocal = renderer.transform.worldToLocalMatrix,
                localBox = mesh.bounds,
            });
            Matrix4x4 matrix = renderer.transform.localToWorldMatrix;
            for (int v = 0; v < vertices.Length; v++) vertices[v] = matrix.MultiplyPoint3x4(vertices[v]);
            bool mirrored = matrix.determinant < 0f;
            for (int sub = 0; sub < submeshes.Count; sub++)
            {
                Material material = sub < materials.Length ? materials[sub] : materials.LastOrDefault();
                if (material == null) continue;
                int cull = CullMode(material);
                int[] indices = submeshes[sub];
                for (int t = 0; t + 2 < indices.Length; t += 3)
                {
                    Vector3 a = vertices[indices[t]], b = vertices[indices[t + 1]], c = vertices[indices[t + 2]];
                    if (mirrored) (b, c) = (c, b);
                    AddTriangle(index, a, b, c, cull, triangles);
                }
            }
        }

        private static void AddGraphic(Graphic graphic, List<Surface> surfaces, List<Triangle> triangles)
        {
            Canvas canvas = graphic.canvas;
            if (canvas == null || canvas.rootCanvas.renderMode != RenderMode.WorldSpace) return;
            if (graphic.color.a < .01f) return;
            if (graphic is TMP_Text tmp && string.IsNullOrWhiteSpace(tmp.text)) return;
            if (graphic is Text legacy && string.IsNullOrWhiteSpace(legacy.text)) return;
            var corners = new Vector3[4];
            graphic.rectTransform.GetWorldCorners(corners);
            int index = surfaces.Count;
            surfaces.Add(new Surface
            {
                owner = graphic,
                path = PathOf(graphic.transform),
                materials = graphic.materialForRendering != null ? graphic.materialForRendering.name : "UI",
                isUI = true,
                rootCanvas = canvas.rootCanvas,
                live = graphic.enabled && canvas.enabled && graphic.gameObject.activeInHierarchy,
                switchedOff = SwitchedOff(graphic.transform, graphic.enabled),
                writesDepth = false,
            });
            AddTriangle(index, corners[0], corners[1], corners[2], 0, triangles);
            AddTriangle(index, corners[0], corners[2], corners[3], 0, triangles);
        }

        private static bool TryRead(Mesh mesh, out Vector3[] vertices, out List<int[]> submeshes)
        {
            submeshes = new List<int[]>();
            vertices = null;
            if (mesh.isReadable)
            {
                vertices = mesh.vertices;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    submeshes.Add(mesh.GetTopology(sub) == MeshTopology.Triangles ? mesh.GetTriangles(sub) : Array.Empty<int>());
                return true;
            }
            try
            {
                using (Mesh.MeshDataArray array = Mesh.AcquireReadOnlyMeshData(mesh))
                {
                    Mesh.MeshData data = array[0];
                    using (var points = new Unity.Collections.NativeArray<Vector3>(data.vertexCount, Unity.Collections.Allocator.Temp))
                    {
                        data.GetVertices(points);
                        vertices = points.ToArray();
                    }
                    for (int sub = 0; sub < data.subMeshCount; sub++)
                    {
                        UnityEngine.Rendering.SubMeshDescriptor descriptor = data.GetSubMesh(sub);
                        if (descriptor.topology != MeshTopology.Triangles)
                        {
                            submeshes.Add(Array.Empty<int>());
                            continue;
                        }
                        using (var indices = new Unity.Collections.NativeArray<int>(descriptor.indexCount, Unity.Collections.Allocator.Temp))
                        {
                            data.GetIndices(indices, sub);
                            submeshes.Add(indices.ToArray());
                        }
                    }
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool WritesDepth(Material material)
        {
            if (material == null) return false;
            if (material.HasProperty("_ZWrite") && material.GetFloat("_ZWrite") < .5f) return false;
            if (material.HasProperty("_Surface") && material.GetFloat("_Surface") > .5f) return false;
            return material.renderQueue < 2500;
        }

        /// <summary>0: both sides drawn, 1: front faces culled, 2: back faces culled (the usual).</summary>
        private static int CullMode(Material material)
        {
            if (material.HasProperty("_Cull")) return Mathf.RoundToInt(material.GetFloat("_Cull"));
            if (material.HasProperty("_CullMode")) return Mathf.RoundToInt(material.GetFloat("_CullMode"));
            return 2;
        }

        private static void AddTriangle(int surface, Vector3 a, Vector3 b, Vector3 c, int cull, List<Triangle> triangles)
        {
            Vector3 cross = Vector3.Cross(b - a, c - a);
            float doubleArea = cross.magnitude;
            if (doubleArea < 1e-6f) return;
            Vector3 normal = cross / doubleArea;
            Vector3 canonical = Canonical(normal);
            bool flipped = Vector3.Dot(canonical, normal) < 0f;
            int front = flipped ? 2 : 1, back = flipped ? 1 : 2;
            int sides = cull == 0 ? 3 : cull == 1 ? back : front;
            var bounds = new Bounds(a, Vector3.zero);
            bounds.Encapsulate(b);
            bounds.Encapsulate(c);
            bounds.Expand(PlaneTolerance * 2f);
            triangles.Add(new Triangle
            {
                surface = surface, p0 = a, p1 = b, p2 = c, sides = sides,
                distance = Vector3.Dot(canonical, a), bounds = bounds,
            });
        }

        private static Vector3 Canonical(Vector3 n)
        {
            const float e = 1e-4f;
            bool positive = n.x > e || (Mathf.Abs(n.x) <= e && (n.y > e || (Mathf.Abs(n.y) <= e && n.z > 0f)));
            return positive ? n : -n;
        }

        private static List<Finding> Compare(List<Surface> surfaces, List<Triangle> triangles)
        {
            var buckets = new Dictionary<(int, int, int, int), List<int>>();
            for (int i = 0; i < triangles.Count; i++)
            {
                Triangle t = triangles[i];
                Vector3 n = Canonical(Vector3.Cross(t.p1 - t.p0, t.p2 - t.p0).normalized);
                var key = (Mathf.RoundToInt(n.x * 400f), Mathf.RoundToInt(n.y * 400f), Mathf.RoundToInt(n.z * 400f),
                    Mathf.FloorToInt(t.distance / PlaneTolerance));
                if (!buckets.TryGetValue(key, out List<int> list)) buckets[key] = list = new List<int>();
                list.Add(i);
            }
            var pairs = new Dictionary<(int, int), Finding>();
            var largest = new Dictionary<(int, int), float>();
            foreach (KeyValuePair<(int, int, int, int), List<int>> bucket in buckets)
            {
                CompareLists(bucket.Value, bucket.Value, true, surfaces, triangles, pairs, largest);
                var (x, y, z, d) = bucket.Key;
                if (buckets.TryGetValue((x, y, z, d + 1), out List<int> next))
                    CompareLists(bucket.Value, next, false, surfaces, triangles, pairs, largest);
            }
            return pairs.Values.Where(f => f.area >= MinimumArea).ToList();
        }

        private static void CompareLists(List<int> first, List<int> second, bool same, List<Surface> surfaces,
            List<Triangle> triangles, Dictionary<(int, int), Finding> pairs, Dictionary<(int, int), float> largest)
        {
            for (int i = 0; i < first.Count; i++)
            {
                Triangle a = triangles[first[i]];
                for (int j = same ? i + 1 : 0; j < second.Count; j++)
                {
                    Triangle b = triangles[second[j]];
                    if (a.surface == b.surface || (a.sides & b.sides) == 0) continue;
                    if (Mathf.Abs(a.distance - b.distance) > PlaneTolerance || !a.bounds.Intersects(b.bounds)) continue;
                    Surface sa = surfaces[a.surface], sb = surfaces[b.surface];
                    if (sa.isUI && sb.isUI && sa.rootCanvas == sb.rootCanvas) continue;
                    if (sa.exclusiveGroup != null && sa.exclusiveGroup == sb.exclusiveGroup &&
                        sa.exclusiveSide != sb.exclusiveSide) continue;
                    float area = OverlapArea(a, b, out Vector3 centre);
                    if (area <= 1e-7f) continue;
                    var key = a.surface < b.surface ? (a.surface, b.surface) : (b.surface, a.surface);
                    if (!pairs.TryGetValue(key, out Finding finding))
                    {
                        pairs[key] = finding = new Finding
                        {
                            a = surfaces[key.Item1], b = surfaces[key.Item2],
                            kind = sa.writesDepth && sb.writesDepth ? Kind.Mesh
                                : sa.writesDepth || sb.writesDepth ? Kind.Decal : Kind.Sorting,
                        };
                        largest[key] = 0f;
                    }
                    finding.area += area;
                    if (area > largest[key])
                    {
                        largest[key] = area;
                        finding.point = centre;
                        finding.normal = Canonical(Vector3.Cross(a.p1 - a.p0, a.p2 - a.p0).normalized);
                        finding.gap = Mathf.Abs(a.distance - b.distance);
                        finding.sides = a.sides & b.sides;
                    }
                }
            }
        }

        /// <summary>Area where two triangles of one plane overlap, measured in that plane.</summary>
        private static float OverlapArea(Triangle a, Triangle b, out Vector3 centre)
        {
            Vector3 n = Vector3.Cross(a.p1 - a.p0, a.p2 - a.p0).normalized;
            Vector3 u = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized;
            Vector3 v = Vector3.Cross(n, u);
            Vector2 P(Vector3 p) => new Vector2(Vector3.Dot(p - a.p0, u), Vector3.Dot(p - a.p0, v));
            var clip = new List<Vector2> { P(a.p0), P(a.p1), P(a.p2) };
            if (SignedArea(clip) < 0f) clip.Reverse();
            var subject = new List<Vector2> { P(b.p0), P(b.p1), P(b.p2) };
            for (int e = 0; e < 3 && subject.Count > 0; e++)
                subject = ClipEdge(subject, clip[e], clip[(e + 1) % 3]);
            centre = a.p0;
            if (subject.Count < 3) return 0f;
            Vector2 mean = Vector2.zero;
            foreach (Vector2 p in subject) mean += p;
            mean /= subject.Count;
            centre = a.p0 + u * mean.x + v * mean.y;
            return Mathf.Abs(SignedArea(subject));
        }

        private static List<Vector2> ClipEdge(List<Vector2> polygon, Vector2 from, Vector2 to)
        {
            var result = new List<Vector2>(polygon.Count + 2);
            Vector2 edge = to - from;
            float Side(Vector2 p) => edge.x * (p.y - from.y) - edge.y * (p.x - from.x);
            for (int i = 0; i < polygon.Count; i++)
            {
                Vector2 current = polygon[i], previous = polygon[(i + polygon.Count - 1) % polygon.Count];
                float sc = Side(current), sp = Side(previous);
                if (sc >= 0f)
                {
                    if (sp < 0f) result.Add(Intersect(previous, current, sp, sc));
                    result.Add(current);
                }
                else if (sp >= 0f) result.Add(Intersect(previous, current, sp, sc));
            }
            return result;
        }

        private static Vector2 Intersect(Vector2 a, Vector2 b, float sa, float sb) => a + (b - a) * (sa / (sa - sb));

        private static float SignedArea(List<Vector2> polygon)
        {
            float sum = 0f;
            for (int i = 0; i < polygon.Count; i++)
            {
                Vector2 p = polygon[i], q = polygon[(i + 1) % polygon.Count];
                sum += p.x * q.y - q.x * p.y;
            }
            return sum * .5f;
        }

        private static string SwitchedOff(Transform transform, bool componentEnabled)
        {
            var off = new List<string>();
            for (Transform t = transform; t != null; t = t.parent)
                if (!t.gameObject.activeSelf) off.Add(t.name);
            off.Reverse();
            if (!componentEnabled) off.Add("(component disabled)");
            return string.Join(" > ", off);
        }

        public static string PathOf(Transform transform)
        {
            var names = new List<string>();
            for (Transform t = transform; t != null; t = t.parent) names.Add(t.name);
            names.Reverse();
            return string.Join("/", names);
        }

        public static string Describe(Finding f) =>
            $"{f.kind}: {f.area * 10000f:0} cm² at {Vec(f.point)} facing {Vec(f.sides == 2 ? -f.normal : f.normal)}: '{f.a.path}' [{f.a.materials}] and '{f.b.path}' [{f.b.materials}]";

        private static string Vec(Vector3 v) =>
            string.Format(CultureInfo.InvariantCulture, "({0:0.###}, {1:0.###}, {2:0.###})", v.x, v.y, v.z);

        public static void WriteReport(string path, List<Finding> findings)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".");
            var sb = new StringBuilder();
            sb.AppendLine("visible\thidden_because\tkind\tarea_cm2\tgap_mm\tnormal\tpoint\ta_path\ta_materials\ta_live\ta_off\tb_path\tb_materials\tb_live\tb_off");
            foreach (Finding f in findings)
            {
                sb.Append(f.visible ? 1 : 0).Append('\t').Append(f.hiddenBecause).Append('\t').Append(f.kind).Append('\t')
                    .Append((f.area * 10000f).ToString("0.0", CultureInfo.InvariantCulture)).Append('\t')
                    .Append((f.gap * 1000f).ToString("0.00", CultureInfo.InvariantCulture)).Append('\t')
                    .Append(Vec(f.normal)).Append('\t').Append(Vec(f.point)).Append('\t')
                    .Append(f.a.path).Append('\t').Append(f.a.materials).Append('\t').Append(f.a.live ? 1 : 0).Append('\t').Append(f.a.switchedOff).Append('\t')
                    .Append(f.b.path).Append('\t').Append(f.b.materials).Append('\t').Append(f.b.live ? 1 : 0).Append('\t').Append(f.b.switchedOff)
                    .AppendLine();
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
