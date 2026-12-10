using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// The hub's suspended perception core throws lightning: short jagged arcs leap from its shell into the air
    /// around it, and every few seconds a bigger bolt strikes one of the orbit rings or the floor marks below, with a
    /// crackle (and, rarely, distant thunder). A point light in the core lights the hall. Comfort: the light breathes
    /// smoothly between two close levels and a strike adds a short bump; there is no full-view flash and no strobe.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DepthLabCoreLightning : MonoBehaviour
    {
        [Tooltip("Bolt lines, built in the editor; each is re-shaped whenever it strikes.")]
        public LineRenderer[] bolts = new LineRenderer[0];
        public Light coreLight;
        [Range(.1f, 2f)] public float coreRadius = .37f;
        [Tooltip("Points a big strike can hit (orbit rings, floor marks).")]
        public Transform[] targets = new Transform[0];
        public AudioSource source;
        public AudioClip[] crackles = new AudioClip[0];
        public AudioClip[] thunder = new AudioClip[0];
        [Range(0f, 1f)] public float crackleVolume = .35f;
        [Range(0f, 1f)] public float thunderVolume = .18f;
        public Vector2 arcLife = new Vector2(.06f, .16f);
        public Vector2 arcGap = new Vector2(.05f, .5f);
        public Vector2 strikeGap = new Vector2(5f, 11f);
        public Vector2 thunderGap = new Vector2(35f, 70f);
        [Range(0f, 8f)] public float baseIntensity = 2.4f;

        private const int Points = 12;
        private float[] life, wait, width;
        private Vector3[] buffer;
        private float nextStrike, nextThunder, bump, seed;
        private bool cached;

        private void Awake()
        {
            Cache();
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            life = new float[bolts.Length];
            wait = new float[bolts.Length];
            width = new float[bolts.Length];
            buffer = new Vector3[Points];
            for (int i = 0; i < bolts.Length; i++)
            {
                if (bolts[i] == null) continue;
                width[i] = bolts[i].widthMultiplier;
                bolts[i].positionCount = Points;
                bolts[i].useWorldSpace = true;
                bolts[i].enabled = false;
                wait[i] = Random.Range(0f, arcGap.y);
            }
            nextStrike = Time.time + Random.Range(1.5f, strikeGap.x);
            nextThunder = Time.time + Random.Range(thunderGap.x * .5f, thunderGap.y);
            seed = Random.value * 100f;
        }

        private void Update()
        {
            Cache();
            float dt = Time.deltaTime;
            Vector3 centre = transform.position;
            for (int i = 0; i < bolts.Length; i++)
            {
                LineRenderer bolt = bolts[i];
                if (bolt == null) continue;
                if (life[i] > 0f)
                {
                    life[i] -= dt;
                    // Flicker the width (around the authored few centimetres), not the brightness of the room.
                    bolt.widthMultiplier = width[i] * Random.Range(.6f, 1.15f) * (i == 0 && bump > .5f ? 1.6f : 1f);
                    if (life[i] <= 0f)
                    {
                        bolt.enabled = false;
                        wait[i] = Random.Range(arcGap.x, arcGap.y);
                    }
                    continue;
                }
                wait[i] -= dt;
                if (wait[i] > 0f) continue;
                Vector3 direction = Random.onUnitSphere;
                Vector3 from = centre + direction * coreRadius;
                Vector3 to = centre + (direction + Random.insideUnitSphere * .5f).normalized * Random.Range(.8f, 1.7f);
                Shape(bolt, from, to, .16f);
                life[i] = Random.Range(arcLife.x, arcLife.y);
            }

            if (Time.time >= nextStrike && bolts.Length > 0 && bolts[0] != null && targets.Length > 0)
            {
                nextStrike = Time.time + Random.Range(strikeGap.x, strikeGap.y);
                Transform target = targets[Random.Range(0, targets.Length)];
                if (target != null)
                {
                    Vector3 to = target.position;
                    Vector3 from = centre + (to - centre).normalized * coreRadius;
                    Shape(bolts[0], from, to, .1f);
                    life[0] = .32f;
                    bump = 1f;
                    Play(crackles, crackleVolume, to);
                }
            }
            if (Time.time >= nextThunder)
            {
                nextThunder = Time.time + Random.Range(thunderGap.x, thunderGap.y);
                Play(thunder, thunderVolume, centre);
            }

            bump = Mathf.MoveTowards(bump, 0f, dt * 2.5f);
            if (coreLight != null)
            {
                float breathe = Mathf.PerlinNoise(seed, Time.time * .9f) * 2f - 1f;
                coreLight.intensity = baseIntensity * (1f + .12f * breathe + .35f * bump);
            }
        }

        private void Shape(LineRenderer bolt, Vector3 from, Vector3 to, float jag)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            Vector3 side = Vector3.Cross(along, Random.onUnitSphere).normalized;
            Vector3 other = Vector3.Cross(along.normalized, side);
            for (int p = 0; p < Points; p++)
            {
                float t = p / (float)(Points - 1);
                float envelope = Mathf.Sin(t * Mathf.PI);
                Vector3 offset = (side * Random.Range(-1f, 1f) + other * Random.Range(-1f, 1f)) * (jag * length * envelope);
                buffer[p] = Vector3.Lerp(from, to, t) + offset;
            }
            bolt.SetPositions(buffer);
            bolt.enabled = true;
        }

        private void Play(AudioClip[] clips, float volume, Vector3 at)
        {
            if (source == null || clips == null || clips.Length == 0 || volume <= 0f) return;
            AudioClip clip = clips[Random.Range(0, clips.Length)];
            if (clip == null) return;
            source.transform.position = at;
            source.pitch = Random.Range(.9f, 1.1f);
            source.PlayOneShot(clip, volume);
        }
    }
}
