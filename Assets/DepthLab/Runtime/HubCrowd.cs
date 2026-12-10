using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// The hub's people. Before the annex is cleared they keep the hub busy (the robot and the militia soldier fight,
    /// soldiers cheer, patrol, salute and chat). Once <see cref="HubParty.Cleared"/> is set, the next time the hub is
    /// shown everybody (fighters included, plus the off-duty annex guard) stands on the stage and dances, and a beat
    /// built from the pack's note sounds plays from the stage for <see cref="beatSeconds"/> after each arrival.
    /// No collider is involved and the player is never moved.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HubCrowd : MonoBehaviour
    {
        public static float Bpm = 116f;
        private static float partyStart;

        public HubDancer[] dancers = new HubDancer[0];
        [Tooltip("Stage spots (position and facing); the fighters take the first two.")]
        public Transform[] stageSlots = new Transform[0];
        public LobbyBrawl brawl;
        [Tooltip("The brawl soldier's fight pose, switched off while he dances.")]
        public Behaviour brawlPose;
        [Tooltip("The brawl soldier's dancer (disabled until the party).")]
        public HubDancer brawlDancer;
        [Tooltip("Only shown during the party (the off-duty guard, stage lights).")]
        public GameObject partyOnly;
        public AudioSource beatSource;
        public AudioClip kick, tick;
        public AudioClip[] melody = new AudioClip[0];
        [Range(10f, 300f)] public float beatSeconds = 75f;
        [Range(0f, 1f)] public float beatVolume = .45f;

        private static readonly float[] Scale = { 1f, 1.122f, 1.26f, 1.498f, 1.682f, 2f };
        private static readonly int[] Tune = { 0, 2, 3, 2, 4, 3, 2, 1, 0, 2, 3, 5, 4, 3, 2, 3 };
        private bool partying;
        private AudioSource[] voices;
        private float arrived;
        private int lastBeat = -1;

        /// <summary>Eighth notes played since the hub was shown (review and tests).</summary>
        public int BeatsPlayed => Mathf.Max(0, lastBeat);

        /// <summary>Beats since the party started (dancers move on it).</summary>
        public static float Beat => (Time.time - partyStart) * Bpm / 60f;
        public bool Partying => partying;
        public Transform RobotRoot => brawl != null ? brawl.robot : null;

        private void OnEnable()
        {
            arrived = Time.time;
            lastBeat = -1;
            Sync();
        }

        private void Update()
        {
            Sync();
            if (partying) PlayBeat();
        }

        private void Sync()
        {
            if (HubParty.Cleared && !partying) StartParty();
            else if (!HubParty.Cleared && partying) StopParty();
        }

        private void StartParty()
        {
            partying = true;
            partyStart = Time.time;
            arrived = Time.time;
            lastBeat = -1;
            if (brawl != null) brawl.enabled = false;
            if (brawlPose != null) brawlPose.enabled = false;
            int slot = 0;
            if (brawl != null && brawl.robot != null && slot < stageSlots.Length)
            {
                Transform spot = stageSlots[slot++];
                // Nova faces her local -Z: turn her round so she faces the audience like the soldiers.
                brawl.robot.SetPositionAndRotation(spot.position, spot.rotation * Quaternion.Euler(0f, 180f, 0f));
            }
            if (brawlDancer != null && slot < stageSlots.Length)
            {
                brawlDancer.enabled = true;
                Transform spot = stageSlots[slot++];
                brawlDancer.Dance(spot.position, spot.rotation);
            }
            foreach (HubDancer dancer in dancers)
            {
                if (dancer == null || slot >= stageSlots.Length) continue;
                Transform spot = stageSlots[slot++];
                dancer.Dance(spot.position, spot.rotation);
            }
            if (partyOnly != null) partyOnly.SetActive(true);
        }

        private void StopParty()
        {
            partying = false;
            foreach (HubDancer dancer in dancers)
                if (dancer != null) dancer.StopDancing();
            if (brawlDancer != null)
            {
                brawlDancer.StopDancing();
                brawlDancer.enabled = false;
            }
            if (brawlPose != null) brawlPose.enabled = true;
            if (brawl != null) brawl.enabled = true;
            if (partyOnly != null) partyOnly.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!partying || brawl == null || brawl.robot == null || stageSlots.Length == 0) return;
            // The robot dances by moving as a whole: bounce on the beat, sway, and a full spin every four bars.
            Transform spot = stageSlots[0];
            float beat = Beat;
            float bounce = Mathf.Abs(Mathf.Sin(beat * Mathf.PI));
            float bar = Mathf.Repeat(beat, 16f);
            float spin = bar >= 14f ? Mathf.SmoothStep(0f, 360f, (bar - 14f) / 2f) : 0f;
            brawl.robot.SetPositionAndRotation(spot.position + Vector3.up * (.12f * bounce),
                spot.rotation * Quaternion.Euler(0f, 180f + spin + 15f * Mathf.Sin(beat * Mathf.PI * .5f), 8f * Mathf.Sin(beat * Mathf.PI)));
        }

        /// <summary>Kick, tick and melody each get a source of their own, so a pitch change never bends a ringing note.</summary>
        private AudioSource[] Voices()
        {
            if (voices != null || beatSource == null) return voices;
            voices = new AudioSource[3];
            voices[0] = beatSource;
            for (int i = 1; i < voices.Length; i++)
            {
                AudioSource copy = beatSource.gameObject.AddComponent<AudioSource>();
                copy.playOnAwake = false;
                copy.spatialBlend = beatSource.spatialBlend;
                copy.rolloffMode = beatSource.rolloffMode;
                copy.minDistance = beatSource.minDistance;
                copy.maxDistance = beatSource.maxDistance;
                copy.dopplerLevel = 0f;
                voices[i] = copy;
            }
            return voices;
        }

        private void PlayBeat()
        {
            if (beatSource == null || Time.time - arrived > beatSeconds) return;
            AudioSource[] v = Voices();
            DepthLabApp app = DepthLabApp.Instance;
            if (app != null && app.IsPaused) return;
            int beat = Mathf.FloorToInt(Beat * 2f); // eighth notes
            if (beat == lastBeat) return;
            lastBeat = beat;
            float level = beatVolume * (app != null && app.settings != null ? app.settings.music : .6f);
            // Fade out over the last eight seconds.
            level *= Mathf.Clamp01((beatSeconds - (Time.time - arrived)) / 8f);
            if (beat % 2 == 0 && kick != null)
            {
                v[0].pitch = beat % 8 == 0 ? .7f : .8f;
                v[0].PlayOneShot(kick, level);
            }
            else if (tick != null)
            {
                v[1].pitch = 1.6f;
                v[1].PlayOneShot(tick, level * .35f);
            }
            if (melody.Length > 0 && beat % 2 == 0)
            {
                int note = Tune[(beat / 2) % Tune.Length];
                AudioClip clip = melody[(beat / 2) % melody.Length];
                if (clip != null)
                {
                    v[2].Stop();
                    v[2].pitch = Scale[note];
                    v[2].PlayOneShot(clip, level * .6f);
                }
            }
        }
    }
}
