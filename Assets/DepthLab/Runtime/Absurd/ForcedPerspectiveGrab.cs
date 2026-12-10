using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Superliminal-style forced perspective. While held the prop keeps its visual angle and slides along the eye ray
    /// until its far face meets the first surface, so aiming at a far wall makes it huge and a near one tiny.
    /// The eye supplies the projection centre; the aim point comes from the cursor (desktop) or controller ray (Quest).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AbsurdBody))]
    public sealed class ForcedPerspectiveGrab : MonoBehaviour, IAbsurdClickable, IAbsurdHolder
    {
        public const float MaxGrabDistance = 4.5f;
        public const float NearClearance = .3f;
        public const float FarDistance = 30f;
        public const float MaxRayDistance = 60f;
        private const int BisectSteps = 8;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private readonly Collider[] overlaps = new Collider[16];
        private AbsurdBody body;
        private AbsurdPointer holder;
        private Quaternion offset = Quaternion.identity;
        private Vector3 halfAtGrab;
        private float distanceAtGrab, ratioAtGrab;

        public bool IsHeld => holder != null;

        private AbsurdBody Prop
        {
            get
            {
                if (body == null) body = GetComponent<AbsurdBody>();
                return body;
            }
        }

        public bool CanClick(AbsurdPointer pointer, RaycastHit hit)
        {
            AbsurdBody prop = Prop;
            if (prop == null || prop.annex == null || !prop.annex.Active || prop.Locked || holder != null) return false;
            if (prop.Held && !(prop.Owner is FishingRod)) return false;
            if (!prop.grabBeforeCatch && !prop.Caught) return false;
            return Vector3.Distance(prop.annex.App.Head.position, hit.point) <= MaxGrabDistance;
        }

        public void Click(AbsurdPointer pointer, RaycastHit hit)
        {
            AbsurdBody prop = Prop;
            AbsurdAnnex annex = prop.annex;
            if (prop.Owner is FishingRod rod) rod.Detach(prop);
            prop.Acquire(this);
            Transform head = annex.App.Head;
            Vector3 eye = head.position;
            Vector3 center = prop.Center;
            distanceAtGrab = Mathf.Max(.05f, Vector3.Distance(eye, center));
            ratioAtGrab = prop.Ratio;
            halfAtGrab = prop.HalfExtents;
            Quaternion toHead = Quaternion.Inverse(head.rotation);
            offset = Quaternion.FromToRotation(toHead * (hit.point - eye), toHead * (center - eye));
            holder = pointer;
            pointer.Holder = this;
            pointer.Haptic(.3f, .05f);
            if (annex.Sfx != null) annex.Sfx.Play(SfxKind.Pickup, center, .8f);
            Log("grab", pointer, null);
            annex.OnGrabbed(prop);
        }

        public void Tick(AbsurdPointer pointer, float deltaTime)
        {
            AbsurdBody prop = Prop;
            if (pointer != holder || prop == null || !ReferenceEquals(prop.Owner, this))
            {
                if (ReferenceEquals(pointer.Holder, this)) pointer.Holder = null;
                if (pointer == holder) holder = null;
                return;
            }
            Transform head = prop.annex.App.Head;
            Vector3 eye = head.position;
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            Vector3 aim = AbsurdPhysics.Raycast(physics, pointer.Ray.origin, pointer.Ray.direction, MaxRayDistance, hits,
                null, out RaycastHit aimHit) ? aimHit.point : pointer.Ray.GetPoint(FarDistance);
            Vector3 direction = head.rotation * (offset * (Quaternion.Inverse(head.rotation) * (aim - eye)));
            if (direction.sqrMagnitude < 1e-6f) return;
            direction.Normalize();

            float surface = AbsurdPhysics.Raycast(physics, eye, direction, MaxRayDistance, hits, null,
                out RaycastHit gazeHit) ? gazeHit.distance : FarDistance;
            Quaternion rotation = transform.rotation;
            float halfDepth = ForcedPerspectiveMath.HalfDepthAlong(halfAtGrab, rotation, direction);
            float near = ForcedPerspectiveMath.NearLimit(NearClearance, distanceAtGrab, halfDepth);
            float minimum = Mathf.Max(near, distanceAtGrab * prop.minRatio / ratioAtGrab);
            float maximum = Mathf.Max(minimum, distanceAtGrab * prop.maxRatio / ratioAtGrab);
            float target = Mathf.Clamp(ForcedPerspectiveMath.PlacementDistance(surface, distanceAtGrab, halfDepth),
                minimum, maximum);

            // Oblique surfaces can still cut a corner: back off toward the eye until the box fits.
            if (Blocked(physics, eye, direction, target, rotation))
            {
                if (Blocked(physics, eye, direction, minimum, rotation)) return;
                float low = minimum, high = target;
                for (int i = 0; i < BisectSteps; i++)
                {
                    float middle = (low + high) * .5f;
                    if (Blocked(physics, eye, direction, middle, rotation)) high = middle;
                    else low = middle;
                }
                target = low;
            }

            prop.SetScaleRatio(ratioAtGrab * target / distanceAtGrab);
            transform.position = eye + direction * target - transform.TransformVector(prop.Box.center);
        }

        public void Release(AbsurdPointer pointer, bool cancelled)
        {
            if (holder == null || pointer != holder) return;
            holder = null;
            if (ReferenceEquals(pointer.Holder, this)) pointer.Holder = null;
            AbsurdBody prop = Prop;
            if (prop == null || !ReferenceEquals(prop.Owner, this)) return;
            prop.ReleaseOwner(this);
            pointer.Haptic(.2f, .04f);
            Log("release", pointer, cancelled ? "cancelled" : "released");
        }

        private void OnDisable()
        {
            if (holder != null) Release(holder, true);
        }

        private bool Blocked(PhysicsScene physics, Vector3 eye, Vector3 direction, float distance, Quaternion rotation)
        {
            Vector3 extents = halfAtGrab * (distance / distanceAtGrab * .98f);
            return AbsurdPhysics.Overlaps(physics, eye + direction * distance, extents, rotation, overlaps, Prop.Box);
        }

        private void Log(string name, AbsurdPointer pointer, string response)
        {
            AbsurdBody prop = Prop;
            float distance = Vector3.Distance(prop.annex.App.Head.position, prop.Center);
            prop.annex.Log(new AbsurdEvent(name, prop.id)
            {
                distance = distance,
                scaleRatio = prop.Ratio,
                mass = prop.Body.mass,
                visualAngle = ForcedPerspectiveMath.VisualAngleDeg(prop.Size, distance),
                inputMode = pointer.InputMode,
                response = response
            });
        }
    }
}
