using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// The area's ambience as ambient sound effects, not as music: each given clip (1–4 s) plays once, at a random
    /// spot a few metres around the listener, with a little pitch and level variation, every
    /// <see cref="intervalSeconds"/>; the same clip never plays twice in a row and nothing is ever looped.
    /// Playtest (round 3): a short clip looped for half a minute and then silent for another was tiring, so there is
    /// neither a loop nor a long gap any more. The music slider sets the level. The old music bed source is muted.
    /// </summary>
    public sealed class DepthLabSoundscape : MonoBehaviour
    {
        public DepthLabApp app;
        [Header("Ambient one-shots per area")]
        public AudioClip[] laboratoryAmbience = new AudioClip[0];
        public AudioClip[] forestAmbience = new AudioClip[0];
        public AudioClip[] illusionAmbience = new AudioClip[0];
        public AudioClip[] opticsAmbience = new AudioClip[0];
        [Tooltip("While the Absurd Annex runs; empty uses the laboratory set.")]
        public AudioClip[] annexAmbience = new AudioClip[0];
        [Tooltip("Seconds from the start of one sound to the start of the next (random within the range).")]
        public Vector2 intervalSeconds = new Vector2(2.5f, 6.5f);
        [Tooltip("Distance of each sound from the listener, metres (random within the range).")]
        public Vector2 distance = new Vector2(3f, 8f);
        [Range(0f, 1f)] public float volume = .55f;
        [Range(0f, .3f)] public float pitchJitter = .08f;

        [HideInInspector] public AudioClip laboratoryMusic, forestMusic, illusionMusic, opticsMusic, annexMusic;

        private const int Voices = 3;
        private readonly AudioSource[] voices = new AudioSource[Voices];
        private AudioClip[] current;
        private AudioClip last;
        private int nextVoice;
        private float next;

        /// <summary>The clip set of the area the player is in now.</summary>
        public AudioClip[] CurrentSet => current;
        /// <summary>Clip of the most recent ambient sound (review and tests).</summary>
        public AudioClip LastPlayed => last;
        public int PlayedCount { get; private set; }

        private void OnEnable()
        {
            next = Time.unscaledTime + Random.Range(.5f, 1.5f);
        }

        private void EnsureVoices()
        {
            if (voices[0] != null) return;
            for (int i = 0; i < Voices; i++)
            {
                var node = new GameObject("Ambient Voice " + i);
                node.transform.SetParent(transform, false);
                AudioSource source = node.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = .85f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 2f;
                source.maxDistance = 22f;
                source.dopplerLevel = 0f;
                voices[i] = source;
            }
        }

        private AudioClip[] Requested()
        {
            if (app.ActiveActivity is Absurd.AbsurdAnnex && annexAmbience != null && annexAmbience.Length > 0)
                return annexAmbience;
            switch (app.ActiveChapter)
            {
                case 1: return forestAmbience;
                case 2: return illusionAmbience;
                case 3: return opticsAmbience;
                default: return laboratoryAmbience;
            }
        }

        private void Update()
        {
            if (app == null) return;
            // The old music bed (a looped source on the app) stays silent: ambience is one-shots now.
            AudioSource bed = app.musicAudio;
            if (bed != null && (bed.isPlaying || bed.loop))
            {
                bed.loop = false;
                bed.Stop();
            }
            EnsureVoices();
            AudioClip[] requested = Requested();
            if (requested != current)
            {
                current = requested;
                next = Mathf.Min(next, Time.unscaledTime + Random.Range(.4f, 1.2f));
            }
            if (app.IsPaused || AudioListener.pause || current == null || current.Length == 0) return;
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Random.Range(intervalSeconds.x, Mathf.Max(intervalSeconds.x, intervalSeconds.y));
            PlayOne();
        }

        private void PlayOne()
        {
            AudioClip clip = Pick();
            if (clip == null) return;
            Transform listener = app.headCamera != null ? app.Head : transform;
            Vector2 around = Random.insideUnitCircle.normalized * Random.Range(distance.x, Mathf.Max(distance.x, distance.y));
            AudioSource source = voices[nextVoice];
            nextVoice = (nextVoice + 1) % Voices;
            source.transform.position = listener.position + new Vector3(around.x, Random.Range(-.5f, 2f), around.y);
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            float level = app.settings != null ? app.settings.music : .6f;
            source.volume = Mathf.Clamp01(volume * level * Random.Range(.7f, 1f));
            source.clip = clip;
            source.Play();
            last = clip;
            PlayedCount++;
        }

        private AudioClip Pick()
        {
            if (current.Length == 1) return current[0];
            for (int attempt = 0; attempt < 6; attempt++)
            {
                AudioClip clip = current[Random.Range(0, current.Length)];
                if (clip != null && clip != last) return clip;
            }
            return current[Random.Range(0, current.Length)];
        }
    }
}
