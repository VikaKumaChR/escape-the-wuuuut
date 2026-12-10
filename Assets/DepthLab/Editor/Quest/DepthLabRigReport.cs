#if DEPTHLAB_OPENXR
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DepthLab.Editor.Quest
{
    /// <summary>Writes Logs/RigReport.txt: every XR-relevant object and its settings in the playable scene.</summary>
    public static class DepthLabRigReport
    {
        private const string ScenePath = "Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity";
        private static readonly string[] Interesting =
        {
            "XROrigin", "TrackedPoseDriver", "Simulator", "Interactor", "LineVisual", "Locomotion", "MoveProvider",
            "TurnProvider", "InputActionManager", "XRUIInputModule", "EventSystem", "DepthLabInput", "DepthLabApp",
            "Camera", "CharacterController", "XRInteractionManager", "ControllerInputActionManager", "Teleport",
            "DepthLabPlayerSafety", "DepthLabComfortVignette", "AudioListener"
        };

        [MenuItem("DEPTHLAB/Quest/Write Rig Report")]
        public static void Run()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var report = new StringBuilder();
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                Component[] comps = t.GetComponents<Component>();
                if (!comps.Any(c => c != null && Interesting.Any(n => c.GetType().Name.Contains(n)))) continue;
                report.AppendLine($"== {Path(t)}  active={t.gameObject.activeInHierarchy}(self {t.gameObject.activeSelf})" +
                                  $"  localPos={t.localPosition:F3} localEuler={t.localEulerAngles:F1} scale={t.localScale:F3} worldEuler={t.eulerAngles:F1}");
                foreach (Component c in comps)
                {
                    if (c == null) { report.AppendLine("   <missing script>"); continue; }
                    string enabled = c is Behaviour b ? $" enabled={b.enabled}" : c is Collider col ? $" enabled={col.enabled}" : "";
                    report.AppendLine($"   [{c.GetType().FullName}]{enabled}");
                    if (!Interesting.Any(n => c.GetType().Name.Contains(n)) || c is Transform) continue;
                    var so = new SerializedObject(c);
                    SerializedProperty p = so.GetIterator();
                    bool enter = true;
                    while (p.NextVisible(enter))
                    {
                        enter = p.depth < 4 && p.propertyType == SerializedPropertyType.Generic && !p.isArray;
                        if (p.propertyType == SerializedPropertyType.Generic && !p.isArray) continue;
                        if (p.name == "m_Script") continue;
                        report.AppendLine($"      {new string(' ', p.depth * 2)}{p.propertyPath} = {Value(p)}");
                    }
                }
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/RigReport.txt", report.ToString());
            Debug.Log("RIG_REPORT written: Logs/RigReport.txt (" + report.Length + " chars)");
        }

        public static void RunAndQuit()
        {
            try { Run(); }
            finally { EditorApplication.Exit(0); }
        }

        private static string Value(SerializedProperty p)
        {
            switch (p.propertyType)
            {
                case SerializedPropertyType.Boolean: return p.boolValue.ToString();
                case SerializedPropertyType.Integer: return p.longValue.ToString();
                case SerializedPropertyType.Float: return p.floatValue.ToString("0.###");
                case SerializedPropertyType.String: return "\"" + p.stringValue + "\"";
                case SerializedPropertyType.Enum: return p.enumValueIndex >= 0 && p.enumValueIndex < p.enumDisplayNames.Length ? p.enumDisplayNames[p.enumValueIndex] : p.intValue.ToString();
                case SerializedPropertyType.ObjectReference:
                    Object o = p.objectReferenceValue;
                    return o == null ? "null" : o is Component oc ? $"{Path(oc.transform)} ({o.GetType().Name})" : o is GameObject go ? Path(go.transform) : $"{o.name} ({o.GetType().Name})";
                case SerializedPropertyType.LayerMask: return "mask " + p.intValue;
                case SerializedPropertyType.Vector3: return p.vector3Value.ToString("F3");
                case SerializedPropertyType.Quaternion: return p.quaternionValue.eulerAngles.ToString("F1");
                case SerializedPropertyType.Vector2: return p.vector2Value.ToString("F3");
                default: return p.isArray ? $"[{p.arraySize}]" : p.propertyType.ToString();
            }
        }

        private static string Path(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return path;
        }
    }
}
#endif
