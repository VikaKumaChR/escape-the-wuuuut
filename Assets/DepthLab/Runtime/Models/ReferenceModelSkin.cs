using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace DepthLab.Models
{
    /// <summary>One bone of a converted skeleton: Unity-space inverse bind matrix (model space), parent index or -1.</summary>
    public sealed class ReferenceModelBone
    {
        public string name;
        public int parent;
        public Matrix4x4 inverseBind;
    }

    /// <summary>
    /// Reads the skeleton files written by Tools/pdx_to_unity.py for the human models (Assets/DepthLab/ReferenceModels/
    /// Skins/&lt;model&gt;.bytes), little-endian: "DLSK", int version (1), int bone count, per bone int length + UTF-8
    /// name, int parent, 16 floats (row-major inverse bind matrix); then int vertex count and per vertex 4 int bone
    /// indices + 4 float weights, in the same vertex order as the model's parts.
    /// </summary>
    public static class ReferenceModelSkin
    {
        public const int Version = 1;
        private const int MaxBones = 256;
        private const int MaxVertices = 1000000;

        public sealed class Data
        {
            public ReferenceModelBone[] bones;
            public BoneWeight[] weights;
        }

        public static Data Read(byte[] data)
        {
            if (!BitConverter.IsLittleEndian) throw new NotSupportedException("Skins need a little-endian host.");
            if (data == null || data.Length < 12 || data[0] != 'D' || data[1] != 'L' || data[2] != 'S' || data[3] != 'K')
                throw new InvalidDataException("Not a DepthLab skin.");
            int offset = 4;
            int version = Int(data, ref offset);
            if (version != Version) throw new InvalidDataException("Unsupported skin version " + version + ".");
            int boneCount = Int(data, ref offset);
            if (boneCount < 1 || boneCount > MaxBones) throw new InvalidDataException("Bad bone count " + boneCount + ".");
            var bones = new ReferenceModelBone[boneCount];
            for (int b = 0; b < boneCount; b++)
            {
                int length = Int(data, ref offset);
                Require(data, offset, length);
                string name = Encoding.UTF8.GetString(data, offset, length);
                offset += length;
                int parent = Int(data, ref offset);
                if (parent < -1 || parent >= b) throw new InvalidDataException("Bone " + name + " has a bad parent.");
                var matrix = new Matrix4x4();
                for (int row = 0; row < 4; row++)
                    for (int column = 0; column < 4; column++)
                        matrix[row, column] = Float(data, ref offset);
                bones[b] = new ReferenceModelBone { name = name, parent = parent, inverseBind = matrix };
            }
            int vertexCount = Int(data, ref offset);
            if (vertexCount < 1 || vertexCount > MaxVertices) throw new InvalidDataException("Bad vertex count.");
            var weights = new BoneWeight[vertexCount];
            for (int v = 0; v < vertexCount; v++)
            {
                int i0 = Int(data, ref offset), i1 = Int(data, ref offset), i2 = Int(data, ref offset), i3 = Int(data, ref offset);
                float w0 = Float(data, ref offset), w1 = Float(data, ref offset), w2 = Float(data, ref offset),
                    w3 = Float(data, ref offset);
                if (Mathf.Max(Mathf.Max(i0, i1), Mathf.Max(i2, i3)) >= boneCount || Mathf.Min(Mathf.Min(i0, i1), Mathf.Min(i2, i3)) < 0)
                    throw new InvalidDataException("Bone index out of range at vertex " + v + ".");
                weights[v] = new BoneWeight
                {
                    boneIndex0 = i0, boneIndex1 = i1, boneIndex2 = i2, boneIndex3 = i3,
                    weight0 = w0, weight1 = w1, weight2 = w2, weight3 = w3
                };
            }
            if (offset != data.Length) throw new InvalidDataException("Unexpected trailing data in skin.");
            return new Data { bones = bones, weights = weights };
        }

        private static int Int(byte[] data, ref int offset)
        {
            Require(data, offset, 4);
            int value = BitConverter.ToInt32(data, offset);
            offset += 4;
            return value;
        }

        private static float Float(byte[] data, ref int offset)
        {
            Require(data, offset, 4);
            float value = BitConverter.ToSingle(data, offset);
            offset += 4;
            return value;
        }

        private static void Require(byte[] data, int offset, int length)
        {
            if (length < 0 || offset < 0 || offset > data.Length - length)
                throw new InvalidDataException("Skin data is truncated.");
        }
    }
}
