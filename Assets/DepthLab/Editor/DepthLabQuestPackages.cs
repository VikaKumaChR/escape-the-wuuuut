using System;
using System.Threading;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace DepthLab.Editor
{
    /// <summary>
    /// Meta Quest 3, step 1 (dev plan T06): adds OpenXR, which brings XR Plug-in Management with it, at the version
    /// the Package Manager picks for this editor. The Quest settings themselves live in DepthLabQuestSetup, which only
    /// compiles once OpenXR is in the project.
    /// </summary>
    public static class DepthLabQuestPackages
    {
        private static readonly string[] Packages = { "com.unity.xr.openxr" };

        [MenuItem("DEPTHLAB/Quest/1. Add OpenXR Packages")]
        public static void AddMenu() => Add();

        /// <summary>-executeMethod entry (batch mode): blocks until the Package Manager is done.</summary>
        public static void AddBatch()
        {
            if (!Add()) EditorApplication.Exit(1);
        }

        private static bool Add()
        {
            foreach (string id in Packages)
            {
                AddRequest request = Client.Add(id);
                DateTime deadline = DateTime.UtcNow.AddMinutes(10);
                while (!request.IsCompleted && DateTime.UtcNow < deadline) Thread.Sleep(200);
                if (request.Status == StatusCode.Success)
                    Debug.Log("QUEST_PACKAGES: added " + request.Result.packageId);
                else
                {
                    Debug.LogError("QUEST_PACKAGES: could not add " + id + ": " +
                                   (request.IsCompleted ? request.Error?.message : "timed out"));
                    return false;
                }
            }
            return true;
        }
    }
}
