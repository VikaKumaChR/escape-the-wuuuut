using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.SceneTemplate;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwistedSpace.Editor
{
    /// <summary>
    /// New scenes start with fog off. URP's "Outdoors (URP)" scene template (Standard.scenetemplate)
    /// turns on a pale exponential fog that washes out every scene made from it. Only the starting
    /// value changes: fog can still be switched on per scene under Window > Rendering > Lighting > Environment.
    /// </summary>
    [InitializeOnLoad]
    public static class NewSceneDefaults
    {
        static NewSceneDefaults()
        {
            EditorSceneManager.newSceneCreated += (scene, setup, mode) => TurnOffFog(scene);
            SceneTemplateService.newSceneTemplateInstantiated += (template, scene, sceneAsset, additive) =>
            {
                if (!TurnOffFog(scene))
                    return;
                // A template with cloned dependencies has already saved the scene, still with its fog.
                if (!string.IsNullOrEmpty(scene.path))
                    EditorSceneManager.SaveScene(scene);
                Debug.Log("Fog is off in the new scene (the \"" + template.templateName + "\" template turns it on). " +
                    "Switch it back on under Window > Rendering > Lighting > Environment if this scene needs it.");
            };
        }

        /// <summary>Switches fog off in a loaded scene and marks it dirty. Returns true if fog was on.</summary>
        public static bool TurnOffFog(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return false;
            // RenderSettings always address the active scene.
            Scene active = SceneManager.GetActiveScene();
            bool borrowActive = active != scene;
            if (borrowActive && !SceneManager.SetActiveScene(scene))
                return false;
            bool wasOn = RenderSettings.fog;
            if (wasOn)
            {
                RenderSettings.fog = false;
                EditorSceneManager.MarkSceneDirty(scene);
            }
            if (borrowActive)
                SceneManager.SetActiveScene(active);
            return wasOn;
        }
    }
}
