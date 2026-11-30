using UnityEngine;

namespace DepthLab.Absurd
{
    public enum AbsurdZone { Outside, Lobby, Hall, P1, P2, P3, Room }

    /// <summary>
    /// Annex floor plan in annex-local metres: spawn faces +Z, the floor top is y = 0, west is -X.
    /// Rects store (x, z). P1 → P2 → P3 is a U-shaped corridor around the impossible room; the swap
    /// happens in P2, where neither room door can be seen.
    /// </summary>
    public static class AbsurdLayout
    {
        public static readonly Vector3 WorldOrigin = new Vector3(60f, 0f, 0f);
        public static readonly Vector3 Spawn = new Vector3(0f, 0f, -2.5f);

        public static readonly Rect Lobby = Rect.MinMaxRect(-5f, -5f, 5f, 7f);
        public static readonly Rect Hall = Rect.MinMaxRect(-6f, 7f, 6f, 40f);
        public static readonly Rect P1 = Rect.MinMaxRect(-18.5f, 15.5f, -6f, 18f);
        public static readonly Rect P2 = Rect.MinMaxRect(-18.5f, 18f, -16f, 26f);
        public static readonly Rect P3 = Rect.MinMaxRect(-18.5f, 26f, -8f, 28.5f);
        public static readonly Rect Room = Rect.MinMaxRect(-14f, 18f, -8f, 26f);

        public const float LobbyWallHeight = 4f;
        public const float HallWallHeight = 6f;
        public const float RoomWallHeight = 3f;
        public const float DoorWidth = 2f;
        public const float DoorHeight = 2.4f;

        public static readonly Vector3 RoomCenter = new Vector3(-11f, 1.2f, 22f);
        public static readonly Vector3 DoorA = new Vector3(-11f, 1.2f, 18f);
        public static readonly Vector3 DoorB = new Vector3(-11f, 1.2f, 26f);
        /// <summary>Eye point in door A used to give the five ducks the same visual angle.</summary>
        public static readonly Vector3 DuckEye = new Vector3(-11f, 1.6f, 18f);

        public static AbsurdZone ZoneAt(Vector3 local)
        {
            if (local.y < -3f || local.y > 12f) return AbsurdZone.Outside;
            Vector2 point = new Vector2(local.x, local.z);
            if (Room.Contains(point)) return AbsurdZone.Room;
            if (P2.Contains(point)) return AbsurdZone.P2;
            if (P3.Contains(point)) return AbsurdZone.P3;
            if (P1.Contains(point)) return AbsurdZone.P1;
            if (Lobby.Contains(point)) return AbsurdZone.Lobby;
            if (Hall.Contains(point)) return AbsurdZone.Hall;
            return AbsurdZone.Outside;
        }

        /// <summary>Walkable rectangle (x, z) of a zone; false for Outside.</summary>
        public static bool TryGetRect(AbsurdZone zone, out Rect rect)
        {
            switch (zone)
            {
                case AbsurdZone.Lobby: rect = Lobby; return true;
                case AbsurdZone.Hall: rect = Hall; return true;
                case AbsurdZone.P1: rect = P1; return true;
                case AbsurdZone.P2: rect = P2; return true;
                case AbsurdZone.P3: rect = P3; return true;
                case AbsurdZone.Room: rect = Room; return true;
                default: rect = default; return false;
            }
        }

        /// <summary>Value of the CSV room column.</summary>
        public static string RoomName(AbsurdZone zone, bool roomB)
        {
            switch (zone)
            {
                case AbsurdZone.Lobby: return "lobby";
                case AbsurdZone.Hall: return "hall";
                case AbsurdZone.P1: return "p1";
                case AbsurdZone.P2: return "p2";
                case AbsurdZone.P3: return "p3";
                case AbsurdZone.Room: return roomB ? "room_b" : "room_a";
                default: return "outside";
            }
        }

        /// <summary>Sizes of objects that subtend the same visual angle from <paramref name="eye"/>.</summary>
        public static float EqualAngleSize(float referenceSize, float referenceDistance, float distance)
        {
            return referenceDistance <= 0f ? referenceSize : referenceSize * distance / referenceDistance;
        }
    }
}
