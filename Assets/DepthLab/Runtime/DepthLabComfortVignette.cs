using UnityEngine;

namespace DepthLab
{
    /// <summary>
    /// VR comfort vignette: while the rig moves or turns under stick control (never for real head motion), a
    /// head-locked mask darkens the edge of the view and fades away when the rig stops. The mask is the pack's
    /// misc/vignette.png (its brightness used as opacity, editor-built into <see cref="material"/>). Desktop play is
    /// left untouched. A quad just beyond the near plane, so it works with single-pass stereo and needs no
    /// post-processing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DepthLabComfortVignette : MonoBehaviour
    {
        public DepthLabApp app;
        public Material material;
        [Range(0f, 1f)] public float strength = .9f;
        [Tooltip("Rig speed (m/s) for the full vignette.")]
        [Range(.2f, 5f)] public float fullSpeed = 1.2f;
        [Tooltip("Rig turn rate (deg/s) for the full vignette (a snap turn counts as fast).")]
        [Range(20f, 400f)] public float fullTurn = 90f;
        [Range(1f, 20f)] public float fadeIn = 8f;
        [Range(.5f, 10f)] public float fadeOut = 2.5f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private MeshRenderer quad;
        private MaterialPropertyBlock block;
        private Vector3 lastPosition;
        private float lastYaw, amount, hold;
        private bool primed;

        public float Amount => amount;

        private void LateUpdate()
        {
            if (app == null || app.playerRoot == null || app.headCamera == null || material == null) return;
            Camera camera = app.headCamera;
            EnsureQuad(camera);
            Transform rig = app.playerRoot;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 position = rig.position;
            float yaw = rig.eulerAngles.y;
            float wanted = 0f;
            if (primed && DepthLabInput.IsXRActive && !app.IsPaused)
            {
                Vector3 moved = position - lastPosition;
                moved.y = 0f;
                float speed = moved.magnitude / dt;
                float turn = Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)) / dt;
                // Teleports (activity start, recovery) are not locomotion: ignore jumps over a metre.
                if (moved.magnitude > 1f) speed = 0f;
                wanted = Mathf.Clamp01(Mathf.Max(speed / fullSpeed, turn / fullTurn));
                // Stepped movement and snap turns are single-frame jumps: hold the vignette a moment.
                if (wanted > .05f) hold = .35f;
                else if (hold > 0f)
                {
                    hold -= dt;
                    wanted = Mathf.Max(wanted, .8f);
                }
            }
            lastPosition = position;
            lastYaw = yaw;
            primed = true;
            amount = Mathf.MoveTowards(amount, wanted, dt * (wanted > amount ? fadeIn : fadeOut));
            bool visible = amount > .01f;
            if (quad.enabled != visible) quad.enabled = visible;
            if (!visible) return;
            quad.GetPropertyBlock(block);
            var tint = new Color(0f, 0f, 0f, amount * strength);
            block.SetColor(ColorId, tint);
            block.SetColor(BaseColorId, tint);
            quad.SetPropertyBlock(block);
        }

        private void EnsureQuad(Camera camera)
        {
            if (quad != null) return;
            block = new MaterialPropertyBlock();
            var node = GameObject.CreatePrimitive(PrimitiveType.Quad);
            node.name = "Comfort Vignette";
            Destroy(node.GetComponent<Collider>());
            node.layer = camera.gameObject.layer;
            node.transform.SetParent(camera.transform, false);
            float distance = camera.nearClipPlane + .02f;
            // Just larger than the eye's frustum at that distance, so the mask's dark rim sits at the view's edge.
            float height = 2f * distance * Mathf.Tan(Mathf.Min(camera.fieldOfView, 120f) * .5f * Mathf.Deg2Rad) * 1.1f;
            node.transform.localPosition = new Vector3(0f, 0f, distance);
            node.transform.localScale = new Vector3(height * Mathf.Max(1f, camera.aspect) * 1.05f, height, 1f);
            quad = node.GetComponent<MeshRenderer>();
            quad.sharedMaterial = material;
            quad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            quad.receiveShadows = false;
            quad.enabled = false;
        }
    }
}
