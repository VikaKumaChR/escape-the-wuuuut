using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>Game events with a sound. The first eight also have a procedural fallback; keep the order (CSV-free).</summary>
    public enum SfxKind
    {
        Thud, Click, Whoosh, Tick, Plop, Chime, Buzz, Quack,
        Explosion, Fuse, Gunshot, Hit, Grunt, Clank, Servo, UiClick, UiToggle, UiAlert, UiEnter,
        // Round 3: picking something up, a statue blowing apart, clearing, a rejected answer, water, the guard's
        // last-hit and knocked-down voices.
        Pickup, StatueBlast, Success, Fail, Splash, Hurt, Hitdown
    }

    /// <summary>
    /// One-shots on a few pooled 3D voices. Clips come from the AbsurdAudioBank (the given sound files); the first
    /// eight kinds fall back to small procedural clips when the bank has no entry, the rest stay silent.
    /// </summary>
    public sealed class AbsurdSfx
    {
        private const int Rate = 22050;
        private const int ProceduralKinds = 8;
        private static AudioClip[] clips;
        private readonly AudioSource[] voices;
        private readonly DepthLabApp app;
        private int next;

        public AbsurdSfx(Transform parent, DepthLabApp app, int voiceCount = 4)
        {
            this.app = app;
            voices = new AudioSource[Mathf.Max(1, voiceCount)];
            for (int i = 0; i < voices.Length; i++)
            {
                GameObject voice = new GameObject("Absurd Sfx Voice " + i);
                voice.transform.SetParent(parent, false);
                AudioSource source = voice.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 1f;
                source.maxDistance = 25f;
                source.dopplerLevel = 0f;
                voices[i] = source;
            }
        }

        public void Play(SfxKind kind, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            AbsurdAudioBank bank = AbsurdAudioBank.Current;
            AudioClip clip;
            if (bank != null && bank.TryPick(kind, out AudioClip given, out float mix))
            {
                clip = given;
                volume *= mix;
            }
            else clip = Clip(kind);
            PlayClip(clip, position, volume, pitch);
        }

        /// <summary>One given clip at a point (a gun's own shot sound), through the same voices and SFX volume.</summary>
        public void PlayClip(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            AudioSource source = voices[next];
            next = (next + 1) % voices.Length;
            if (source == null) return;
            float sfx = app != null && app.settings != null ? app.settings.sfx : .7f;
            source.transform.position = position;
            source.pitch = Mathf.Clamp(pitch, .25f, 3f);
            source.volume = Mathf.Clamp01(volume * sfx);
            source.clip = clip;
            source.Play();
        }

        public void StopAll()
        {
            foreach (AudioSource voice in voices)
                if (voice != null) voice.Stop();
        }

        public static AudioClip Clip(SfxKind kind)
        {
            if (clips == null) clips = new AudioClip[ProceduralKinds];
            int index = (int)kind;
            if (index < 0 || index >= clips.Length) return null;
            if (clips[index] == null) clips[index] = Build(kind);
            return clips[index];
        }

        private static float Length(SfxKind kind)
        {
            switch (kind)
            {
                case SfxKind.Thud: return .28f;
                case SfxKind.Click: return .05f;
                case SfxKind.Whoosh: return .45f;
                case SfxKind.Tick: return .03f;
                case SfxKind.Plop: return .18f;
                case SfxKind.Chime: return .9f;
                case SfxKind.Buzz: return .35f;
                default: return .3f;
            }
        }

        private static AudioClip Build(SfxKind kind)
        {
            float seconds = Length(kind);
            int count = Mathf.CeilToInt(seconds * Rate);
            float[] data = new float[count];
            uint seed = 0x9E3779B9u ^ (uint)kind;
            float phase = 0f, low = 0f;
            const float Tau = 2f * Mathf.PI;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float u = t / seconds;
                seed = seed * 1664525u + 1013904223u;
                float noise = (seed >> 9) / 4194304f - 1f;
                float sample;
                switch (kind)
                {
                    case SfxKind.Thud:
                        phase += Tau * Mathf.Lerp(95f, 45f, u) / Rate;
                        sample = (Mathf.Sin(phase) * .9f + noise * .35f * Mathf.Exp(-t * 60f)) * Mathf.Exp(-t * 14f);
                        break;
                    case SfxKind.Click:
                        phase += Tau * 1800f / Rate;
                        sample = (Mathf.Sin(phase) * .6f + noise * .4f) * Mathf.Exp(-t * 120f);
                        break;
                    case SfxKind.Whoosh:
                        float swell = Mathf.Sin(u * Mathf.PI);
                        low += (noise - low) * Mathf.Lerp(.05f, .35f, swell);
                        sample = low * swell * 1.6f;
                        break;
                    case SfxKind.Tick:
                        phase += Tau * 3200f / Rate;
                        sample = Mathf.Sin(phase) * Mathf.Exp(-t * 180f);
                        break;
                    case SfxKind.Plop:
                        phase += Tau * Mathf.Lerp(620f, 180f, Mathf.Sqrt(u)) / Rate;
                        sample = Mathf.Sin(phase) * Mathf.Exp(-t * 22f);
                        break;
                    case SfxKind.Chime:
                        sample = (Mathf.Sin(Tau * 880f * t) + .6f * Mathf.Sin(Tau * 1320f * t) +
                                  .35f * Mathf.Sin(Tau * 1760f * t)) * .45f * Mathf.Exp(-t * 4f);
                        break;
                    case SfxKind.Buzz:
                        phase += 110f / Rate;
                        sample = (phase % 1f < .5f ? .5f : -.5f) * Mathf.Exp(-t * 4f);
                        break;
                    default:
                        phase += Mathf.Lerp(330f, 240f, u) / Rate;
                        float saw = 2f * (phase % 1f) - 1f;
                        sample = saw * (.6f + .4f * Mathf.Sin(Tau * 18f * t)) *
                                 Mathf.Sin(Mathf.Min(1f, u * 6f) * Mathf.PI * .5f) * Mathf.Exp(-t * 6f) * .7f;
                        break;
                }
                float attack = Mathf.Clamp01(i / (Rate * .002f));
                data[i] = Mathf.Clamp(sample * attack, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("Absurd " + kind, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
