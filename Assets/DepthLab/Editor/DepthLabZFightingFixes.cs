using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DepthLab.Editor
{
    /// <summary>
    /// Repairs the z-fighting that <see cref="DepthLabZFightingAudit"/> found in the main scene, in place and
    /// idempotently. The builders (<see cref="DepthLabChapterBuilder"/>, <see cref="AbsurdAnnexBuilder"/> and the
    /// Twisted Space DemoEnvironmentBuilder) make the same geometry, so a rebuild does not bring it back.
    /// </summary>
    public static class DepthLabZFightingFixes
    {
        /// <summary>How far a cap stands proud of the posts it covers (metres).</summary>
        public const float Proud = .005f;

        [MenuItem("DEPTHLAB/Diagnostics/Fix Known Z-Fighting (Open Scenes)")]
        private static void FixOpenScenes()
        {
            int changed = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                int count = Apply(scene, true);
                if (count > 0) EditorSceneManager.MarkSceneDirty(scene);
                changed += count;
            }
            Debug.Log($"Z-fighting fixes: {changed} objects changed. Save the scene, then re-run the audit.");
        }

        /// <summary>
        /// Batch entry: opens the main scene, applies the fixes, saves it and writes an audit report (-zfOut).
        /// The Twisted Space room comes from ParallaxChamber.prefab, which already carries its fix; anything changed
        /// here on a prefab instance would become an override. (Re-saving that prefab from script is avoided on
        /// purpose: it also bakes the UI colours its edit-time scripts set.)
        /// </summary>
        public static void RunBatch()
        {
            Scene scene = EditorSceneManager.OpenScene(DepthLabZFightingAudit.MainScenePath, OpenSceneMode.Single);
            int changed = Apply(scene, false);
            if (changed > 0) EditorSceneManager.SaveScene(scene);
            List<DepthLabZFightingAudit.Finding> findings = DepthLabZFightingAudit.Audit(new[] { scene });
            string report = Argument("-zfOut") ?? Path.Combine("Logs", "ZFightingReport.tsv");
            DepthLabZFightingAudit.WriteReport(report, findings);
            Debug.Log($"Z-fighting fixes: {changed} objects changed. After: {DepthLabZFightingAudit.Summary(findings)} Report: {report}");
            foreach (DepthLabZFightingAudit.Finding finding in DepthLabZFightingAudit.Visible(findings))
                Debug.LogWarning("Still visible: " + DepthLabZFightingAudit.Describe(finding));
        }

        /// <summary>Applies every known fix to <paramref name="scene"/>; returns how many objects changed.</summary>
        public static int Apply(Scene scene, bool undo)
        {
            var transforms = new List<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
                transforms.AddRange(root.GetComponentsInChildren<Transform>(true));
            return Apply(transforms, undo);
        }

        public static int Apply(IList<Transform> transforms, bool undo)
        {
            var changed = new HashSet<Transform>();

            // Labs 01-04: the lintel over each exit was exactly as deep as the jambs it rests on.
            foreach (Transform lintel in transforms.Where(t => t.name == "Exit readiness lintel"))
                CapOver(lintel, Siblings(lintel, "Exit left jamb", "Exit right jamb"), false, true, changed, undo);

            // Twisted Space prototype room: the portal lintel and the overhead ribs share faces with their posts.
            foreach (Transform lintel in transforms.Where(t => t.name == "Portal Lintel"))
                CapOver(lintel, Siblings(lintel, "Portal Jamb -1", "Portal Jamb 1"), true, true, changed, undo);
            foreach (Transform rib in transforms.Where(t => t.name.StartsWith("Overhead Rib ")))
            {
                string index = rib.name.Substring("Overhead Rib ".Length);
                CapOver(rib, Siblings(rib, "Left Rib " + index, "Right Rib " + index), true, true, changed, undo);
            }

            // Absurd annex: the rail bar caps its posts.
            foreach (Transform bar in transforms.Where(t => t.name == "Rail Bar" && t.parent != null && t.parent.name == "Viewing Rail"))
                CapOver(bar, bar.parent.Cast<Transform>().Where(t => t.name == "Rail Post").ToList(), false, true, changed, undo);

            // Absurd annex: the swap room's side walls ran through the corners, so their ends showed as 10 cm strips
            // on the corridor walls. They now stop at the inner faces of the swap walls.
            foreach (Transform room in transforms.Where(t => t.name == "Impossible Room" && t.Find("Room A") != null))
            {
                Transform south = room.Find("Room A/South Wall Door A Left"), north = room.Find("Room A/North Wall");
                if (south == null || north == null) continue;
                float from = LocalRange(south, room, 2).max, to = LocalRange(north, room, 2).min;
                foreach (string name in new[] { "West Wall", "East Wall" })
                {
                    Transform wall = room.Find(name);
                    if (wall != null) SetRange(wall, 2, from, to, changed, undo);
                }
            }

            // Absurd annex: the AK-12 lay exactly on the rack table top. It now floats 5 mm above it.
            foreach (Transform gun in transforms.Where(t => t.name == "AK-12 Display" && t.parent != null))
            {
                Transform table = gun.parent.Find("Rack Table");
                if (table == null) continue;
                float top = WorldRange(table, 1).max, bottom = WorldRange(gun, 1).min;
                if (bottom > top - .0005f && bottom < top + Proud - .0001f) Move(gun, Vector3.up * (top + Proud - bottom), changed, undo);
            }
            return changed.Count;
        }

        private static List<Transform> Siblings(Transform t, params string[] names) =>
            t.parent == null ? new List<Transform>() : names.Select(t.parent.Find).Where(s => s != null).ToList();

        /// <summary>
        /// Where <paramref name="cap"/> ends flush with the outer faces of <paramref name="posts"/> along x or z, it is
        /// widened to stand <see cref="Proud"/> beyond them, so the two never draw the same face.
        /// </summary>
        private static void CapOver(Transform cap, List<Transform> posts, bool alongX, bool alongZ,
            HashSet<Transform> changed, bool undo)
        {
            if (posts.Count == 0 || !Axial(cap) || posts.Any(p => !Axial(p) || p.parent != cap.parent)) return;
            foreach (int axis in new[] { 0, 2 })
            {
                if (axis == 0 && !alongX || axis == 2 && !alongZ) continue;
                (float min, float max) range = LocalRange(cap, cap.parent, axis);
                float postsMin = posts.Min(p => LocalRange(p, cap.parent, axis).min);
                float postsMax = posts.Max(p => LocalRange(p, cap.parent, axis).max);
                float min = range.min, max = range.max;
                if (Mathf.Abs(min - postsMin) < .001f) min = postsMin - Proud;
                if (Mathf.Abs(max - postsMax) < .001f) max = postsMax + Proud;
                if (min != range.min || max != range.max) SetRange(cap, axis, min, max, changed, undo);
            }
        }

        private static bool Axial(Transform t) => Quaternion.Angle(t.localRotation, Quaternion.identity) < .01f;

        /// <summary>Extent of <paramref name="t"/>'s mesh along <paramref name="axis"/>, in <paramref name="space"/>.</summary>
        private static (float min, float max) LocalRange(Transform t, Transform space, int axis)
        {
            Bounds mesh = MeshBounds(t);
            Matrix4x4 toSpace = space.worldToLocalMatrix * t.localToWorldMatrix;
            float min = float.MaxValue, max = float.MinValue;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 p = toSpace.MultiplyPoint3x4(Corner(mesh, corner));
                min = Mathf.Min(min, p[axis]);
                max = Mathf.Max(max, p[axis]);
            }
            return (min, max);
        }

        /// <summary>World extent of the mesh bounds: the box the builders use to place models.</summary>
        private static (float min, float max) WorldRange(Transform t, int axis)
        {
            Bounds mesh = MeshBounds(t);
            float min = float.MaxValue, max = float.MinValue;
            for (int corner = 0; corner < 8; corner++)
            {
                float value = t.TransformPoint(Corner(mesh, corner))[axis];
                min = Mathf.Min(min, value);
                max = Mathf.Max(max, value);
            }
            return (min, max);
        }

        private static Bounds MeshBounds(Transform t)
        {
            Mesh mesh = t.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            return mesh != null ? mesh.bounds : new Bounds(Vector3.zero, Vector3.one);
        }

        private static Vector3 Corner(Bounds b, int i) => b.center + Vector3.Scale(b.extents,
            new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));

        /// <summary>Stretches an unrotated object along one parent axis so its mesh spans [min, max] there.</summary>
        private static void SetRange(Transform t, int axis, float min, float max, HashSet<Transform> changed, bool undo)
        {
            (float min, float max) now = LocalRange(t, t.parent, axis);
            if (Mathf.Abs(now.min - min) < 1e-5f && Mathf.Abs(now.max - max) < 1e-5f) return;
            Bounds mesh = MeshBounds(t);
            if (undo) Undo.RecordObject(t, "Fix z-fighting");
            Vector3 scale = t.localScale, position = t.localPosition;
            float newScale = (max - min) / mesh.size[axis];
            float newPosition = (min + max) * .5f - mesh.center[axis] * newScale;
            // Leave a component alone when it only differs by float noise, so prefab instances gain no overrides.
            if (Mathf.Abs(newScale - scale[axis]) > 1e-5f) scale[axis] = newScale;
            if (Mathf.Abs(newPosition - position[axis]) > 1e-5f) position[axis] = newPosition;
            t.localScale = scale;
            t.localPosition = position;
            changed.Add(t);
        }

        private static void Move(Transform t, Vector3 world, HashSet<Transform> changed, bool undo)
        {
            if (undo) Undo.RecordObject(t, "Fix z-fighting");
            t.position += world;
            changed.Add(t);
        }

        private static string Argument(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
