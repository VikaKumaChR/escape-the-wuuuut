using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Turns a statue toward the player, but only while the player is not looking at it, so it seems to have moved
    /// "by itself" (it fits the annex's change-blindness theme). Yaw only, at most <see cref="maxTurn"/> from the
    /// authored facing, a few degrees per second; it never moves the player and holds still while observed.
    /// Sits on a pivot at the statue's feet so the model turns in place.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdWatcher : MonoBehaviour, IAbsurdResettable
    {
        public AbsurdAnnex annex;
        [Range(0f, 120f)] public float maxTurn = 75f;
        [Range(1f, 20f)] public float degreesPerSecond = 9f;
        [Tooltip("Half-angle from the view centre inside which the statue counts as watched (VR headsets show ~50°).")]
        [Range(30f, 90f)] public float watchedHalfAngle = 62f;
        [Range(2f, 40f)] public float range = 18f;
        [Tooltip("Seconds between creak sounds when it starts moving again.")]
        public float soundCooldown = 7f;

        private Quaternion restRotation;
        private float yaw, lastSound = -100f;
        private bool cached, moving;

        public float Yaw => yaw;

        private void Awake()
        {
            Cache();
        }

        public void ResetState()
        {
            Cache();
            yaw = 0f;
            moving = false;
            transform.localRotation = restRotation;
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            restRotation = transform.localRotation;
        }

        private void LateUpdate()
        {
            DepthLabApp app = annex != null ? annex.App : DepthLabApp.Instance;
            if (app == null || app.headCamera == null || app.IsPaused) return;
            Cache();
            Transform head = app.Head;
            Vector3 toPlayer = head.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > range * range || toPlayer.sqrMagnitude < .01f)
            {
                moving = false;
                return;
            }
            Vector3 toStatue = transform.position + Vector3.up * 1.5f - head.position;
            bool watched = Vector3.Angle(head.forward, toStatue) < watchedHalfAngle;
            Vector3 restForward = transform.parent != null
                ? transform.parent.rotation * (restRotation * Vector3.forward)
                : restRotation * Vector3.forward;
            restForward.y = 0f;
            float target = Mathf.Clamp(Vector3.SignedAngle(restForward, toPlayer, Vector3.up), -maxTurn, maxTurn);
            bool wantsToMove = Mathf.Abs(Mathf.DeltaAngle(yaw, target)) > .5f;
            if (watched || !wantsToMove)
            {
                moving = false;
                return;
            }
            if (!moving && Time.time - lastSound >= soundCooldown && annex != null && annex.Sfx != null)
            {
                lastSound = Time.time;
                annex.Sfx.Play(SfxKind.Servo, transform.position + Vector3.up * 2f, .35f, .8f);
            }
            moving = true;
            yaw = Mathf.MoveTowards(yaw, target, degreesPerSecond * Time.deltaTime);
            transform.localRotation = Quaternion.AngleAxis(yaw, Vector3.up) * restRotation;
        }
    }
}
