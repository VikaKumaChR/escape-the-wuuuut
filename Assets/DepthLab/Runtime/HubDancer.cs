using UnityEngine;

namespace DepthLab
{
    public enum HubIdle { Cheer, Patrol, Salute, Chat }

    /// <summary>
    /// One soldier in the hub (skinned from the given model's own skeleton, posed in code through SoldierRig). Before
    /// the annex is cleared he does his <see cref="idle"/> job: cheering the robot fight, walking a patrol, saluting
    /// at the annex console when the player comes near, or chatting with hands on hips. Once HubCrowd starts the party
    /// he stands on the stage and dances to the beat (<see cref="HubCrowd.Beat"/>) in his own <see cref="danceStyle"/>.
    /// Never moves the player; no colliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HubDancer : MonoBehaviour
    {
        [Tooltip("The scaled skinned model under this root: faces +Z, feet at its origin.")]
        public Transform model;
        public HubIdle idle = HubIdle.Cheer;
        [Range(0, 4)] public int danceStyle;
        [Tooltip("Cheer/Chat: what he looks at (the fight, a partner).")]
        public Transform watch;
        [Tooltip("Patrol: the two ends, in the parent's space.")]
        public Vector3 patrolA, patrolB;
        [Range(.3f, 2f)] public float walkSpeed = .85f;
        [Range(.5f, 2f)] public float strideLength = 1.3f;

        private SoldierRig rig;
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private bool cached, dancing, toB = true;
        private float cycle, pause, salute, seed;
        private Quaternion stageRotation;

        public bool Dancing => dancing;

        private void Awake()
        {
            Cache();
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            homePosition = transform.localPosition;
            homeRotation = transform.localRotation;
            rig = new SoldierRig(model);
            seed = Mathf.Abs(transform.position.x * 1.7f + transform.position.z * 3.1f) % 10f;
        }

        /// <summary>Onto the stage (world pose) and dancing.</summary>
        public void Dance(Vector3 position, Quaternion rotation)
        {
            Cache();
            dancing = true;
            stageRotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Back to the idle post (review/tests; a new session).</summary>
        public void StopDancing()
        {
            Cache();
            dancing = false;
            transform.localPosition = homePosition;
            transform.localRotation = homeRotation;
            toB = true;
            pause = 0f;
        }

        private void LateUpdate()
        {
            Cache();
            if (rig == null || !rig.Valid) return;
            DepthLabApp app = DepthLabApp.Instance;
            if (app != null && app.IsPaused) return;
            float t = Time.time + seed;
            float breathe = Mathf.Sin(t * 1.7f);
            if (dancing)
            {
                // A slow quarter-turn sway so the crowd does not look cloned, then the routine on the beat.
                transform.rotation = stageRotation * Quaternion.AngleAxis(12f * Mathf.Sin(HubCrowd.Beat * Mathf.PI * .125f + seed), Vector3.up);
                rig.Dance(danceStyle, HubCrowd.Beat + (danceStyle % 2) * .5f);
                return;
            }
            switch (idle)
            {
                case HubIdle.Patrol:
                    Patrol(Time.deltaTime, breathe);
                    break;
                case HubIdle.Salute:
                    float wanted = PlayerNear(app, 4.5f, 35f) ? 1f : 0f;
                    salute = Mathf.MoveTowards(salute, wanted, Time.deltaTime * 2.5f);
                    rig.Salute(Mathf.SmoothStep(0f, 1f, salute), breathe, HeadYawTo(app != null ? app.Head : null, 50f));
                    break;
                case HubIdle.Chat:
                    float talk = Mathf.Sin(t * 2.3f) * Mathf.Max(0f, Mathf.Sin(t * .45f));
                    rig.HandsOnHips(breathe, HeadYawTo(watch, 60f), talk);
                    break;
                default:
                    // Fists up on every exchange of blows, with a little lag per spectator.
                    float pump = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.4f)), 3f) * (.6f + .4f * Mathf.Sin(t * .7f));
                    rig.Cheer(Mathf.Clamp01(pump), breathe, HeadYawTo(watch, 55f));
                    break;
            }
        }

        private void Patrol(float dt, float breathe)
        {
            Transform parent = transform.parent;
            Vector3 a = parent != null ? parent.TransformPoint(patrolA) : patrolA;
            Vector3 b = parent != null ? parent.TransformPoint(patrolB) : patrolB;
            Vector3 goal = toB ? b : a;
            Vector3 flat = goal - transform.position;
            flat.y = 0f;
            if (pause > 0f)
            {
                pause -= dt;
                // Looks around at the end of the beat before turning back.
                rig.Stand(breathe, 35f * Mathf.Sin(pause * 1.4f));
                return;
            }
            if (flat.magnitude < .1f)
            {
                toB = !toB;
                pause = 2.5f;
                return;
            }
            Quaternion heading = Quaternion.LookRotation(flat.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, heading, 160f * dt);
            float step = Mathf.Min(flat.magnitude, walkSpeed * dt);
            if (Quaternion.Angle(transform.rotation, heading) < 30f) transform.position += flat.normalized * step;
            cycle += step / strideLength * Mathf.PI * 2f;
            rig.Walk(cycle, 1f, 0f);
        }

        private bool PlayerNear(DepthLabApp app, float metres, float degrees)
        {
            if (app == null || app.headCamera == null) return false;
            Vector3 toHim = transform.position + Vector3.up * 1.5f - app.Head.position;
            return toHim.magnitude < metres && Vector3.Angle(app.Head.forward, toHim) < degrees;
        }

        private float HeadYawTo(Transform target, float limit)
        {
            if (target == null || model == null) return 0f;
            Vector3 local = model.InverseTransformDirection(target.position - model.position);
            local.y = 0f;
            if (local.sqrMagnitude < 1e-4f) return 0f;
            return Mathf.Clamp(Vector3.SignedAngle(Vector3.forward, local, Vector3.up), -limit, limit);
        }
    }
}
