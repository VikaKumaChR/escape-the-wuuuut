using System.Globalization;
using UnityEngine;

namespace DepthLab.Pixel
{
    /// <summary>
    /// Box meshes with the built-in cube's geometry but world-scale UVs: on an object whose lossy scale equals the
    /// mesh size, one texture tile covers one metre on every face, so pixel textures keep a constant texel density.
    /// </summary>
    public static class PixelMeshUtility
    {
        public const float SizeStep = .05f;

        private static readonly Vector3[] FaceNormals =
            { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        // v grows along this axis: world up on the side faces, +Z on the top and bottom faces.
        private static readonly Vector3[] FaceUps =
            { Vector3.up, Vector3.up, Vector3.forward, Vector3.forward, Vector3.up, Vector3.up };

        public static Vector3 QuantizeSize(Vector3 size)
        {
            return new Vector3(Quantize(size.x), Quantize(size.y), Quantize(size.z));
        }

        public static string MeshName(Vector3 quantizedSize)
        {
            return string.Format(CultureInfo.InvariantCulture, "PixelBox_{0}x{1}x{2}",
                Centimetres(quantizedSize.x), Centimetres(quantizedSize.y), Centimetres(quantizedSize.z));
        }

        public static Mesh CreateBoxMesh(Vector3 size)
        {
            var span = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            var vertices = new Vector3[24];
            var uvs = new Vector2[24];
            var triangles = new int[36];
            for (int face = 0; face < 6; face++)
            {
                Vector3 normal = FaceNormals[face];
                Vector3 up = FaceUps[face];
                // Viewer's right when looking at the face from outside; Cross(up, right) == normal, which makes the
                // bottom-left, top-left, top-right order below clockwise (Unity's front-face winding).
                Vector3 right = Vector3.Cross(normal, up);
                float uSpan = Mathf.Abs(Vector3.Dot(right, span));
                float vSpan = Mathf.Abs(Vector3.Dot(up, span));
                int first = face * 4;
                for (int corner = 0; corner < 4; corner++)
                {
                    float x = corner < 2 ? -.5f : .5f;
                    float y = corner == 1 || corner == 2 ? .5f : -.5f;
                    vertices[first + corner] = normal * .5f + right * x + up * y;
                    uvs[first + corner] = new Vector2((x + .5f) * uSpan, (y + .5f) * vSpan);
                }
                int index = face * 6;
                triangles[index] = first;
                triangles[index + 1] = first + 1;
                triangles[index + 2] = first + 2;
                triangles[index + 3] = first;
                triangles[index + 4] = first + 2;
                triangles[index + 5] = first + 3;
            }
            var mesh = new Mesh { name = MeshName(span) };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float Quantize(float value)
        {
            float steps = Mathf.Floor(Mathf.Abs(value) / SizeStep + .5f);
            return Mathf.Max(steps, 1f) * SizeStep;
        }

        private static int Centimetres(float metres)
        {
            return Mathf.RoundToInt(Mathf.Abs(metres) * 100f);
        }
    }
}
