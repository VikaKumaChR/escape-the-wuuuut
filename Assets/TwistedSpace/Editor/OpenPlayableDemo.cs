using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwistedSpace.Editor
{
    /// <summary>
    /// Explicit opening entry point for the shipped demo. A local, one-use Library request
    /// can also open it after script compilation without simulating keyboard shortcuts.
    /// When the editor starts on Unity's blank Untitled scene (a fresh clone, or a last session
    /// that ended in a test run), the demo opens in its place, once per editor launch.
    /// A scene with any work in it is only replaced through Unity's normal save/cancel dialog.
    /// </summary>
    public static class OpenPlayableDemo
    {
        private const string RequestPath = "Library/TwistedSpace.OpenDemo.request";
        private const string StartupMenu = "Twisted Space/Open Playable Demo On Startup";
        private const string StartupPref = "TwistedSpace.OpenDemoOnStartup";
        private const string StartupCheckedKey = "TwistedSpace.OpenDemo.StartupChecked";

        /// <summary>Per-user switch (EditorPrefs) for replacing a blank Untitled scene at startup. On by default.</summary>
        public static bool OpenOnStartup
        {
            get => EditorPrefs.GetBool(StartupPref, true);
            set => EditorPrefs.SetBool(StartupPref, value);
        }

        [MenuItem("Twisted Space/Open Playable Demo", false, 0)]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before opening the demo scene.");
                return;
            }
            AssetDatabase.ImportAsset(ParallaxDemoBuilder.PrefabPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(ParallaxDemoBuilder.ScenePath, ImportAssetOptions.ForceSynchronousImport);
            SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ParallaxDemoBuilder.ScenePath);
            if (sceneAsset == null)
            {
                Debug.LogError("Playable scene could not be imported: " + ParallaxDemoBuilder.ScenePath);
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Scene scene = EditorSceneManager.OpenScene(ParallaxDemoBuilder.ScenePath, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            if (roots.Length == 0)
            {
                Debug.LogError("The demo opened without any root objects. Check its prefab dependency.");
                return;
            }
            Selection.activeGameObject = roots[0];
            EditorGUIUtility.PingObject(sceneAsset);
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0f, 1.5f, 2f),
                    Quaternion.Euler(18f, 0f, 0f), 5f);
            Debug.Log("TWISTED_SPACE_DEMO_OPENED: " + scene.path + " | root=" + roots[0].name +
                " | transforms=" + roots[0].GetComponentsInChildren<Transform>(true).Length);
        }

        [MenuItem(StartupMenu, false, 1)]
        private static void ToggleOpenOnStartup() => OpenOnStartup = !OpenOnStartup;

        [MenuItem(StartupMenu, true)]
        private static bool ShowOpenOnStartupState()
        {
            Menu.SetChecked(StartupMenu, OpenOnStartup);
            return true;
        }

        /// <summary>
        /// True for a never-saved scene that holds nothing but Unity's new-scene objects
        /// (camera, light, URP volume, none with children), so replacing it loses no work.
        /// </summary>
        public static bool IsBlankUntitledScene(string scenePath, GameObject[] roots)
        {
            if (!string.IsNullOrEmpty(scenePath))
                return false;
            foreach (GameObject root in roots)
            {
                bool newSceneObject = root.name == "Main Camera" || root.name == "Directional Light" ||
                    root.name == "Global Volume";
                if (!newSceneObject || root.transform.childCount > 0)
                    return false;
            }
            return true;
        }

        [InitializeOnLoadMethod]
        private static void ScheduleRequestedOpen()
        {
            if (Application.isBatchMode)
                return;
            if (File.Exists(RequestPath))
                EditorApplication.delayCall += OpenRequestedScene;
            // update, not delayCall: delayCall waits for a repaint, which a freshly started editor
            // in the background never does. The first update tick comes after Unity has set up the
            // startup scene. Until the check has run, every domain reload subscribes again.
            if (!SessionState.GetBool(StartupCheckedKey, false))
                EditorApplication.update += CheckStartupScene;
        }

        private static void OpenRequestedScene()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += OpenRequestedScene;
                return;
            }
            if (!File.Exists(RequestPath))
                return;
            File.Delete(RequestPath);
            Open();
        }

        private static void CheckStartupScene()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;
            EditorApplication.update -= CheckStartupScene;
            if (SessionState.GetBool(StartupCheckedKey, false))
                return;
            SessionState.SetBool(StartupCheckedKey, true);
            if (!OpenOnStartup || EditorApplication.isPlayingOrWillChangePlaymode ||
                SceneManager.sceneCount != 1 || !File.Exists(ParallaxDemoBuilder.ScenePath))
                return;
            Scene current = SceneManager.GetActiveScene();
            if (!current.isLoaded || !IsBlankUntitledScene(current.path, current.GetRootGameObjects()))
                return;
            EditorSceneManager.OpenScene(ParallaxDemoBuilder.ScenePath, OpenSceneMode.Single);
            Debug.Log("Opened " + ParallaxDemoBuilder.ScenePath + " in place of the blank Untitled scene the " +
                "editor started with. Turn this off in Twisted Space > Open Playable Demo On Startup.");
        }
    }
}
