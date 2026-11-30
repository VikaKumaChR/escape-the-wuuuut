using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>One CSV row. Unused numeric cells stay NaN and are written empty.</summary>
    public struct AbsurdEvent
    {
        public string name, target, inputMode, response;
        public float distance, scaleRatio, mass, visualAngle, speed, line, lookDot, errorDeg, rtMs;
        public int inView;

        public AbsurdEvent(string name, string target = null)
        {
            this.name = name;
            this.target = target;
            inputMode = response = null;
            distance = scaleRatio = mass = visualAngle = speed = line = lookDot = errorDeg = rtMs = float.NaN;
            inView = -1;
        }
    }

    /// <summary>Desktop launch overrides (Quest has no command line, so the portal console sets the same values).</summary>
    public static class AbsurdLaunchOptions
    {
        private static string[] args;

        public static bool TryGet(string name, out string value)
        {
            value = null;
            if (args == null)
            {
                try { args = Environment.GetCommandLineArgs(); }
                catch (Exception) { args = new string[0]; }
            }
            for (int i = 0; i < args.Length; i++)
            {
                if (!string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) continue;
                value = i + 1 < args.Length && !args[i + 1].StartsWith("-", StringComparison.Ordinal)
                    ? args[i + 1] : string.Empty;
                return true;
            }
            return false;
        }

        /// <summary>Returns null when absent or unrecognised, otherwise whether the value equals <paramref name="onValue"/>.</summary>
        public static bool? Choice(string name, string onValue, string offValue)
        {
            if (!TryGet(name, out string value)) return null;
            if (string.Equals(value, onValue, StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(value, offValue, StringComparison.OrdinalIgnoreCase)) return false;
            Debug.LogWarning("Ignoring " + name + " '" + value + "'; expected " + onValue + " or " + offValue + ".");
            return null;
        }
    }

    /// <summary>
    /// Lightweight behavioural log: one UTF-8 CSV per annex visit, 10 Hz pose rows plus event rows,
    /// buffered writes with a flush every 2 s. Row building reuses one StringBuilder and char buffer.
    /// </summary>
    public sealed class AbsurdTelemetry
    {
        public const string ParticipantKey = "DepthLab.Absurd.Participant";
        public const string FolderName = "DepthLabTelemetry";
        public const float PoseInterval = .1f;
        public const float FlushInterval = 2f;

        public static readonly string[] Columns =
        {
            "session_id", "participant_id", "modality", "texture_cue", "tutor_tone", "t_s", "frame", "room",
            "event", "target", "distance_m", "scale_ratio", "mass_kg", "visual_angle_deg", "speed_mps", "line_m",
            "input_mode", "look_dot", "in_view", "response", "error_deg", "rt_ms",
            "head_x", "head_y", "head_z", "head_yaw", "head_pitch", "head_speed_dps", "frame_ms", "frame_ms_max"
        };

        public bool IsXR;
        public bool PixelTextures = true;
        public bool AbsurdTone = true;
        public string Room = "lobby";

        public bool Recording => writer != null;
        public string FilePath { get; private set; }
        public string SessionId { get; private set; }
        public string Participant { get; private set; }

        private static bool launchApplied;
        private readonly StringBuilder row = new StringBuilder(512);
        private char[] chars = new char[1024];
        private StreamWriter writer;
        private float startTime, lastPose, lastFlush;
        private Vector3 headPosition;
        private Quaternion headRotation = Quaternion.identity, windowRotation = Quaternion.identity;
        private bool hasWindowRotation, warned;
        private float headSpeed = float.NaN, frameMs = float.NaN, frameSum, frameMax;
        private int frameCount;

        public static int StoredParticipant
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(ParticipantKey, 1), 1, 999);
            set
            {
                PlayerPrefs.SetInt(ParticipantKey, Mathf.Clamp(value, 1, 999));
                PlayerPrefs.Save();
            }
        }

        public static string FormatParticipant(int number)
        {
            return "P" + Mathf.Clamp(number, 0, 999).ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>Applies "-participant 7" (or P07) once per launch, then PlayerPrefs is the single source of truth.</summary>
        public static void ApplyLaunchParticipant()
        {
            if (launchApplied) return;
            launchApplied = true;
            if (!AbsurdLaunchOptions.TryGet("-participant", out string value)) return;
            string digits = value.TrimStart('P', 'p');
            if (int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                StoredParticipant = number;
            else
                Debug.LogWarning("Ignoring -participant '" + value + "'; use a number such as 7 or P07.");
        }

        public bool Begin(string participant)
        {
            End();
            Participant = AbsurdCsv.SanitizeFileToken(participant);
            warned = false;
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, FolderName);
                Directory.CreateDirectory(folder);
                string stem = Participant + "_" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                FileStream stream = null;
                for (int i = 0; i < 100 && stream == null; i++)
                {
                    string id = i == 0 ? stem : stem + "_" + i.ToString(CultureInfo.InvariantCulture);
                    string path = Path.Combine(folder, id + ".csv");
                    if (File.Exists(path)) continue;
                    try
                    {
                        stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 65536);
                        SessionId = id;
                        FilePath = path;
                    }
                    catch (IOException) when (File.Exists(path))
                    {
                    }
                }
                if (stream == null) throw new IOException("No free telemetry file name for " + stem);
                writer = new StreamWriter(stream, new UTF8Encoding(false), 65536) { NewLine = "\n" };
                writer.Write(string.Join(",", Columns));
                writer.Write('\n');
                writer.Flush();
            }
            catch (Exception exception)
            {
                Fail(exception);
                return false;
            }
            startTime = lastPose = lastFlush = Time.unscaledTime;
            hasWindowRotation = false;
            headSpeed = float.NaN;
            ResetWindow();
            return true;
        }

        public void End()
        {
            if (writer == null) return;
            try
            {
                writer.Flush();
                writer.Dispose();
            }
            catch (Exception exception)
            {
                Warn(exception);
            }
            writer = null;
        }

        public void Flush()
        {
            if (writer == null) return;
            try
            {
                writer.Flush();
                lastFlush = Time.unscaledTime;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        /// <summary>Call once per frame with the annex-local head pose. Writes a pose row every 100 ms unless paused.</summary>
        public void Tick(Vector3 localHeadPosition, Quaternion localHeadRotation, bool paused)
        {
            headPosition = localHeadPosition;
            headRotation = localHeadRotation;
            if (writer == null) return;
            float now = Time.unscaledTime;
            frameMs = Time.unscaledDeltaTime * 1000f;
            if (paused)
            {
                ResetWindow();
                hasWindowRotation = false;
                lastPose = now;
            }
            else
            {
                frameSum += frameMs;
                frameCount++;
                if (frameMs > frameMax) frameMax = frameMs;
                float elapsed = now - lastPose;
                if (elapsed >= PoseInterval)
                {
                    headSpeed = hasWindowRotation ? Quaternion.Angle(windowRotation, headRotation) / elapsed : float.NaN;
                    windowRotation = headRotation;
                    hasWindowRotation = true;
                    AppendContext("pose", null);
                    for (int i = 0; i < 12; i++) row.Append(',');
                    AppendHead(frameCount > 0 ? frameSum / frameCount : float.NaN, frameMax);
                    Commit();
                    ResetWindow();
                    lastPose = now;
                }
            }
            if (writer != null && now - lastFlush >= FlushInterval) Flush();
        }

        public void Log(in AbsurdEvent e)
        {
            if (writer == null || string.IsNullOrEmpty(e.name)) return;
            AppendContext(e.name, e.target);
            Cell(e.distance);
            Cell(e.scaleRatio);
            Cell(e.mass);
            Cell(e.visualAngle);
            Cell(e.speed);
            Cell(e.line);
            Cell(e.inputMode);
            Cell(e.lookDot);
            if (e.inView >= 0) row.Append(e.inView > 0 ? '1' : '0');
            row.Append(',');
            Cell(e.response);
            Cell(e.errorDeg);
            Cell(e.rtMs);
            AppendHead(frameMs, float.NaN);
            Commit();
        }

        private void AppendContext(string eventName, string target)
        {
            row.Clear();
            Cell(SessionId);
            Cell(Participant);
            row.Append(IsXR ? "vr_6dof" : "desktop_2d").Append(',');
            row.Append(PixelTextures ? "pixel" : "flat").Append(',');
            row.Append(AbsurdTone ? "absurd" : "neutral").Append(',');
            Cell(Time.unscaledTime - startTime);
            AbsurdCsv.AppendInt(row, Time.frameCount);
            row.Append(',');
            Cell(Room);
            Cell(eventName);
            Cell(target);
        }

        private void AppendHead(float frame, float frameMaximum)
        {
            Vector3 forward = headRotation * Vector3.forward;
            Cell(headPosition.x);
            Cell(headPosition.y);
            Cell(headPosition.z);
            Cell(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg);
            Cell(Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg);
            Cell(headSpeed);
            Cell(frame);
            AbsurdCsv.AppendFixed3(row, frameMaximum);
            row.Append('\n');
        }

        private void Cell(float value)
        {
            AbsurdCsv.AppendFixed3(row, value);
            row.Append(',');
        }

        private void Cell(string value)
        {
            AbsurdCsv.AppendEscaped(row, value);
            row.Append(',');
        }

        private void Commit()
        {
            int length = row.Length;
            if (chars.Length < length) chars = new char[Mathf.NextPowerOfTwo(length)];
            row.CopyTo(0, chars, 0, length);
            try
            {
                writer.Write(chars, 0, length);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private void ResetWindow()
        {
            frameSum = frameMax = 0f;
            frameCount = 0;
        }

        private void Fail(Exception exception)
        {
            Warn(exception);
            try
            {
                if (writer != null) writer.Dispose();
            }
            catch (Exception)
            {
            }
            writer = null;
        }

        private void Warn(Exception exception)
        {
            if (warned) return;
            warned = true;
            Debug.LogWarning("DepthLab telemetry stopped recording: " + exception.Message);
        }
    }
}
