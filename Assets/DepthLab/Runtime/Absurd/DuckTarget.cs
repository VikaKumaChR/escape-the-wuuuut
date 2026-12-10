using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// One duck of the size-constancy lineup; click (trigger or left mouse) to answer. After the task it waddles into
    /// the reveal row (<see cref="WalkTo"/>) and stays a toy: a click makes it quack and hop. A shot makes it spin
    /// and quack (the ducks hold grudges) but never answers the task.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DuckTarget : MonoBehaviour, IAbsurdClickable, IAbsurdResettable, IAbsurdShootable
    {
        private const float ReactSeconds = .6f;
        private const float HopSeconds = .45f;
        private const float BodyWidth = .66f;

        public DuckLineup lineup;
        public string id = "duck";
        public bool correct;
        [Tooltip("Horizontal distance from the doorway eye point, metres.")]
        public float distanceFromEye;
        [Tooltip("True size relative to the nearest duck.")]
        public float sizeRatio = 1f;
        public float visualAngle;

        private Quaternion rest = Quaternion.identity;
        private Vector3 restPosition;
        private bool cached, happy, placed;
        private float reactUntil, hopStart = -1f;
        private Vector3 walkFrom, walkTo;
        private Quaternion walkFacing, walkStartRotation;
        private float walkStart = -1f, walkSeconds;

        /// <summary>World width of the duck's body, metres.</summary>
        public float Width => BodyWidth * Mathf.Abs(transform.lossyScale.x);
        public bool Walking => walkStart >= 0f && Time.time < walkStart + walkSeconds;

        public bool CanClick(AbsurdPointer pointer, RaycastHit hit)
        {
            return lineup != null && (lineup.CanAnswer || lineup.CanPlay);
        }

        public void Click(AbsurdPointer pointer, RaycastHit hit)
        {
            if (lineup.CanAnswer) lineup.Answer(this, pointer);
            else lineup.Play(this, pointer);
        }

        public void Shot(Vector3 point, Vector3 direction, AbsurdPointer pointer)
        {
            Cache();
            React(false);
            Hop();
            AbsurdAnnex annex = lineup != null ? lineup.annex : null;
            if (annex != null && annex.Sfx != null)
                annex.Sfx.Play(SfxKind.Quack, transform.position, 1f, DuckLineup.Pitch(this) * 1.25f);
        }

        public void ResetState()
        {
            Cache();
            reactUntil = 0f;
            hopStart = -1f;
            walkStart = -1f;
            placed = false;
            transform.localPosition = restPosition;
            transform.localRotation = rest;
        }

        internal void React(bool isCorrect)
        {
            Cache();
            happy = isCorrect;
            reactUntil = Time.time + ReactSeconds;
        }

        internal void Hop()
        {
            Cache();
            if (!Walking) hopStart = Time.time;
        }

        /// <summary>Waddles to <paramref name="target"/> (world) and turns to <paramref name="facing"/>.</summary>
        internal void WalkTo(Vector3 target, Quaternion facing, float seconds, float delay)
        {
            Cache();
            walkFrom = transform.position;
            walkTo = target;
            walkFacing = facing;
            walkStartRotation = transform.rotation;
            walkSeconds = Mathf.Max(.1f, seconds);
            walkStart = Time.time + delay;
            reactUntil = 0f;
            placed = true;
        }

        private void Awake()
        {
            Cache();
        }

        private void Update()
        {
            if (walkStart >= 0f)
            {
                Walk();
                return;
            }
            float lift = 0f;
            if (hopStart >= 0f)
            {
                float h = (Time.time - hopStart) / HopSeconds;
                if (h >= 1f) hopStart = -1f;
                else lift = Mathf.Sin(h * Mathf.PI) * .35f;
            }
            Vector3 basePosition = BasePosition();
            transform.position = basePosition + Vector3.up * (lift * Mathf.Abs(transform.lossyScale.y));
            if (reactUntil <= 0f)
            {
                if (hopStart < 0f) transform.rotation = BaseRotation();
                return;
            }
            float remaining = reactUntil - Time.time;
            if (remaining <= 0f)
            {
                reactUntil = 0f;
                transform.rotation = BaseRotation();
                return;
            }
            float t = 1f - remaining / ReactSeconds;
            float yaw = happy ? 360f * Mathf.SmoothStep(0f, 1f, t) : Mathf.Sin(t * Mathf.PI * 8f) * 15f * (1f - t);
            transform.rotation = BaseRotation() * Quaternion.Euler(0f, yaw, 0f);
        }

        private Vector3 BasePosition()
        {
            if (placed) return walkTo;
            Transform parent = transform.parent;
            return parent != null ? parent.TransformPoint(restPosition) : restPosition;
        }

        private Quaternion BaseRotation()
        {
            if (placed) return walkFacing;
            Transform parent = transform.parent;
            return parent != null ? parent.rotation * rest : rest;
        }

        private void Walk()
        {
            float t = (Time.time - walkStart) / walkSeconds;
            if (t < 0f) return;
            if (t >= 1f)
            {
                walkStart = -1f;
                transform.SetPositionAndRotation(walkTo, walkFacing);
                return;
            }
            float eased = Mathf.SmoothStep(0f, 1f, t);
            Vector3 along = walkTo - walkFrom;
            along.y = 0f;
            float size = Mathf.Abs(transform.lossyScale.y);
            // Waddle: short hops with a side-to-side roll, heading where it goes, then turning to face the door.
            float steps = Mathf.Max(3f, along.magnitude / Mathf.Max(.15f, size * .5f));
            float hop = Mathf.Abs(Mathf.Sin(t * steps * Mathf.PI)) * .12f * size;
            Vector3 position = Vector3.Lerp(walkFrom, walkTo, eased) + Vector3.up * hop;
            Quaternion heading = along.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(along.normalized) : walkFacing;
            Quaternion turn = t < .15f ? Quaternion.Slerp(walkStartRotation, heading, t / .15f)
                : t > .8f ? Quaternion.Slerp(heading, walkFacing, (t - .8f) / .2f) : heading;
            float roll = Mathf.Sin(t * steps * Mathf.PI) * 9f;
            transform.SetPositionAndRotation(position, turn * Quaternion.Euler(0f, 0f, roll));
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            rest = transform.localRotation;
            restPosition = transform.localPosition;
        }
    }
}
