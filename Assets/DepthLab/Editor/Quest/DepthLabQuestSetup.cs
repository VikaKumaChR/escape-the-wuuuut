using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace DepthLab.Editor
{
    /// <summary>
    /// Meta Quest 3, step 2 (dev plan T06): OpenXR on Android with the Meta Quest feature and the Touch controller
    /// profiles, multiview rendering, Vulkan, ASTC, API 32+, ARM64 / IL2CPP; then an APK build. Windows (the desktop
    /// preview) keeps no XR loader, so the editor and the desktop build behave as before.
    /// </summary>
    public static class DepthLabQuestSetup
    {
        public const string PackageId = "com.depthlab.vamr";
        public const string ApkPath = "Builds/Quest/DepthLab-Quest.apk";
        private const string GeneralSettingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
        private const string OpenXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";

        [MenuItem("DEPTHLAB/Quest/2. Configure for Meta Quest")]
        public static void ConfigureMenu() => Configure();

        [MenuItem("DEPTHLAB/Quest/3. Build Quest APK")]
        public static void BuildMenu() => Build(false);

        /// <summary>-executeMethod entry: configure only.</summary>
        public static void ConfigureBatch()
        {
            Configure();
            AssetDatabase.SaveAssets();
        }

        /// <summary>-executeMethod entry (run with -buildTarget Android): configure, build, back to Windows.</summary>
        public static void BuildBatch()
        {
            Configure();
            AssetDatabase.SaveAssets();
            bool ok = Build(true);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void Configure()
        {
            // XR Plug-in Management: OpenXR for Android only, started with the app.
            XRGeneralSettingsPerBuildTarget perTarget = GeneralSettings();
            if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            XRGeneralSettings android = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            android.InitManagerOnStart = true;
            XRManagerSettings manager = android.Manager;
            if (!manager.activeLoaders.Any(l => l != null && l.GetType().FullName == OpenXRLoader) &&
                !XRPackageMetadataStore.AssignLoader(manager, OpenXRLoader, BuildTargetGroup.Android))
                throw new InvalidOperationException("Could not assign the OpenXR loader for Android.");
            EditorUtility.SetDirty(android);
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(perTarget);

            // OpenXR: Meta Quest support, Touch / Touch Plus / Touch Pro controllers, multiview.
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            OpenXRSettings openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            Enable<MetaQuestFeature>(openxr);
            Enable<OculusTouchControllerProfile>(openxr);
            Enable<MetaQuestTouchPlusControllerProfile>(openxr);
            Enable<MetaQuestTouchProControllerProfile>(openxr);
            openxr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            EditorUtility.SetDirty(openxr);

            // Android player settings for Quest.
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            Debug.Log("QUEST_SETUP: OpenXR on Android with Meta Quest support, Touch profiles, multiview; " +
                      PackageId + ", API " + (int)PlayerSettings.Android.minSdkVersion + "-" +
                      (int)PlayerSettings.Android.targetSdkVersion + ", Vulkan, ASTC, IL2CPP ARM64.");
        }

        private static void Enable<T>(OpenXRSettings settings) where T : UnityEngine.XR.OpenXR.Features.OpenXRFeature
        {
            T feature = settings.GetFeature<T>();
            if (feature == null) throw new InvalidOperationException("OpenXR feature missing: " + typeof(T).Name);
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }

        private static XRGeneralSettingsPerBuildTarget GeneralSettings()
        {
            if (EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,
                    out XRGeneralSettingsPerBuildTarget found) && found != null)
                return found;
            string guid = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget").FirstOrDefault();
            found = guid != null
                ? AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(guid))
                : null;
            if (found == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(GeneralSettingsPath));
                found = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(found, GeneralSettingsPath);
                AssetDatabase.SaveAssets();
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, found, true);
            return found;
        }

        public static bool Build(bool backToWindows)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log("QUEST_BUILD: " + summary.result + ", " + (summary.totalSize / (1024f * 1024f)).ToString("F0") +
                      " MB, " + summary.totalErrors + " errors, " + summary.totalWarnings + " warnings, " +
                      summary.totalTime.TotalMinutes.ToString("F1") + " min -> " + Path.GetFullPath(ApkPath));
            foreach (BuildStep step in report.steps)
            foreach (BuildStepMessage message in step.messages)
                if (message.type == LogType.Error || message.type == LogType.Exception)
                    Debug.Log("QUEST_BUILD_ERROR [" + step.name + "] " + message.content);
            if (backToWindows)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            return summary.result == BuildResult.Succeeded;
        }
    }
}
