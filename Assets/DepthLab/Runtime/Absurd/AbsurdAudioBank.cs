using System;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// The given sound files (the project's Sounds folder and the [VAMR-BaseResource] Minecraft pack) mapped to game
    /// events. Lives at Resources/AbsurdAudioBank.asset; a missing bank or empty slot falls back to the old procedural
    /// one-shots for the original kinds and to silence for the new ones, so nothing breaks without it.
    /// </summary>
    [CreateAssetMenu(menuName = "DepthLab/Absurd Audio Bank", fileName = ResourcePath)]
    public sealed class AbsurdAudioBank : ScriptableObject
    {
        public const string ResourcePath = "AbsurdAudioBank";

        [Serializable]
        public struct Entry
        {
            public SfxKind kind;
            [Tooltip("One is picked at random per play.")]
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume;
        }

        public Entry[] entries = Array.Empty<Entry>();

        [Header("Ambience beds (2D, looped, streamed)")]
        public AudioClip hubBed;
        public AudioClip labBed;
        public AudioClip annexBed;

        [Header("Ambient one-shots (3D, random interval)")]
        public AudioClip[] hubOneShots = Array.Empty<AudioClip>();
        public AudioClip[] annexOneShots = Array.Empty<AudioClip>();

        private static AbsurdAudioBank cached;
        private static bool loaded;

        public static AbsurdAudioBank Current
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    cached = Resources.Load<AbsurdAudioBank>(ResourcePath);
                }
                return cached;
            }
        }

        /// <summary>A clip for the event and its mix volume; false when the bank has nothing for it.</summary>
        public bool TryPick(SfxKind kind, out AudioClip clip, out float volume)
        {
            clip = null;
            volume = 1f;
            if (entries == null) return false;
            foreach (Entry entry in entries)
            {
                if (entry.kind != kind || entry.clips == null || entry.clips.Length == 0) continue;
                clip = entry.clips[UnityEngine.Random.Range(0, entry.clips.Length)];
                volume = entry.volume > 0f ? entry.volume : 1f;
                return clip != null;
            }
            return false;
        }

        public static AudioClip PickOne(AudioClip[] clips)
        {
            return clips == null || clips.Length == 0 ? null : clips[UnityEngine.Random.Range(0, clips.Length)];
        }
    }
}
