using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// One of the given soldiers flying like a bird: face down, arms flapping as wings, legs trailing, on a slow
    /// loop above a lab. No colliders, no sound; it never touches the player or the puzzle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HumanBird : MonoBehaviour
    {
        [Tooltip("The skinned model under this root (faces +Z, feet at its origin).")]
        public Transform model;
        [Tooltip("Centre of the loop, in the parent's space.")]
        public Vector3 centre;
        [Range(.5f, 30f)] public float radius = 4f;
        [Range(.1f, 10f)] public float speed = 2.2f;
        public bool clockwise;
        [Range(0f, 6.3f)] public float phase;
        [Range(.2f, 5f)] public float flapsPerSecond = 1.6f;
        [Range(0f, 80f)] public float flapDegrees = 38f;

        private SoldierRig rig;
        private float angle;
        private bool cached;

        private void Cache()
        {
            if (cached) return;
            cached = true;
            rig = model != null ? new SoldierRig(model) : null;
            angle = phase;
        }

        private void OnEnable()
        {
            Cache();
            Place(0f);
        }

        private void LateUpdate()
        {
            DepthLabApp app = DepthLabApp.Instance;
            if (app != null && app.IsPaused) return;
            Place(Time.deltaTime);
        }

        private void Place(float deltaTime)
        {
            Cache();
            float sign = clockwise ? -1f : 1f;
            angle += sign * speed / Mathf.Max(.1f, radius) * deltaTime;
            float t = Time.time + phase;
            var offset = new Vector3(Mathf.Cos(angle) * radius, .35f * Mathf.Sin(t * .8f), Mathf.Sin(angle) * radius);
            Vector3 tangent = sign * new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            transform.localPosition = centre + offset;
            // Pitched almost flat (head first, face down), rolled a little into the turn.
            transform.localRotation = Quaternion.LookRotation(tangent, Vector3.up) * Quaternion.Euler(78f, 0f, -12f * sign);
            if (rig == null || !rig.Valid) return;
            // Face down, the model's front (+Z) points at the ground, so a wing beat moves the arms along -Z (up).
            float beat = Mathf.Sin(t * flapsPerSecond * Mathf.PI * 2f) * flapDegrees * Mathf.Deg2Rad;
            rig.Set("Hip", Quaternion.identity);
            rig.Set("back_mid", Quaternion.AngleAxis(-6f, Vector3.right));
            rig.Set("head", Quaternion.AngleAxis(-45f, Vector3.right));
            rig.Arm(true, new Vector3(-Mathf.Cos(beat), 0f, -Mathf.Sin(beat)));
            rig.Arm(false, new Vector3(Mathf.Cos(beat), 0f, -Mathf.Sin(beat)));
            rig.Elbow(true, 8f);
            rig.Elbow(false, 8f);
            rig.Legs(-8f, -8f, 15f, 15f);
        }
    }
}
