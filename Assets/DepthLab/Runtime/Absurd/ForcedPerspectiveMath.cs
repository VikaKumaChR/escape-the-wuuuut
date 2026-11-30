using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Scene-free maths for the absurd annex. Every perceptual rule lives here so edit-mode tests can pin it.
    /// </summary>
    public static class ForcedPerspectiveMath
    {
        public const float MinMass = .05f;
        public const float MaxMass = 5000f;

        /// <summary>Superliminal rule: constant visual angle, so linear size grows in proportion to distance.</summary>
        public static float ScaleForDistance(float scaleAtGrab, float distanceAtGrab, float distance)
        {
            if (distanceAtGrab <= 1e-4f || float.IsNaN(distance) || float.IsInfinity(distance)) return scaleAtGrab;
            return scaleAtGrab * Mathf.Max(0f, distance) / distanceAtGrab;
        }

        /// <summary>
        /// Centre distance at which the far face touches a surface D metres away along the gaze ray.
        /// The half-depth h0 measured at grab distance d0 scales with distance: d + h0 * d / d0 = D.
        /// </summary>
        public static float PlacementDistance(float hitDistance, float distanceAtGrab, float halfDepthAtGrab)
        {
            if (distanceAtGrab <= 1e-4f) return hitDistance;
            return hitDistance * distanceAtGrab / (distanceAtGrab + Mathf.Max(0f, halfDepthAtGrab));
        }

        /// <summary>
        /// Smallest centre distance that keeps the near face <paramref name="clearance"/> metres from the eye:
        /// d - h0 * d / d0 >= c. An object deeper than its grab distance can never clear by scaling, so use an offset.
        /// </summary>
        public static float NearLimit(float clearance, float distanceAtGrab, float halfDepthAtGrab)
        {
            if (distanceAtGrab <= halfDepthAtGrab + 1e-4f) return clearance + Mathf.Max(0f, halfDepthAtGrab);
            return clearance * distanceAtGrab / (distanceAtGrab - halfDepthAtGrab);
        }

        /// <summary>Half extent of an oriented box measured along a direction (box support function).</summary>
        public static float HalfDepthAlong(Vector3 halfExtents, Quaternion rotation, Vector3 direction)
        {
            if (direction.sqrMagnitude < 1e-8f) return 0f;
            direction.Normalize();
            return Mathf.Abs(Vector3.Dot(rotation * Vector3.right, direction)) * Mathf.Abs(halfExtents.x) +
                   Mathf.Abs(Vector3.Dot(rotation * Vector3.up, direction)) * Mathf.Abs(halfExtents.y) +
                   Mathf.Abs(Vector3.Dot(rotation * Vector3.forward, direction)) * Mathf.Abs(halfExtents.z);
        }

        /// <summary>Mass follows volume (m0 * r^3), clamped so PhysX stays stable.</summary>
        public static float MassForScale(float baseMass, float ratio)
        {
            float mass = baseMass * ratio * ratio * ratio;
            if (float.IsNaN(mass) || float.IsInfinity(mass)) return MaxMass;
            return Mathf.Clamp(mass, MinMass, MaxMass);
        }

        /// <summary>Visual angle in degrees subtended by an extent at a distance; NaN when the distance is not positive.</summary>
        public static float VisualAngleDeg(float size, float distance)
        {
            if (!(distance > 0f)) return float.NaN;
            return 2f * Mathf.Atan(size / (2f * distance)) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Signed rotation (degrees) of <paramref name="current"/> relative to <paramref name="previous"/> about the
        /// previous forward axis. Swing-twist decomposition, so pointing the controller elsewhere is not a twist.
        /// </summary>
        public static float TwistAboutForward(Quaternion previous, Quaternion current)
        {
            Quaternion delta = Quaternion.Inverse(previous) * current;
            if (Mathf.Abs(delta.z) < 1e-7f && Mathf.Abs(delta.w) < 1e-7f) return 0f;
            return Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(delta.z, delta.w) * Mathf.Rad2Deg);
        }

        /// <summary>Wheel notches from the Input System scroll value: 1 per notch normalised, 120 per notch on raw Windows.</summary>
        public static float ScrollNotches(float scrollY)
        {
            return Mathf.Abs(scrollY) > 10f ? scrollY / 120f : scrollY;
        }

        /// <summary>Desktop cast: holding the button longer throws faster, 4 to 16 m/s over 1.2 s.</summary>
        public static float DesktopCastSpeed(float chargeSeconds)
        {
            return Mathf.Lerp(4f, 16f, Mathf.Clamp01(chargeSeconds / 1.2f));
        }

        /// <summary>
        /// Low-arc launch elevation (radians) that lands a projectile of speed v at horizontal distance x and
        /// height y under gravity g. NaN when the target is out of reach.
        /// </summary>
        public static float LaunchElevation(float x, float y, float speed, float gravity)
        {
            if (!(speed > 0f) || !(gravity > 0f) || float.IsNaN(x) || float.IsNaN(y)) return float.NaN;
            if (x < 1e-3f) return y >= 0f ? Mathf.PI * .5f : -Mathf.PI * .5f;
            float v2 = speed * speed;
            float discriminant = v2 * v2 - gravity * (gravity * x * x + 2f * y * v2);
            if (discriminant < 0f) return float.NaN;
            return Mathf.Atan((v2 - Mathf.Sqrt(discriminant)) / (gravity * x));
        }

        /// <summary>Planar (XZ) cosine between head forward and the direction to a target; 1 when undefined.</summary>
        public static float LookDot(Vector3 headForward, Vector3 headPosition, Vector3 target)
        {
            Vector3 forward = new Vector3(headForward.x, 0f, headForward.z);
            Vector3 toTarget = new Vector3(target.x - headPosition.x, 0f, target.z - headPosition.z);
            if (forward.sqrMagnitude < 1e-6f || toTarget.sqrMagnitude < 1e-6f) return 1f;
            return Vector3.Dot(forward.normalized, toTarget.normalized);
        }

        /// <summary>Change-blindness gate: swap only in the zone, with the changed room behind the player and unseen.</summary>
        public static bool CanSwap(bool inZone, float lookDot, bool doorVisible, float secondsSinceLastSwap,
            float maxDot = .3f, float cooldown = 1f)
        {
            return inZone && !doorVisible && lookDot <= maxDot && secondsSinceLastSwap >= cooldown;
        }

        /// <summary>Signed horizontal pointing error in degrees; positive means the pointer is right of the target.</summary>
        public static float SignedAzimuthError(Vector3 origin, Vector3 pointing, Vector3 target)
        {
            Vector3 aim = new Vector3(pointing.x, 0f, pointing.z);
            Vector3 toTarget = new Vector3(target.x - origin.x, 0f, target.z - origin.z);
            if (aim.sqrMagnitude < 1e-6f || toTarget.sqrMagnitude < 1e-6f) return float.NaN;
            return Vector3.SignedAngle(toTarget, aim, Vector3.up);
        }
    }
}
