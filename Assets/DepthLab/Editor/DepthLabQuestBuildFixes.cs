using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace DepthLab.Editor
{
    /// <summary>
    /// Quest (Android) player builds only; the editor scene and the desktop build are untouched.
    /// 1. Strips the XR Device Simulator. Its component is disabled, but its SimulatedDeviceLifecycleManager is
    ///    enabled: on a headset it deletes the real HMD from the Input System and adds frozen simulated
    ///    devices, so the camera ignores head movement and the controller rays stay fixed.
    /// 2. Drives the controllers from the aim pose (pointerPosition/Rotation) instead of the grip pose, so the
    ///    rays point where the controller points, as in Meta's own menus.
    /// 3. Lets each controller ray grab with Grip (trigger stays the UI click), so objects out of arm's reach can
    ///    be picked up; an interaction group gives the hand's direct grab priority over its ray.
    /// </summary>
    public sealed class DepthLabQuestBuildFixes : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || report.summary.platform != BuildTarget.Android) return;
            int removed = 0, aimed = 0, rayGrabs = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Component simulator in root.GetComponentsInChildren<XRDeviceSimulator>(true))
                    if (simulator != null) { Object.DestroyImmediate(simulator.gameObject); removed++; }
                foreach (Component manager in root.GetComponentsInChildren<SimulatedDeviceLifecycleManager>(true))
                    if (manager != null) { Object.DestroyImmediate(manager.gameObject); removed++; }
                foreach (Component manager in root.GetComponentsInChildren<SimulatedHandExpressionManager>(true))
                    if (manager != null) { Object.DestroyImmediate(manager.gameObject); removed++; }
                foreach (TrackedPoseDriver driver in root.GetComponentsInChildren<TrackedPoseDriver>(true))
                    if (UseAimPose(driver)) aimed++;
                foreach (XRRayInteractor ray in root.GetComponentsInChildren<XRRayInteractor>(true))
                    if (EnableRayGrab(ray)) rayGrabs++;
            }
            Debug.Log($"QUEST_SCENE_FIX {scene.name}: removed {removed} simulator object(s); " +
                      $"{aimed} controller(s) now follow the aim pose; {rayGrabs} ray(s) grab with Grip");
        }

        internal static bool UseAimPose(TrackedPoseDriver driver)
        {
            string position = SinglePath(driver.positionInput);
            string rotation = SinglePath(driver.rotationInput);
            if (position == null || rotation == null || !position.StartsWith("<XRController>") ||
                !position.EndsWith("/devicePosition") || !rotation.EndsWith("/deviceRotation"))
                return false;
            driver.positionInput = new InputActionProperty(new InputAction("Position", InputActionType.Value,
                position.Replace("/devicePosition", "/pointerPosition"), expectedControlType: "Vector3"));
            driver.rotationInput = new InputActionProperty(new InputAction("Rotation", InputActionType.Value,
                rotation.Replace("/deviceRotation", "/pointerRotation"), expectedControlType: "Quaternion"));
            return true;
        }

        internal static bool EnableRayGrab(XRRayInteractor ray)
        {
            Transform hand = ray.transform.parent;
            if (hand == null || (hand.name != "Left Controller" && hand.name != "Right Controller")) return false;
            XRDirectInteractor direct = hand.GetComponentInChildren<XRDirectInteractor>(true);
            if (direct == null) return false;
            string device = "<XRController>{" + (hand.name.StartsWith("Left") ? "LeftHand" : "RightHand") + "}";
            ray.interactionLayers = direct.interactionLayers;
            ray.selectInput = new XRInputButtonReader
            {
                inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction,
                inputActionPerformed = new InputAction("Grab", InputActionType.Button, device + "/gripPressed"),
                inputActionValue = new InputAction("Grab Value", InputActionType.Value, device + "/grip")
            };
            // Keep the object where the ray caught it; the thumbsticks stay locomotion, never push/pull the object.
            ray.useForceGrab = false;
            ray.manipulateAttachTransform = false;
            XRInteractionGroup group = hand.GetComponent<XRInteractionGroup>();
            if (group == null) group = hand.gameObject.AddComponent<XRInteractionGroup>();
            group.interactionManager = direct.interactionManager;
            group.startingGroupMembers = new List<Object> { direct, ray };
            return true;
        }

        private static string SinglePath(InputActionProperty property)
        {
            InputAction action = property.action;
            return action != null && action.bindings.Count == 1 ? action.bindings[0].path : null;
        }
    }
}
