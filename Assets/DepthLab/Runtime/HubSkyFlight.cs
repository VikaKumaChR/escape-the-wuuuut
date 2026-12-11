using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// The given Tu-22 circling the open sky above the hub walls, with a wingman: one of the given soldiers, picked at
    /// random each time the hub is shown, flying beside it face down in a T-pose. High above the 6.5 m walls, so it
    /// never comes near the player; no colliders, no sound, never moves the camera.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HubSkyFlight : MonoBehaviour
    {
        [Tooltip("Pivot of the plane model (the model faces +Z).")]
        public Transform plane;
        [Tooltip("Candidate wingmen (inactive), children of a slot that rides with the plane; one is shown.")]
        public Transform[] flyers = new Transform[0];
        [Tooltip("Skinned model under each candidate root, same order.")]
        public Transform[] flyerModels = new Transform[0];
        [Tooltip("Centre of the circuit, in the parent's space.")]
        public Vector3 centre = new Vector3(0f, 14f, 2f);
        [Range(2f, 60f)] public float radius = 15f;
        [Range(.5f, 40f)] public float speed = 8f;
        [Range(0f, 45f)] public float bank = 18f;
        [Range(0f, 3f)] public float bob = .8f;

        private SoldierRig rig;
        private float angle;

        public Transform Flyer { get; private set; }

        private void OnEnable()
        {
            Pick(Random.Range(0, Mathf.Max(1, flyers.Length)));
            angle = Random.Range(0f, Mathf.PI * 2f);
            Place(0f);
        }

        /// <summary>Shows candidate <paramref name="index"/> and hides the others.</summary>
        public void Pick(int index)
        {
            Flyer = null;
            rig = null;
            for (int i = 0; i < flyers.Length; i++)
            {
                if (flyers[i] == null) continue;
                bool chosen = i == index;
                flyers[i].gameObject.SetActive(chosen);
                if (!chosen) continue;
                Flyer = flyers[i];
                Transform model = i < flyerModels.Length ? flyerModels[i] : null;
                rig = model != null ? new SoldierRig(model) : null;
            }
        }

        private void LateUpdate()
        {
            DepthLabApp app = DepthLabApp.Instance;
            if (app != null && app.IsPaused) return;
            Place(Time.deltaTime);
        }

        private void Place(float deltaTime)
        {
            if (plane == null) return;
            angle += speed / Mathf.Max(.1f, radius) * deltaTime;
            var offset = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle * 2f) * bob, Mathf.Sin(angle) * radius);
            var tangent = new Vector3(-Mathf.Sin(angle), Mathf.Cos(angle * 2f) * bob * 2f / radius, Mathf.Cos(angle));
            Vector3 inward = -new Vector3(offset.x, 0f, offset.z).normalized;
            float roll = bank * Mathf.Deg2Rad;
            Vector3 up = Vector3.up * Mathf.Cos(roll) + inward * Mathf.Sin(roll);
            plane.localPosition = centre + offset;
            plane.localRotation = Quaternion.LookRotation(tangent.normalized, up);
            if (rig == null || !rig.Valid) return;
            // T-pose, face down, chin up: arms straight out like a second pair of wings, legs straight.
            float sway = 4f * Mathf.Sin(Time.time * 1.3f);
            rig.Set("Hip", Quaternion.identity);
            rig.Set("back_mid", Quaternion.identity);
            rig.Set("head", Quaternion.AngleAxis(-48f, Vector3.right));
            rig.Arm(true, Quaternion.AngleAxis(sway, Vector3.forward) * Vector3.left);
            rig.Arm(false, Quaternion.AngleAxis(sway, Vector3.forward) * Vector3.right);
            rig.Elbow(true, 0f);
            rig.Elbow(false, 0f);
            rig.Legs(0f, 0f, 0f, 0f);
        }
    }
}
