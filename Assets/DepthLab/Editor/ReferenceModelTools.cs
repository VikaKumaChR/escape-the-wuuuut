using System;
using System.Collections.Generic;
using System.IO;
using DepthLab.Models;
using DepthLab.Pixel;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DepthLab.Editor
{
    /// <summary>
    /// DEPTHLAB/Reference Models: turns the project's own Models folder (Paradox ".mesh" files converted to
    /// Assets/DepthLab/ReferenceModels by Tools/pdx_to_unity.py, ".dds" textures converted to ".png") into Unity
    /// meshes, URP Lit materials and prefabs under Assets/DepthLab/Generated/ReferenceModels. Each textured material
    /// gets an untextured twin in the texture's mean colour, so the flat texture condition also strips the models.
    /// Models are static: bind pose only, the ".anim" files are not converted.
    /// </summary>
    public static class ReferenceModelTools
    {
        public const string SourceFolder = "Assets/DepthLab/ReferenceModels";
        public const string MeshSourceFolder = SourceFolder + "/Meshes";
        public const string TextureFolder = SourceFolder + "/Textures";
        public const string OutputFolder = "Assets/DepthLab/Generated/ReferenceModels";
        private const string MaterialFolder = OutputFolder + "/Materials";
        // "NoPixel" keeps the pixel-texture pass from replacing the models' own textures.
        private const string TexturedSuffix = " NoPixel.mat";
        private const string FlatSuffix = " Flat NoPixel.mat";
        private const float Smoothness = .3f;
        private const string BuildMenu = "DEPTHLAB/Reference Models/Build Prefabs";
        private const string UndoName = "Reference models";

        [MenuItem(BuildMenu)]
        private static void BuildAllMenu()
        {
            BuildAll();
        }

        [MenuItem(BuildMenu, true)]
        private static bool CanBuild()
        {
            return !Application.isPlaying;
        }

        /// <summary>Builds or refreshes every converted model. Returns the number of prefabs written.</summary>
        public static int BuildAll()
        {
            RequireEditMode();
            if (!Directory.Exists(MeshSourceFolder)) return 0;
            string[] files = Directory.GetFiles(MeshSourceFolder, "*.bytes");
            Array.Sort(files, StringComparer.Ordinal);
            var built = new List<string>(files.Length);
            foreach (string file in files)
            {
                string model = Path.GetFileNameWithoutExtension(file);
                Build(model);
                built.Add(model);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Reference models: " + built.Count + " prefabs in " + OutputFolder + " (" +
                string.Join(", ", built) + ").");
            return built.Count;
        }

        /// <summary>True when the converted ".bytes" file of this model is in the project.</summary>
        public static bool Exists(string model)
        {
            return File.Exists(SourcePath(model));
        }

        /// <summary>
        /// A plain scene object (MeshFilter and MeshRenderer with the textured materials, no prefab link) for one
        /// model under <paramref name="parent"/>. The model's assets are built first when they are missing.
        /// </summary>
        public static GameObject Create(string model, string name, Transform parent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(model));
            MeshFilter filter = prefab != null ? prefab.GetComponent<MeshFilter>() : null;
            MeshRenderer source = prefab != null ? prefab.GetComponent<MeshRenderer>() : null;
            if (filter == null || filter.sharedMesh == null || source == null)
            {
                prefab = Build(model);
                filter = prefab.GetComponent<MeshFilter>();
                source = prefab.GetComponent<MeshRenderer>();
            }
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            node.AddComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
            return node;
        }

        public const string SkinFolder = SourceFolder + "/Skins";

        /// <summary>True when Tools/pdx_to_unity.py wrote a skeleton for this model (the human models).</summary>
        public static bool HasSkin(string model)
        {
            return File.Exists(SkinFolder + "/" + model + ".bytes");
        }

        /// <summary>
        /// A posable copy of a skinned model: a SkinnedMeshRenderer on <paramref name="name"/> and the converted
        /// skeleton as child transforms in bind pose (the model's own A-pose). Code then drives the bones; no clip is
        /// used. The skinned mesh asset is written next to the static one ("&lt;model&gt; Skinned.asset").
        /// </summary>
        public static GameObject CreateSkinned(string model, string name, Transform parent)
        {
            if (!HasSkin(model)) throw new FileNotFoundException("No skeleton converted for " + model + " in " + SkinFolder);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(model));
            MeshFilter filter = prefab != null ? prefab.GetComponent<MeshFilter>() : null;
            MeshRenderer source = prefab != null ? prefab.GetComponent<MeshRenderer>() : null;
            if (filter == null || filter.sharedMesh == null || source == null)
            {
                prefab = Build(model);
                filter = prefab.GetComponent<MeshFilter>();
                source = prefab.GetComponent<MeshRenderer>();
            }
            Mesh staticMesh = filter.sharedMesh;
            ReferenceModelSkin.Data skin = ReferenceModelSkin.Read(File.ReadAllBytes(SkinFolder + "/" + model + ".bytes"));
            if (skin.weights.Length != staticMesh.vertexCount)
                throw new InvalidDataException(model + ": skin has " + skin.weights.Length + " vertices, mesh " +
                    staticMesh.vertexCount + ".");

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            int count = skin.bones.Length;
            var bones = new Transform[count];
            var world = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
            {
                ReferenceModelBone bone = skin.bones[i];
                world[i] = bone.inverseBind.inverse;
                var node = new GameObject(bone.name).transform;
                node.SetParent(bone.parent >= 0 ? bones[bone.parent] : root.transform, false);
                Matrix4x4 local = bone.parent >= 0 ? world[bone.parent].inverse * world[i] : world[i];
                node.localPosition = local.GetColumn(3);
                Vector3 forward = local.GetColumn(2), up = local.GetColumn(1);
                node.localRotation = forward.sqrMagnitude > 1e-8f && up.sqrMagnitude > 1e-8f
                    ? Quaternion.LookRotation(forward, up) : Quaternion.identity;
                bones[i] = node;
            }

            string meshPath = OutputFolder + "/" + model + " Skinned.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool created = mesh == null;
            if (created) mesh = new Mesh();
            mesh.Clear();
            mesh.name = model + " Skinned";
            mesh.indexFormat = staticMesh.indexFormat;
            mesh.SetVertices(staticMesh.vertices);
            mesh.SetNormals(staticMesh.normals);
            mesh.SetUVs(0, staticMesh.uv);
            mesh.subMeshCount = staticMesh.subMeshCount;
            for (int s = 0; s < staticMesh.subMeshCount; s++) mesh.SetTriangles(staticMesh.GetTriangles(s), s, false);
            mesh.boneWeights = skin.weights;
            var bindposes = new Matrix4x4[count];
            Matrix4x4 rootToWorld = root.transform.localToWorldMatrix;
            for (int i = 0; i < count; i++) bindposes[i] = bones[i].worldToLocalMatrix * rootToWorld;
            mesh.bindposes = bindposes;
            mesh.RecalculateBounds();
            if (created) AssetDatabase.CreateAsset(mesh, meshPath);
            else EditorUtility.SetDirty(mesh);

            SkinnedMeshRenderer renderer = root.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = bones;
            renderer.rootBone = bones[0];
            renderer.sharedMaterials = source.sharedMaterials;
            Bounds bounds = mesh.bounds;
            bounds.Expand(bounds.size.magnitude * .6f);
            renderer.localBounds = bounds;
            renderer.updateWhenOffscreen = false;
            renderer.quality = SkinQuality.Bone4;
            return root;
        }

        /// <summary>
        /// Pairs every reference material on these renderers with its untextured twin on the scene's
        /// PixelTextureSwitch (created when missing), so the participant's texture condition covers the models too.
        /// Returns the number of pairs added or updated.
        /// </summary>
        public static int RegisterTextureCondition(Scene scene, IEnumerable<Renderer> renderers)
        {
            var twins = new Dictionary<Material, Material>();
            foreach (Renderer renderer in renderers)
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null || twins.ContainsKey(material)) continue;
                    Material flat = FlatTwin(material);
                    if (flat != null) twins[material] = flat;
                }
            if (twins.Count == 0) return 0;

            PixelTextureSwitch target = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                target = root.GetComponentInChildren<PixelTextureSwitch>(true);
                if (target != null) break;
            }
            if (target == null)
            {
                var holder = new GameObject(PixelTextureTools.SwitchName);
                if (holder.scene != scene) SceneManager.MoveGameObjectToScene(holder, scene);
                Undo.RegisterCreatedObjectUndo(holder, UndoName);
                target = Undo.AddComponent<PixelTextureSwitch>(holder);
            }
            Undo.RecordObject(target, UndoName);
            if (target.pairs == null) target.pairs = new List<PixelTextureSwitch.MaterialPair>();
            int changed = 0;
            foreach (KeyValuePair<Material, Material> twin in twins)
            {
                var entry = new PixelTextureSwitch.MaterialPair { flat = twin.Value, pixel = twin.Key };
                int index = target.pairs.FindIndex(existing => existing.flat == twin.Value);
                if (index < 0) target.pairs.Add(entry);
                else if (target.pairs[index].pixel != twin.Key) target.pairs[index] = entry;
                else continue;
                changed++;
            }
            if (changed > 0)
            {
                EditorUtility.SetDirty(target);
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }
            return changed;
        }

        /// <summary>Builds (or refreshes in place, keeping GUIDs) the mesh, materials and prefab of one model.</summary>
        public static GameObject Build(string model)
        {
            RequireEditMode();
            string source = SourcePath(model);
            if (!File.Exists(source)) throw new FileNotFoundException("Converted reference model not found: " + source);
            ReferenceModelPart[] parts = ReferenceModelData.Read(File.ReadAllBytes(source));
            EnsureFolder(OutputFolder);
            EnsureFolder(MaterialFolder);

            string meshPath = OutputFolder + "/" + model + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool created = mesh == null;
            if (created) mesh = new Mesh();
            Fill(mesh, model, parts);
            if (created) AssetDatabase.CreateAsset(mesh, meshPath);
            else EditorUtility.SetDirty(mesh);

            var materials = new Material[parts.Length];
            for (int i = 0; i < parts.Length; i++) materials[i] = Materials(parts[i]);

            var root = new GameObject(model);
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials = materials;
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(model), out bool success);
                if (!success || prefab == null) throw new IOException("Could not save prefab " + PrefabPath(model));
                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        public static string PrefabPath(string model)
        {
            return OutputFolder + "/" + model + ".prefab";
        }

        private static string SourcePath(string model)
        {
            return MeshSourceFolder + "/" + model + ".bytes";
        }

        private static void Fill(Mesh mesh, string model, ReferenceModelPart[] parts)
        {
            int total = 0;
            foreach (ReferenceModelPart part in parts) total += part.positions.Length;
            var positions = new List<Vector3>(total);
            var normals = new List<Vector3>(total);
            var uvs = new List<Vector2>(total);
            foreach (ReferenceModelPart part in parts)
            {
                positions.AddRange(part.positions);
                normals.AddRange(part.normals);
                uvs.AddRange(part.uvs);
            }
            mesh.Clear();
            mesh.name = model;
            mesh.indexFormat = total > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = parts.Length;
            int baseVertex = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                mesh.SetTriangles(parts[i].indices, i, false, baseVertex);
                baseVertex += parts[i].positions.Length;
            }
            mesh.RecalculateBounds();
        }

        /// <summary>Creates or refreshes the textured material of a part and its untextured twin; returns the textured one.</summary>
        private static Material Materials(ReferenceModelPart part)
        {
            string texturePath = TextureFolder + "/" + part.texture + ".png";
            Texture2D map = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (map == null) Debug.LogWarning("Reference model texture missing: " + texturePath);
            Material textured = MaterialAsset(MaterialFolder + "/" + part.texture + TexturedSuffix, map, Color.white);
            MaterialAsset(MaterialFolder + "/" + part.texture + FlatSuffix, null, MeanColor(part, texturePath));
            return textured;
        }

        private static Material MaterialAsset(string path, Texture2D map, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader not found.");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }
            material.SetTexture("_BaseMap", map);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", map);
            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            material.SetFloat("_Smoothness", Smoothness);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material FlatTwin(Material textured)
        {
            string path = AssetDatabase.GetAssetPath(textured);
            if (!path.StartsWith(MaterialFolder + "/", StringComparison.Ordinal) ||
                !path.EndsWith(TexturedSuffix, StringComparison.Ordinal) ||
                path.EndsWith(FlatSuffix, StringComparison.Ordinal))
                return null;
            return AssetDatabase.LoadAssetAtPath<Material>(
                path.Substring(0, path.Length - TexturedSuffix.Length) + FlatSuffix);
        }

        /// <summary>
        /// Surface-area-weighted mean of the texture as the part shows it (one sample at each triangle's UV centroid,
        /// averaged in linear space), so the flat twin keeps the model's overall colour and brightness.
        /// </summary>
        private static Color MeanColor(ReferenceModelPart part, string texturePath)
        {
            if (!File.Exists(texturePath)) return Color.white;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(texturePath))) return Color.white;
                int width = texture.width, height = texture.height;
                Color32[] pixels = texture.GetPixels32();
                double r = 0, g = 0, b = 0, total = 0;
                int[] indices = part.indices;
                for (int i = 0; i + 2 < indices.Length; i += 3)
                {
                    int i0 = indices[i], i1 = indices[i + 1], i2 = indices[i + 2];
                    Vector3 a = part.positions[i0];
                    double area = Vector3.Cross(part.positions[i1] - a, part.positions[i2] - a).magnitude;
                    if (!(area > 0)) continue;
                    Vector2 uv = (part.uvs[i0] + part.uvs[i1] + part.uvs[i2]) / 3f;
                    int x = Mathf.Clamp((int)((uv.x - Mathf.Floor(uv.x)) * width), 0, width - 1);
                    int y = Mathf.Clamp((int)((uv.y - Mathf.Floor(uv.y)) * height), 0, height - 1);
                    Color32 pixel = pixels[y * width + x];
                    r += area * Mathf.GammaToLinearSpace(pixel.r / 255f);
                    g += area * Mathf.GammaToLinearSpace(pixel.g / 255f);
                    b += area * Mathf.GammaToLinearSpace(pixel.b / 255f);
                    total += area;
                }
                if (!(total > 0)) return Color.white;
                return new Color(Mathf.LinearToGammaSpace((float)(r / total)),
                    Mathf.LinearToGammaSpace((float)(g / total)), Mathf.LinearToGammaSpace((float)(b / total)), 1f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static void RequireEditMode()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Leave Play Mode first.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
