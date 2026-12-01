using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace DepthLab.Models
{
    /// <summary>One textured part of a converted reference model; vertices are in Unity space and face +Z.</summary>
    public sealed class ReferenceModelPart
    {
        public string texture;
        public Vector3[] positions;
        public Vector3[] normals;
        public Vector2[] uvs;
        public int[] indices;
    }

    /// <summary>
    /// Reads the ".bytes" files converted from the project's Models folder (Paradox pdxasset ".mesh"), little-endian:
    /// "DLRM", int version (1), int part count, then per part: int length + UTF-8 texture stem, int vertex count,
    /// int index count, float positions[3n], normals[3n], UVs[2n] and int part-local indices.
    /// </summary>
    public static class ReferenceModelData
    {
        public const int Version = 1;
        private const int MaxParts = 64;
        private const int MaxVertices = 1000000;
        private const int MaxIndices = 6000000;

        public static ReferenceModelPart[] Read(byte[] data)
        {
            if (!BitConverter.IsLittleEndian) throw new NotSupportedException("Reference models need a little-endian host.");
            if (data == null || data.Length < 12 || data[0] != 'D' || data[1] != 'L' || data[2] != 'R' || data[3] != 'M')
                throw new InvalidDataException("Not a DepthLab reference model.");
            int offset = 4;
            int version = Int(data, ref offset);
            if (version != Version) throw new InvalidDataException("Unsupported reference model version " + version + ".");
            int count = Int(data, ref offset);
            if (count < 1 || count > MaxParts) throw new InvalidDataException("Bad part count " + count + ".");
            var parts = new ReferenceModelPart[count];
            for (int p = 0; p < count; p++)
            {
                int nameLength = Int(data, ref offset);
                Require(data, offset, nameLength);
                string texture = Encoding.UTF8.GetString(data, offset, nameLength);
                offset += nameLength;
                int vertexCount = Int(data, ref offset);
                int indexCount = Int(data, ref offset);
                if (vertexCount < 3 || vertexCount > MaxVertices || indexCount < 3 || indexCount > MaxIndices ||
                    indexCount % 3 != 0)
                    throw new InvalidDataException("Bad vertex or index count in part " + p + ".");
                float[] positions = Floats(data, ref offset, vertexCount * 3);
                float[] normals = Floats(data, ref offset, vertexCount * 3);
                float[] uvs = Floats(data, ref offset, vertexCount * 2);
                var indices = new int[indexCount];
                Require(data, offset, indexCount * 4);
                Buffer.BlockCopy(data, offset, indices, 0, indexCount * 4);
                offset += indexCount * 4;
                foreach (int index in indices)
                    if (index < 0 || index >= vertexCount)
                        throw new InvalidDataException("Index out of range in part " + p + ".");
                parts[p] = new ReferenceModelPart
                {
                    texture = texture,
                    positions = Vector3s(positions),
                    normals = Vector3s(normals),
                    uvs = Vector2s(uvs),
                    indices = indices
                };
            }
            if (offset != data.Length) throw new InvalidDataException("Unexpected trailing data in reference model.");
            return parts;
        }

        private static int Int(byte[] data, ref int offset)
        {
            Require(data, offset, 4);
            int value = BitConverter.ToInt32(data, offset);
            offset += 4;
            return value;
        }

        private static float[] Floats(byte[] data, ref int offset, int count)
        {
            Require(data, offset, count * 4);
            var values = new float[count];
            Buffer.BlockCopy(data, offset, values, 0, count * 4);
            offset += count * 4;
            return values;
        }

        private static void Require(byte[] data, int offset, int length)
        {
            if (length < 0 || offset < 0 || offset > data.Length - length)
                throw new InvalidDataException("Reference model data is truncated.");
        }

        private static Vector3[] Vector3s(float[] values)
        {
            var vectors = new Vector3[values.Length / 3];
            for (int i = 0; i < vectors.Length; i++)
                vectors[i] = new Vector3(values[3 * i], values[3 * i + 1], values[3 * i + 2]);
            return vectors;
        }

        private static Vector2[] Vector2s(float[] values)
        {
            var vectors = new Vector2[values.Length / 2];
            for (int i = 0; i < vectors.Length; i++)
                vectors[i] = new Vector2(values[2 * i], values[2 * i + 1]);
            return vectors;
        }
    }
}
