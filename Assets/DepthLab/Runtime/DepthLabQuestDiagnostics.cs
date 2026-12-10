using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace DepthLab
{
    /// <summary>
    /// Android player only (does nothing in the editor or on desktop). Writes depthlab-quest-log.txt to the app's
    /// files folder (Android/data/com.depthlab.vamr/files, readable over USB file transfer), because the headset
    /// may not offer adb: XR state, Input System and XR devices, head/controller poses, warnings and errors.
    /// </summary>
    public sealed class DepthLabQuestDiagnostics : MonoBehaviour
    {
        private const int MaxLines = 1500;
        // Log callbacks arrive on other threads, where UnityEngine.Time may not be read.
        private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
        private static readonly float[] SnapshotTimes = { 2f, 6f, 15f, 30f, 60f, 120f, 240f, 480f };
        private readonly List<UnityEngine.XR.InputDevice> xrDevices = new List<UnityEngine.XR.InputDevice>();
        private readonly HashSet<string> seenMessages = new HashSet<string>();
        private string path;
        private int lines, nextSnapshot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (Application.isEditor || Application.platform != RuntimePlatform.Android) return;
            var host = new GameObject("DepthLab Quest Diagnostics");
            DontDestroyOnLoad(host);
            host.AddComponent<DepthLabQuestDiagnostics>();
        }

        private void Awake()
        {
            try
            {
                path = Path.Combine(Application.persistentDataPath, "depthlab-quest-log.txt");
                if (File.Exists(path)) File.Copy(path, path + ".prev", true);
                File.WriteAllText(path, "");
            }
            catch (Exception) { path = null; }
            Write($"start {DateTime.Now:yyyy-MM-dd HH:mm:ss} | {SystemInfo.deviceModel} | {SystemInfo.operatingSystem} | " +
                  $"app {Application.version} | unity {Application.unityVersion}");
            Application.logMessageReceivedThreaded += OnLog;
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private void OnDestroy()
        {
            Application.logMessageReceivedThreaded -= OnLog;
            InputSystem.onDeviceChange -= OnDeviceChange;
        }

        private void Update()
        {
            if (nextSnapshot >= SnapshotTimes.Length || Time.realtimeSinceStartup < SnapshotTimes[nextSnapshot]) return;
            nextSnapshot++;
            try { Snapshot(); }
            catch (Exception e) { Write("snapshot failed: " + e.Message); }
        }

        private void Snapshot()
        {
            var text = new StringBuilder();
            text.Append($"--- snapshot t={Time.realtimeSinceStartup:F0}s | xr device '{XRSettings.loadedDeviceName}' " +
                        $"active={XRSettings.isDeviceActive} DepthLabInput.IsXRActive={DepthLabInput.IsXRActive}\n");
            foreach (UnityEngine.InputSystem.InputDevice device in InputSystem.devices)
                text.Append($"  input: {device.name} | layout {device.layout} | usages [{string.Join(",", device.usages)}] | enabled {device.enabled}\n");
            InputDevices.GetDevices(xrDevices);
            foreach (UnityEngine.XR.InputDevice device in xrDevices)
            {
                device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked);
                device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 stick);
                text.Append($"  xr: {device.name} | {device.characteristics} | tracked {tracked} | stick {stick:F2}\n");
            }
            DepthLabApp app = DepthLabApp.Instance;
            if (app != null && app.headCamera != null)
            {
                Transform head = app.headCamera.transform;
                text.Append($"  head local {head.localPosition:F2} {head.localEulerAngles:F0} | " +
                            $"playing {app.IsPlaying} tutorial {app.IsTutorial} freeRoam {app.IsFreeRoam} paused {app.IsPaused}\n");
                if (app.PlayerRoot != null)
                    foreach (Transform t in app.PlayerRoot.GetComponentsInChildren<Transform>(false))
                        if (t.name == "Left Controller" || t.name == "Right Controller")
                            text.Append($"  {t.name} local {t.localPosition:F2} {t.localEulerAngles:F0}\n");
            }
            Write(text.ToString().TrimEnd('\n'));
        }

        private void OnDeviceChange(UnityEngine.InputSystem.InputDevice device, InputDeviceChange change)
        {
            Write($"device {change}: {device.name} | layout {device.layout} | usages [{string.Join(",", device.usages)}]");
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Log) return;
            string key = type + message;
            lock (seenMessages)
            {
                if (seenMessages.Count > 300 || !seenMessages.Add(key)) return;
            }
            string trace = type == LogType.Exception && stackTrace != null ? "\n    " + stackTrace.Trim().Replace("\n", "\n    ") : "";
            Write($"{type}: {message}{trace}");
        }

        private void Write(string line)
        {
            if (path == null) return;
            lock (xrDevices)
            {
                if (lines >= MaxLines) return;
                lines += 1;
                try { File.AppendAllText(path, $"[{Clock.Elapsed.TotalSeconds,7:F1}] {line}\n"); }
                catch (Exception) { path = null; }
            }
        }
    }
}
