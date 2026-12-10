using System.Collections.Generic;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Low-poly pond water: a flat-shaded disc whose vertices rise and fall on three slow, crossing waves (a few cm, so
    /// it reads as water without moving the eye). Vertex colour red is the wave weight, 0 at the bank, so the edge
    /// never lifts off the rocks. Lily pads ride the same waves. A few hundred triangles, updated on the CPU.
    /// Round 3: the pond is also a keep-out circle for the walking guard (<see cref="KeepOut"/>, PROB14) and splashes,
    /// with the pack's splash sounds, when anything with a body (a prop, a dropped gun or rod, a fuse tank coming
    /// back, the guard, the player) drops into the water.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class AbsurdPondWater : MonoBehaviour
    {
        [Range(0f, .08f)] public float amplitude = .022f;
        [Range(.3f, 4f)] public float wavelength = 1.2f;
        [Range(0f, 3f)] public float speed = .7f;
        [Tooltip("Lily pads and other floating dressing: they bob with the surface and turn very slowly.")]
        public Transform[] floaters = new Transform[0];
        [Tooltip("Water radius, metres (local XZ around this transform).")]
        public float radius = 1.9f;
        [Tooltip("Radius walkers keep out of: the water plus the bank, metres.")]
        public float keepOutRadius = 2.6f;
        public ParticleSystem splash;

        private static readonly List<AbsurdPondWater> Active = new List<AbsurdPondWater>();
        private readonly Collider[] overlaps = new Collider[24];
        private readonly HashSet<Object> inside = new HashSet<Object>();
        private readonly HashSet<Object> seen = new HashSet<Object>();
        private AbsurdAnnex annex;
        private bool primed;
        private float lastSplash = -10f;

        /// <summary>Number of splashes so far (review and tests).</summary>
        public int SplashCount { get; private set; }

        private Mesh mesh;
        private Vector3[] rest, current;
        private float[] weight;
        private Vector3[] floaterRest;
        private float[] floaterSpin;
        private bool cached;

        private void Awake()
        {
            Cache();
        }

        private void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
            primed = false;
            inside.Clear();
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        /// <summary>
        /// Moves a walker's feet (<paramref name="world"/>) out of every active pond's keep-out circle, plus
        /// <paramref name="margin"/>. Returns true when it was inside one.
        /// </summary>
        public static bool KeepOut(ref Vector3 world, float margin)
        {
            bool moved = false;
            foreach (AbsurdPondWater pond in Active)
            {
                if (pond == null) continue;
                Vector3 centre = pond.transform.position;
                Vector3 offset = world - centre;
                offset.y = 0f;
                float limit = pond.keepOutRadius + margin;
                if (offset.sqrMagnitude >= limit * limit) continue;
                if (offset.sqrMagnitude < 1e-6f) offset = Vector3.forward;
                Vector3 edge = centre + offset.normalized * limit;
                world = new Vector3(edge.x, world.y, edge.z);
                moved = true;
            }
            return moved;
        }

        /// <summary>
        /// When the flat segment from → to runs through a pond, a waypoint 40° further round that pond's keep-out circle
        /// (on the side the goal lies), just outside it: walking to successive waypoints rounds the pond.
        /// </summary>
        public static bool Detour(Vector3 from, Vector3 to, float margin, out Vector3 waypoint)
        {
            waypoint = to;
            foreach (AbsurdPondWater pond in Active)
            {
                if (pond == null) continue;
                Vector3 centre = pond.transform.position;
                var a = new Vector2(from.x - centre.x, from.z - centre.z);
                var b = new Vector2(to.x - centre.x, to.z - centre.z);
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(-a, ab) / ab.sqrMagnitude);
                float limit = pond.keepOutRadius + margin;
                if ((a + ab * t).sqrMagnitude >= limit * limit) continue;
                float start = Mathf.Atan2(a.y, a.x);
                float goal = Mathf.Atan2(b.y, b.x);
                float turn = Mathf.DeltaAngle(start * Mathf.Rad2Deg, goal * Mathf.Rad2Deg);
                float step = Mathf.Sign(turn == 0f ? 1f : turn) * Mathf.Min(40f, Mathf.Abs(turn)) * Mathf.Deg2Rad;
                float radius = limit + .25f;
                waypoint = new Vector3(centre.x + Mathf.Cos(start + step) * radius, from.y, centre.z + Mathf.Sin(start + step) * radius);
                return true;
            }
            return false;
        }

        /// <summary>True when the flat segment from → to passes through an active pond's keep-out circle.</summary>
        public static bool Crosses(Vector3 from, Vector3 to, float margin)
        {
            var a = new Vector2(from.x, from.z);
            var b = new Vector2(to.x, to.z);
            foreach (AbsurdPondWater pond in Active)
            {
                if (pond == null) continue;
                var c = new Vector2(pond.transform.position.x, pond.transform.position.z);
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(c - a, ab) / ab.sqrMagnitude);
                float limit = pond.keepOutRadius + margin;
                if ((a + ab * t - c).sqrMagnitude < limit * limit) return true;
            }
            return false;
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            MeshFilter filter = GetComponent<MeshFilter>();
            if (filter.sharedMesh == null) return;
            mesh = Instantiate(filter.sharedMesh);
            mesh.name = filter.sharedMesh.name + " (waves)";
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
            rest = mesh.vertices;
            current = (Vector3[])rest.Clone();
            Color[] colors = mesh.colors;
            weight = new float[rest.Length];
            for (int i = 0; i < rest.Length; i++) weight[i] = colors != null && colors.Length == rest.Length ? colors[i].r : 1f;
            floaterRest = new Vector3[floaters.Length];
            floaterSpin = new float[floaters.Length];
            for (int i = 0; i < floaters.Length; i++)
            {
                if (floaters[i] == null) continue;
                floaterRest[i] = floaters[i].localPosition;
                floaterSpin[i] = (i % 2 == 0 ? 1f : -1f) * (2f + i * .7f);
            }
        }

        /// <summary>
        /// Anything with a rigidbody (or the player's motor) that was not in the water last frame and is now below
        /// the surface makes a splash. The first frame only records what already lies in the pond.
        /// </summary>
        private void DetectSplashes(DepthLabApp app)
        {
            float scale = Mathf.Abs(transform.lossyScale.x);
            Vector3 centre = transform.position;
            int count = Physics.OverlapSphereNonAlloc(centre, radius * scale, overlaps, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            seen.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider part = overlaps[i];
                if (part == null) continue;
                Rigidbody body = part.attachedRigidbody;
                bool player = part is CharacterController;
                if (body == null && !player) continue;
                Bounds bounds = part.bounds;
                // Below the surface and over the water (not just touching the bank from outside).
                Vector3 flat = bounds.center - centre;
                flat.y = 0f;
                if (bounds.min.y > centre.y + .12f || flat.magnitude > radius * scale) continue;
                Object key = body != null ? body : (Object)part;
                if (!seen.Add(key)) continue;
                if (primed && !inside.Contains(key)) Splash(new Vector3(bounds.center.x, centre.y + .02f, bounds.center.z),
                    Mathf.Clamp(bounds.size.magnitude, .3f, 2.5f));
            }
            inside.Clear();
            inside.UnionWith(seen);
            primed = true;
        }

        public void Splash(Vector3 point, float size)
        {
            if (Time.time - lastSplash < .2f) return;
            lastSplash = Time.time;
            SplashCount++;
            if (splash != null)
            {
                splash.transform.position = point;
                splash.transform.localScale = Vector3.one * Mathf.Clamp(size, .5f, 2f);
                splash.Play(true);
            }
            if (annex == null) annex = GetComponentInParent<AbsurdAnnex>(true);
            if (annex != null && annex.Sfx != null)
                annex.Sfx.Play(SfxKind.Splash, point, Mathf.Clamp(.45f + size * .25f, .5f, 1f), Random.Range(.9f, 1.1f));
        }

        public float Height(Vector3 local, float time)
        {
            float k = Mathf.PI * 2f / wavelength, w = speed * Mathf.PI * 2f / 3f;
            return amplitude * (Mathf.Sin(local.x * k + time * w) + .6f * Mathf.Sin(local.z * k * 1.3f - time * w * .8f) +
                .35f * Mathf.Sin((local.x + local.z) * k * .7f + time * w * 1.4f)) / 1.95f;
        }

        private void Update()
        {
            DepthLabApp app = DepthLabApp.Instance;
            if (app != null && app.IsPaused) return;
            Cache();
            DetectSplashes(app);
            if (mesh == null) return;
            float time = Time.time;
            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 v = rest[i];
                v.y += Height(v, time) * weight[i];
                current[i] = v;
            }
            mesh.vertices = current;
            mesh.RecalculateNormals();
            for (int i = 0; i < floaters.Length; i++)
            {
                Transform floater = floaters[i];
                if (floater == null) continue;
                Vector3 local = floaterRest[i];
                local.y += Height(local, time) * .9f;
                floater.localPosition = local;
                floater.localRotation = Quaternion.AngleAxis(floaterSpin[i] * time, Vector3.up);
            }
        }
    }
}
