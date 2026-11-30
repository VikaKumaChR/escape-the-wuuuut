using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Impossible space via change blindness: while the player walks the west corridor (P2) with the room behind or
    /// beside them and neither doorway in view, room A (door south, ducks) is swapped for room B (door north) in
    /// the same footprint. The player then re-enters "another" room that occupies the same coordinates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ImpossibleRoom : MonoBehaviour, IAbsurdResettable
    {
        public AbsurdAnnex annex;
        public GameObject roomA, roomB;
        [Range(-1f, 1f)] public float maxLookDot = .3f;
        public float cooldown = 1f;

        private readonly RaycastHit[] hits = new RaycastHit[8];
        private readonly Plane[] planes = new Plane[6];
        private float lastSwap = float.NegativeInfinity;

        public bool Armed { get; private set; }
        public bool IsRoomB { get; private set; }
        public int SwapCount { get; private set; }

        public void Arm()
        {
            Armed = true;
        }

        public void ResetState()
        {
            Armed = false;
            lastSwap = float.NegativeInfinity;
            SetRoomB(false);
            SwapCount = 0;
        }

        internal void Tick(AbsurdAnnex owner)
        {
            if (!Armed || IsRoomB || owner.Zone != AbsurdZone.P2) return;
            Camera camera = owner.App.headCamera;
            Transform head = camera.transform;
            Vector3 center = owner.transform.TransformPoint(AbsurdLayout.RoomCenter);
            float dot = ForcedPerspectiveMath.LookDot(head.forward, head.position, center);
            if (dot > maxLookDot) return;
            bool doorVisible = DoorVisible(owner, camera, AbsurdLayout.DoorA) || DoorVisible(owner, camera, AbsurdLayout.DoorB);
            if (!ForcedPerspectiveMath.CanSwap(true, dot, doorVisible, Time.time - lastSwap, maxLookDot, cooldown)) return;
            SetRoomB(true);
            owner.Log(new AbsurdEvent("swap", "room_b") { lookDot = dot, inView = 0 });
        }

        private bool DoorVisible(AbsurdAnnex owner, Camera camera, Vector3 localDoor)
        {
            Transform frame = owner.transform;
            Vector3 door = frame.TransformPoint(localDoor);
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            Vector3 size = frame.TransformVector(new Vector3(AbsurdLayout.DoorWidth + 1f, AbsurdLayout.DoorHeight + 1f,
                AbsurdLayout.DoorWidth + 1f));
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            if (!GeometryUtility.TestPlanesAABB(planes, new Bounds(door, size))) return false;
            Vector3 eye = camera.transform.position;
            Vector3 side = frame.right * (AbsurdLayout.DoorWidth * .45f);
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            return Clear(physics, eye, door) || Clear(physics, eye, door + side) || Clear(physics, eye, door - side);
        }

        private bool Clear(PhysicsScene physics, Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < .1f) return true;
            return !AbsurdPhysics.Raycast(physics, from, delta / distance, distance - .05f, hits, null, out _);
        }

        private void SetRoomB(bool value)
        {
            IsRoomB = value;
            if (roomA != null) roomA.SetActive(!value);
            if (roomB != null) roomB.SetActive(value);
            if (value)
            {
                SwapCount++;
                lastSwap = Time.time;
            }
            Physics.SyncTransforms();
        }
    }
}
