using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>Allocation-free physics queries that ignore triggers, the player rig and one optional collider.</summary>
    internal static class AbsurdPhysics
    {
        public static bool IsPlayer(Collider collider)
        {
            DepthLabApp app = DepthLabApp.Instance;
            if (app == null || collider == null) return false;
            if (app.playerRoot != null && collider.transform.IsChildOf(app.playerRoot)) return true;
            return app.input != null && collider == app.input.motor;
        }

        public static bool Raycast(PhysicsScene physics, Vector3 origin, Vector3 direction, float maxDistance,
            RaycastHit[] buffer, Collider ignore, out RaycastHit nearest)
        {
            nearest = default;
            if (direction.sqrMagnitude < 1e-8f || !(maxDistance > 0f)) return false;
            int count = physics.Raycast(origin, direction.normalized, buffer, maxDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return Nearest(buffer, count, ignore, out nearest);
        }

        /// <summary>Sphere sweep; a hit at distance 0 (start overlap) reports the sweep origin as its point.</summary>
        public static bool SphereCast(PhysicsScene physics, Vector3 origin, float radius, Vector3 direction,
            float maxDistance, RaycastHit[] buffer, Collider ignore, out RaycastHit nearest)
        {
            nearest = default;
            if (direction.sqrMagnitude < 1e-8f || !(maxDistance > 0f)) return false;
            int count = physics.SphereCast(origin, radius, direction.normalized, buffer, maxDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (!Nearest(buffer, count, ignore, out nearest)) return false;
            if (nearest.distance <= 0f) nearest.point = origin;
            return true;
        }

        public static bool Overlaps(PhysicsScene physics, Vector3 center, Vector3 halfExtents, Quaternion rotation,
            Collider[] buffer, Collider ignore)
        {
            int count = physics.OverlapBox(center, halfExtents, buffer, rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = buffer[i];
                if (collider == null || collider == ignore || IsPlayer(collider)) continue;
                return true;
            }
            return false;
        }

        private static bool Nearest(RaycastHit[] buffer, int count, Collider ignore, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.PositiveInfinity;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = buffer[i];
                if (hit.collider == null || hit.collider == ignore || IsPlayer(hit.collider)) continue;
                if (hit.distance >= best) continue;
                best = hit.distance;
                nearest = hit;
                found = true;
            }
            return found;
        }
    }
}
