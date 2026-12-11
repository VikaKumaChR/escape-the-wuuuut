using System.Collections.Generic;
using DepthLab.Absurd;
using UnityEngine;

namespace DepthLab.Editor
{
    /// <summary>
    /// Round 4 (user notes of 2026-12-11), annex side: smaller, quieter signs (see Label3D) and direction arrows
    /// on the walls instead of more signs. Arrows sit only on hall and corridor walls (and the quiz room's breach
    /// wall), never on the walls that swap with the impossible room, so they cannot give the swap away.
    /// </summary>
    public static partial class AbsurdAnnexBuilder
    {
        /// <summary>Signs are drawn at this fraction of their old size.</summary>
        private const float SignScale = .45f;
        private const float ArrowHeight = 1.35f;
        // Proud of the wall face, never coplanar with it (the z-fighting audit); the outline sits between the two.
        private const float ArrowLift = .014f;
        private const float OutlineLift = .007f;

        private static Material QuietTrim()
        {
            Color amber = FinalRoundAssets.Style.Amber;
            return Unlit("Absurd Placard Trim Dim", new Color(amber.r * .5f, amber.g * .5f, amber.b * .5f));
        }

        private static void BuildGuideArrows(Transform root, AbsurdAnnex annex, Transform roomB)
        {
            Transform arrows = Group(root, "Guide Arrows");
            var groups = new List<AbsurdGuideArrows.Group>();
            Transform Stage(string name, AbsurdStage from, AbsurdStage until, Transform parent = null)
            {
                Transform group = Group(parent != null ? parent : arrows, name);
                groups.Add(new AbsurdGuideArrows.Group { arrows = group.gameObject, from = from, until = until });
                return group;
            }

            Vector3 north = Vector3.forward, south = Vector3.back, east = Vector3.right, west = Vector3.left;
            float half = Wall * .5f;

            // Lobby: on the hall's south wall either side of the hall door, pointing at it.
            Transform lobby = Stage("Lobby To Hall Door", AbsurdStage.Plate, AbsurdStage.Done);
            Arrow(lobby, "Arrow West Of Door", new Vector3(-2.4f, ArrowHeight, 7f - half), south, east);
            Arrow(lobby, "Arrow East Of Door", new Vector3(2.4f, ArrowHeight, 7f - half), south, west);

            // Hall, east wall: on toward the key ledge at the far end.
            Transform ledge = Stage("Hall To Ledge", AbsurdStage.Plate, AbsurdStage.Socket);
            Arrow(ledge, "Arrow East Wall South", new Vector3(6f - half, ArrowHeight, 12.5f), west, north);
            Arrow(ledge, "Arrow East Wall North", new Vector3(6f - half, ArrowHeight, 27f), west, north);

            // Hall, west wall: the key socket and the corridor door, once the key is out of the water.
            Transform corridorDoor = Stage("Hall To Corridor Door", AbsurdStage.Socket, AbsurdStage.Done);
            Arrow(corridorDoor, "Arrow West Wall South", new Vector3(-6f + half, ArrowHeight, 12.2f), east, north);
            Arrow(corridorDoor, "Arrow West Wall North", new Vector3(-6f + half, ArrowHeight, 19.4f), east, south);

            // Corridor P1: west to the duck room door.
            Transform duckRoom = Stage("Corridor To Duck Room", AbsurdStage.Ducks, AbsurdStage.Done);
            Arrow(duckRoom, "Arrow P1 South", new Vector3(-8.2f, ArrowHeight, 15.5f + half), north, west);
            Arrow(duckRoom, "Arrow P1 North East", new Vector3(-7.05f, ArrowHeight, 18f - half), south, west);

            // After the ducks: round the U (west, north, east) to the room's other door.
            Transform loop = Stage("Corridor Loop", AbsurdStage.Walk, AbsurdStage.Point);
            Arrow(loop, "Arrow P1 South West", new Vector3(-14.5f, ArrowHeight, 15.5f + half), north, west);
            Arrow(loop, "Arrow West Wall Corner", new Vector3(-18.5f + half, ArrowHeight, 16.75f), east, north);
            Arrow(loop, "Arrow P2 West Wall", new Vector3(-18.5f + half, ArrowHeight, 22f), east, north);
            Arrow(loop, "Arrow P3 North West", new Vector3(-17.2f, ArrowHeight, 28.5f - half), south, east);
            Arrow(loop, "Arrow P3 North East", new Vector3(-13.6f, ArrowHeight, 28.5f - half), south, east);

            // Quiz room (room B only): both sides of the blocked exit point at it during the finale.
            if (roomB != null)
            {
                Transform exit = Stage("Quiz Room To Exit", AbsurdStage.Finale, AbsurdStage.Done, roomB);
                Arrow(exit, "Arrow Exit West", new Vector3(-13.3f, ArrowHeight, 18f + half), north, east);
                Arrow(exit, "Arrow Exit East", new Vector3(-8.7f, ArrowHeight, 18f + half), north, west);
            }

            AbsurdGuideArrows guide = arrows.gameObject.AddComponent<AbsurdGuideArrows>();
            guide.annex = annex;
            guide.groups = groups.ToArray();
        }

        /// <summary>
        /// A flat arrow on a wall: <paramref name="wallFace"/> is a point on the wall's face, <paramref name="normal"/>
        /// points out of the wall into the walkable space, <paramref name="direction"/> is where the arrow points.
        /// Muted amber on a dark outline, about 0.7 m long.
        /// </summary>
        private static void Arrow(Transform parent, string name, Vector3 wallFace, Vector3 normal, Vector3 direction)
        {
            Vector3 forward = -normal;
            Quaternion rotation = Quaternion.LookRotation(forward, Vector3.Cross(forward, direction));
            Mesh mesh = ArrowMesh();
            MeshObject(parent, name + " Outline", mesh, ArrowOutline(), wallFace + normal * OutlineLift, rotation,
                new Vector3(1.12f, 1.25f, 1f), false);
            MeshObject(parent, name, mesh, ArrowFace(), wallFace + normal * ArrowLift, rotation, Vector3.one, false);
        }

        private static Material ArrowFace()
        {
            Color amber = FinalRoundAssets.Style.Amber;
            return Unlit("Absurd Guide Arrow NoPixel", new Color(amber.r * .72f, amber.g * .72f, amber.b * .72f));
        }

        private static Material ArrowOutline() => Unlit("Absurd Guide Arrow Outline NoPixel", new Color(.03f, .035f, .04f));

        /// <summary>Arrow pointing +X in the XY plane, facing -Z (Unity's quad convention), 0.7 m by 0.32 m.</summary>
        private static Mesh ArrowMesh()
        {
            return MeshAsset("Guide Arrow", mesh =>
            {
                mesh.SetVertices(new[]
                {
                    new Vector3(-.35f, -.065f, 0f), new Vector3(.06f, -.065f, 0f), new Vector3(-.35f, .065f, 0f),
                    new Vector3(.06f, .065f, 0f), new Vector3(.06f, -.16f, 0f), new Vector3(.06f, .16f, 0f),
                    new Vector3(.35f, 0f, 0f)
                });
                mesh.SetUVs(0, new[]
                {
                    new Vector2(0f, .3f), new Vector2(.6f, .3f), new Vector2(0f, .7f), new Vector2(.6f, .7f),
                    new Vector2(.6f, 0f), new Vector2(.6f, 1f), new Vector2(1f, .5f)
                });
                // Wound so the front face looks along -Z.
                mesh.SetTriangles(new[] { 0, 2, 3, 0, 3, 1, 4, 5, 6 }, 0);
                mesh.RecalculateNormals();
            });
        }
    }
}
