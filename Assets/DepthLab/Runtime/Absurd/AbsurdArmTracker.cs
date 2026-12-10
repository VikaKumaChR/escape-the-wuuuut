using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// A ceiling-hung terminal arm that turns its screen toward the player, like a lab monitor on a servo boom:
    /// it yaws about its ceiling mount (<see cref="pivot"/>), at most <see cref="maxYaw"/> either way, slowly, and only
    /// when the player is within <see cref="range"/>. A dead zone keeps it still while the player reads, and the
    /// status ring pulses while it moves. Never moves the player or the view.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdArmTracker : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public AbsurdAnnex annex;
        [Tooltip("The ceiling mount: the vertical axis through it is the yaw axis.")]
        public Transform pivot;
        [Tooltip("Status ring that brightens while the arm moves (optional).")]
        public Renderer statusRing;
        [Range(0f, 45f)] public float maxYaw = 22f;
        [Range(1f, 60f)] public float degreesPerSecond = 12f;
        [Range(1f, 20f)] public float range = 7f;
        [Range(0f, 15f)] public float deadZone = 6f;

        private Quaternion restRotation;
        private Vector3 restPosition, axisPoint;
        private MaterialPropertyBlock block;
        private Color ringColor = Color.white;
        private float yaw, target;
        private bool cached;

        public float Yaw => yaw;

        private void Awake()
        {
            Cache();
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            restRotation = transform.rotation;
            restPosition = transform.position;
            axisPoint = pivot != null ? pivot.position : transform.position;
            block = new MaterialPropertyBlock();
            if (statusRing != null && statusRing.sharedMaterial != null && statusRing.sharedMaterial.HasProperty(BaseColorId))
                ringColor = statusRing.sharedMaterial.GetColor(BaseColorId);
        }

        private void LateUpdate()
        {
            Cache();
            DepthLabApp app = annex != null ? annex.App : DepthLabApp.Instance;
            if (app == null || app.headCamera == null || app.IsPaused || annex != null && !annex.Active) return;
            Vector3 away = transform.position - app.Head.position;
            away.y = 0f;
            Vector3 rest = restRotation * Vector3.forward;
            rest.y = 0f;
            if (away.magnitude < range && away.sqrMagnitude > .01f && rest.sqrMagnitude > 1e-4f)
            {
                float wanted = Mathf.Clamp(Vector3.SignedAngle(rest, away, Vector3.up), -maxYaw, maxYaw);
                if (Mathf.Abs(wanted - target) > deadZone) target = wanted;
            }
            float before = yaw;
            yaw = Mathf.MoveTowards(yaw, target, degreesPerSecond * Time.deltaTime);
            Quaternion turn = Quaternion.AngleAxis(yaw, Vector3.up);
            transform.SetPositionAndRotation(axisPoint + turn * (restPosition - axisPoint), turn * restRotation);
            if (statusRing == null) return;
            float moving = Mathf.Abs(yaw - before) > 1e-4f ? .5f + .5f * Mathf.Sin(Time.time * 12f) : 0f;
            statusRing.GetPropertyBlock(block);
            block.SetColor(BaseColorId, Color.Lerp(ringColor * .55f, Color.white, moving));
            statusRing.SetPropertyBlock(block);
        }
    }
}
