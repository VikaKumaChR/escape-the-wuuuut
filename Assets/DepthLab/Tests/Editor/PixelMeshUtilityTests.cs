using DepthLab.Pixel;
using NUnit.Framework;
using UnityEngine;

namespace DepthLab.Tests
{
    public class PixelMeshUtilityTests
    {
        private static readonly Vector3 Size = new Vector3(1.2f, 2.5f, .5f);
        private Mesh mesh;

        [SetUp]
        public void CreateMesh()
        {
            mesh = PixelMeshUtility.CreateBoxMesh(Size);
        }

        [TearDown]
        public void DestroyMesh()
        {
            if (mesh != null)
                Object.DestroyImmediate(mesh);
        }

        [TestCase(1.21f, 1.2f)]
        [TestCase(1.23f, 1.25f)]
        [TestCase(-2.49f, 2.5f)]
        [TestCase(.02f, .05f)]
        [TestCase(0f, .05f)]
        public void QuantizeSize_RoundsMagnitudeToNearestStepWithOneStepMinimum(float value, float expected)
        {
            Vector3 size = PixelMeshUtility.QuantizeSize(new Vector3(value, -value, value));

            Assert.That(size.x, Is.EqualTo(expected).Within(1e-5f));
            Assert.That(size.y, Is.EqualTo(expected).Within(1e-5f));
            Assert.That(size.z, Is.EqualTo(expected).Within(1e-5f));
        }

        [Test]
        public void CreateBoxMesh_MatchesBuiltinCubeTopologyBoundsAndName()
        {
            Assert.That(mesh.vertexCount, Is.EqualTo(24));
            Assert.That(mesh.triangles.Length, Is.EqualTo(36));
            Assert.That(Vector3.Distance(mesh.bounds.center, Vector3.zero), Is.LessThan(1e-6f));
            Assert.That(Vector3.Distance(mesh.bounds.size, Vector3.one), Is.LessThan(1e-6f));
            Assert.That(mesh.name, Is.EqualTo("PixelBox_120x250x50"));
        }

        [Test]
        public void CreateBoxMesh_TopFaceTilesOncePerMetreOfSizeXZ()
        {
            Vector3[] normals = mesh.normals;
            Vector2[] uv = mesh.uv;
            Vector2 min = Vector2.one * float.MaxValue;
            Vector2 max = Vector2.one * float.MinValue;
            for (int i = 0; i < uv.Length; i++)
            {
                if (Vector3.Dot(normals[i], Vector3.up) < .99f) continue;
                min = Vector2.Min(min, uv[i]);
                max = Vector2.Max(max, uv[i]);
            }

            Assert.That(min.x, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(min.y, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(max.x, Is.EqualTo(Size.x).Within(1e-5f));
            Assert.That(max.y, Is.EqualTo(Size.z).Within(1e-5f));
        }

        [TestCase(1f, 0f)]
        [TestCase(-1f, 0f)]
        [TestCase(0f, 1f)]
        [TestCase(0f, -1f)]
        public void CreateBoxMesh_SideFaceVRisesWithHeightAcrossSizeY(float normalX, float normalZ)
        {
            var side = new Vector3(normalX, 0f, normalZ);
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector2[] uv = mesh.uv;
            int corners = 0;
            for (int i = 0; i < uv.Length; i++)
            {
                if (Vector3.Dot(normals[i], side) < .99f) continue;
                Assert.That(uv[i].y, Is.EqualTo((vertices[i].y + .5f) * Size.y).Within(1e-5f));
                corners++;
            }

            Assert.That(corners, Is.EqualTo(4));
        }

        [Test]
        public void CreateBoxMesh_TrianglesFaceOutwardWithUnmirroredUvs()
        {
            Vector3[] vertices = mesh.vertices;
            Vector2[] uv = mesh.uv;
            int[] triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                // Unity front faces wind clockwise seen from outside, so Cross(b - a, c - a) points outward.
                Vector3 normal = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                Vector3 centre = (vertices[a] + vertices[b] + vertices[c]) / 3f;
                Assert.That(Vector3.Dot(normal, centre), Is.GreaterThan(0f));
                // Clockwise in UV space too means u runs to the viewer's right: no mirrored texture.
                Vector2 ab = uv[b] - uv[a];
                Vector2 ac = uv[c] - uv[a];
                Assert.That(ab.x * ac.y - ab.y * ac.x, Is.LessThan(0f));
            }
        }
    }
}
