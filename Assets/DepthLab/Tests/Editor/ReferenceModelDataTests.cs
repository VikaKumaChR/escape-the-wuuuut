using System.IO;
using System.Text;
using DepthLab.Models;
using NUnit.Framework;
using UnityEngine;

namespace DepthLab.Tests
{
    public class ReferenceModelDataTests
    {
        private const string MeshFolder = "Assets/DepthLab/ReferenceModels/Meshes";
        private const string TextureFolder = "Assets/DepthLab/ReferenceModels/Textures";

        [Test]
        public void Read_ReturnsTheEncodedPart()
        {
            ReferenceModelPart[] parts = ReferenceModelData.Read(Encode("Hull_AM", new[] { 0, 2, 1 }));
            Assert.That(parts, Has.Length.EqualTo(1));
            Assert.That(parts[0].texture, Is.EqualTo("Hull_AM"));
            Assert.That(parts[0].positions[1], Is.EqualTo(new Vector3(1f, 0f, 0f)));
            Assert.That(parts[0].normals[2], Is.EqualTo(new Vector3(0f, 0f, 1f)));
            Assert.That(parts[0].uvs[2], Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(parts[0].indices, Is.EqualTo(new[] { 0, 2, 1 }));
        }

        [Test]
        public void Read_RejectsTruncatedDataAndOutOfRangeIndices()
        {
            byte[] valid = Encode("Hull_AM", new[] { 0, 2, 1 });
            var truncated = new byte[valid.Length - 1];
            System.Array.Copy(valid, truncated, truncated.Length);
            Assert.Throws<InvalidDataException>(() => ReferenceModelData.Read(truncated));
            Assert.Throws<InvalidDataException>(() => ReferenceModelData.Read(Encode("Hull_AM", new[] { 0, 2, 3 })));
            byte[] wrongMagic = Encode("Hull_AM", new[] { 0, 2, 1 });
            wrongMagic[0] = (byte)'X';
            Assert.Throws<InvalidDataException>(() => ReferenceModelData.Read(wrongMagic));
        }

        // Textures the given meshes name but the Models folder does not ship (the Type 20 treads among them).
        private static readonly string[] MissingInGivenAssets = { "TAIhead2", "TAImilihelmet", "tank_threads_01_d" };

        [Test]
        public void ConvertedModels_AllParseAndFindTheirTextures()
        {
            string[] files = Directory.GetFiles(MeshFolder, "*.bytes");
            Assert.That(files, Is.Not.Empty);
            foreach (string file in files)
                foreach (ReferenceModelPart part in ReferenceModelData.Read(File.ReadAllBytes(file)))
                {
                    // The given Models folder ships TAI_militia_infantry without its head and helmet textures; those two
                    // parts render untextured (no textures may be generated for them). Anything else must be complete.
                    if (System.Array.IndexOf(MissingInGivenAssets, part.texture) >= 0) continue;
                    Assert.That(File.Exists(Path.Combine(TextureFolder, part.texture + ".png")), Is.True,
                        Path.GetFileName(file) + " needs " + part.texture + ".png");
                }
        }

        // One triangle: positions (0,0,0) (1,0,0) (0,1,0), all normals +Z, UVs (0,0) (1,0) (0,1).
        private static byte[] Encode(string texture, int[] indices)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Encoding.ASCII.GetBytes("DLRM"));
                writer.Write(ReferenceModelData.Version);
                writer.Write(1);
                byte[] name = Encoding.UTF8.GetBytes(texture);
                writer.Write(name.Length);
                writer.Write(name);
                writer.Write(3);
                writer.Write(indices.Length);
                foreach (float value in new[] { 0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f, 0f }) writer.Write(value);
                foreach (float value in new[] { 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 1f }) writer.Write(value);
                foreach (float value in new[] { 0f, 0f, 1f, 0f, 0f, 1f }) writer.Write(value);
                foreach (int index in indices) writer.Write(index);
                writer.Flush();
                return stream.ToArray();
            }
        }
    }
}
