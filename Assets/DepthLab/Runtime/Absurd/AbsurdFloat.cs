using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// A part that drifts in the air: a small vertical bob and a slow turn about one axis. Both stay well under
    /// the speeds that pull the eye in VR (default 12 cm over ~9 s, 6°/s), and nothing here moves the player.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdFloat : MonoBehaviour
    {
        [Tooltip("Half of the vertical travel, metres.")]
        [Range(0f, .3f)] public float bobAmplitude = .12f;
        [Tooltip("Seconds per up-and-down cycle.")]
        [Range(4f, 30f)] public float bobPeriod = 9f;
        [Range(-15f, 15f)] public float spinDegreesPerSecond = 6f;
        public Vector3 spinAxis = Vector3.up;

        [Tooltip("Optional: a part the rod can hook or the rifle can shoot down. It stops drifting while it is not " +
            "floating (hooked, held, fallen) and resumes after a reset.")]
        public AbsurdBody body;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private float phase;
        private bool cached;

        private void OnEnable()
        {
            if (!cached)
            {
                cached = true;
                restPosition = transform.localPosition;
                restRotation = transform.localRotation;
                // A fixed phase per position, so a row of parts never bobs in lock step.
                phase = Mathf.Repeat(restPosition.x * 1.7f + restPosition.z * 2.3f + restPosition.y, Mathf.PI * 2f);
            }
        }

        private void Update()
        {
            DepthLabApp app = DepthLabApp.Instance;
            if (app != null && app.IsPaused) return;
            if (body != null && !body.Floating) return;
            float t = Time.time;
            float bob = Mathf.Sin(t * Mathf.PI * 2f / bobPeriod + phase) * bobAmplitude;
            transform.localPosition = restPosition + Vector3.up * bob;
            Vector3 axis = spinAxis.sqrMagnitude > 1e-6f ? spinAxis.normalized : Vector3.up;
            transform.localRotation = restRotation * Quaternion.AngleAxis(t * spinDegreesPerSecond + phase * 30f, axis);
        }
    }
}
