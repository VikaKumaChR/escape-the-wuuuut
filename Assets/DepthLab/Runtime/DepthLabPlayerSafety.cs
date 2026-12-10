using UnityEngine;
using UnityEngine.InputSystem;

namespace DepthLab
{
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class DepthLabPlayerSafety : MonoBehaviour
    {
        public DepthLabApp app;
        [Min(0f)] public float gravity = 9.81f;
        [Min(.1f)] public float recoveryDepth = 1.5f;
        [Tooltip("Only pull the player down in free-roam activities (the annex). The hub's raised arrival platform " +
                 "is higher than the capsule's step, so gravity there would strand a tutorial player on the floor.")]
        public bool freeRoamOnly;
        [Tooltip("Horizontal speed, m/s, that slides a capsule off an edge it is perched on (grounded on a corner " +
                 "with nothing under its centre), e.g. the side of the tank's barrel ramp. 0 turns it off.")]
        [Min(0f)] public float edgeSlideSpeed = 1.5f;
        private float fallingSpeed;
        private int chapter = int.MinValue;
        private IDepthLabActivity activity;
        private Vector3 safeFeet;
        private bool warned;
        private readonly RaycastHit[] floorHits = new RaycastHit[32];
        private readonly RaycastHit[] edgeHits = new RaycastHit[16];

        private void Update()
        {
            if (app == null || app.input == null || app.input.motor == null ||
                app.headCamera == null || app.playerRoot == null)
            {
                if (!warned)
                {
                    Debug.LogError("DEPTHLAB player safety requires the app, camera and collision motor.", this);
                    warned = true;
                }
                return;
            }
            CharacterController motor = app.input.motor;
            if (!motor.enabled || app.IsPaused || (freeRoamOnly && !app.IsFreeRoam))
                return;
            if (chapter != app.ActiveChapter || !ReferenceEquals(activity, app.ActiveActivity))
            {
                chapter = app.ActiveChapter;
                activity = app.ActiveActivity;
                // A free-roam activity starts where the app teleported the player, not at the hidden hub.
                safeFeet = chapter >= 0 && chapter < app.chapters.Length
                    ? app.chapters[chapter].spawnPoint.position
                    : activity != null
                        ? new Vector3(app.Head.position.x, app.playerRoot.position.y, app.Head.position.z)
                        : Vector3.zero;
                fallingSpeed = 0f;
            }
            Vector3 feet = app.Head.position;
            feet.y = app.playerRoot.position.y;
            if (feet.y < safeFeet.y - recoveryDepth)
            {
                Recover();
                return;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame &&
                (app.IsPlaying || app.IsTutorial || app.IsFreeRoam))
            {
                Recover();
                return;
            }

            fallingSpeed = motor.isGrounded ? 1f : Mathf.Min(8f, fallingSpeed + gravity * Time.deltaTime);
            motor.Move(Vector3.down * fallingSpeed * Time.deltaTime);
            if (!motor.isGrounded)
                return;
            SlideOffEdge(motor);

            int count = Physics.RaycastNonAlloc(feet + Vector3.up * .2f, Vector3.down,
                floorHits, .45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider floor = floorHits[i].collider;
                if (floor == motor || floor.transform.IsChildOf(app.playerRoot) ||
                    floorHits[i].normal.y < .8f ||
                    (floor.name != "Lab floor" && floor.name != "Floor" &&
                     floor.name != "Central arrival platform" && floor.name != "HallFloor"))
                    continue;
                safeFeet = new Vector3(app.Head.position.x, floorHits[i].point.y, app.Head.position.z);
                break;
            }
        }

        /// <summary>
        /// A grounded CharacterController only gets the small "stay grounded" push each frame, which is not enough to
        /// slide its rounded bottom off a corner: a player who stops on the edge of a box (the barrel ramp's side, the
        /// tank's hull) would hang there in mid-air. When nothing is under the capsule's centre, move it away from the
        /// point it rests on until gravity takes over.
        /// </summary>
        private void SlideOffEdge(CharacterController motor)
        {
            if (!(edgeSlideSpeed > 0f)) return;
            Transform root = motor.transform;
            Vector3 scale = root.lossyScale;
            float radius = motor.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float half = Mathf.Max(motor.height * Mathf.Abs(scale.y) * .5f, radius);
            Vector3 bottom = root.TransformPoint(motor.center) + Vector3.down * (half - radius);
            // Ground under the centre (flat or up to the slope limit) is within radius / cos(45°) + skin.
            float reach = radius * 1.42f + motor.skinWidth + .05f;
            if (Supported(Physics.RaycastNonAlloc(bottom, Vector3.down, edgeHits, reach,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), motor, out _))
                return;
            int count = Physics.SphereCastNonAlloc(bottom + Vector3.up * .05f, radius * .9f, Vector3.down, edgeHits,
                .05f + radius * .1f + motor.skinWidth + .1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (!Supported(count, motor, out RaycastHit rest)) return;
            Vector3 away = bottom - rest.point;
            away.y = 0f;
            if (away.sqrMagnitude < 1e-6f) return;
            motor.Move(away.normalized * (edgeSlideSpeed * Time.deltaTime));
        }

        private bool Supported(int count, CharacterController motor, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = edgeHits[i];
                if (hit.collider == null || hit.collider == motor || hit.collider.transform.IsChildOf(app.playerRoot) ||
                    hit.distance <= 0f || hit.distance >= best)
                    continue;
                best = hit.distance;
                nearest = hit;
            }
            return best < float.MaxValue;
        }

        public void Recover()
        {
            if (app == null || app.input == null || app.playerRoot == null)
            {
                Debug.LogError("DEPTHLAB cannot recover without an assigned player rig.", this);
                return;
            }
            app.TeleportTo(safeFeet);
            fallingSpeed = 0f;
            Debug.Log("Player returned to the nearest safe position.", this);
        }
    }
}
