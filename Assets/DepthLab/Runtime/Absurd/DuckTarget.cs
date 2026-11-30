using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>One duck of the size-constancy lineup; click (trigger or left mouse) to answer.</summary>
    [DisallowMultipleComponent]
    public sealed class DuckTarget : MonoBehaviour, IAbsurdClickable, IAbsurdResettable
    {
        private const float ReactSeconds = .6f;

        public DuckLineup lineup;
        public string id = "duck";
        public bool correct;
        [Tooltip("Horizontal distance from the doorway eye point, metres.")]
        public float distanceFromEye;
        [Tooltip("True size relative to the nearest duck.")]
        public float sizeRatio = 1f;
        public float visualAngle;

        private Quaternion rest = Quaternion.identity;
        private bool cached, happy;
        private float reactUntil;

        public bool CanClick(AbsurdPointer pointer, RaycastHit hit)
        {
            return lineup != null && lineup.CanAnswer;
        }

        public void Click(AbsurdPointer pointer, RaycastHit hit)
        {
            lineup.Answer(this, pointer);
        }

        public void ResetState()
        {
            Cache();
            reactUntil = 0f;
            transform.localRotation = rest;
        }

        internal void React(bool isCorrect)
        {
            Cache();
            happy = isCorrect;
            reactUntil = Time.time + ReactSeconds;
        }

        private void Awake()
        {
            Cache();
        }

        private void Update()
        {
            if (reactUntil <= 0f) return;
            float remaining = reactUntil - Time.time;
            if (remaining <= 0f)
            {
                reactUntil = 0f;
                transform.localRotation = rest;
                return;
            }
            float t = 1f - remaining / ReactSeconds;
            float yaw = happy ? 360f * Mathf.SmoothStep(0f, 1f, t) : Mathf.Sin(t * Mathf.PI * 8f) * 15f * (1f - t);
            transform.localRotation = rest * Quaternion.Euler(0f, yaw, 0f);
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            rest = transform.localRotation;
        }
    }
}
