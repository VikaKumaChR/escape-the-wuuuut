using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DepthLab.Pixel;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DepthLab.Editor
{
    /// <summary>
    /// DEPTHLAB/Pixel Textures: one-click Minecraft pixel textures for the white-box scene. The project's own resource
    /// pack (Texture/minecraft beside Assets) is imported into Assets/DepthLab/Minecraft and used by default; a
    /// procedural 16x16 pattern only fills in for a block the pack lacks. Opaque URP Lit and Simple Lit materials get
    /// "... Pixel" variants (point-filtered, uncompressed, low smoothness) and built-in cubes get box-UV meshes at one
    /// tile per metre, so every surface carries the same texel density as a texture-gradient depth cue. The flat/pixel
    /// pairs live on a PixelTextureSwitch in each scene, which applies the participant's texture condition at runtime.
    /// </summary>
    public static class PixelTextureTools
    {
        public const string SwitchName = "Pixel Texture Switch";
        public const string PackFolder = "Assets/DepthLab/Minecraft";
        /// <summary>The project's own Minecraft resource pack beside Assets; imported automatically when present.</summary>
        public const string ProjectPackFolder = "Texture/minecraft";
        private const string MenuRoot = "DEPTHLAB/Pixel Textures/";
        private const string GenerateMenu = MenuRoot + "Generate And Apply (Open Scenes)";
        private const string RevertMenu = MenuRoot + "Revert To Flat (Open Scenes)";
        private const string ImportMenu = MenuRoot + "Import Minecraft Pack Into LocalOnly...";
        private const string GeneratedFolder = "Assets/DepthLab/Generated/Pixel";
        private const string TextureFolder = GeneratedFolder + "/Textures";
        private const string MaterialFolder = GeneratedFolder + "/Materials";
        private const string MeshFolder = GeneratedFolder + "/Meshes";
        private const string NovaFolder = "Assets/DepthLab/Generated/Nova/";
        private const string SourceTag = "DepthLabPixelSource";
        private const string UndoName = "Pixel textures";
        private const int PatternSize = 16;
        private const int PackMaxSize = 32;
        // Darker tints multiply the 0.55-1 greyscale pattern into near-black, hiding the texture gradient it adds.
        private const float MinimumPatternLuminance = .18f;

        private enum Pattern { Stone, Planks, Bricks, Tiles, Metal, Water, Gold, Wool }

        private static readonly Pattern[] Patterns = (Pattern[])Enum.GetValues(typeof(Pattern));

        // Material-name keywords (case-insensitive substrings; the first matching row wins, anything else is Stone):
        // floor -> Tiles | wall, structure -> Bricks | metal, titanium, obsidian, observer, trim, rail -> Metal |
        // wood, crate, plank, rack, rod -> Planks | water, pond -> Water | gold, amber, key -> Gold |
        // wool, duck, cloth, cream, cushion -> Wool.
        private static readonly (Pattern pattern, string[] keywords)[] Keywords =
        {
            (Pattern.Tiles, new[] { "floor" }),
            (Pattern.Bricks, new[] { "wall", "structure" }),
            (Pattern.Metal, new[] { "metal", "titanium", "obsidian", "observer", "trim", "rail" }),
            (Pattern.Planks, new[] { "wood", "crate", "plank", "rack", "rod" }),
            (Pattern.Water, new[] { "water", "pond" }),
            (Pattern.Gold, new[] { "gold", "amber", "key" }),
            (Pattern.Wool, new[] { "wool", "duck", "cloth", "cream", "cushion" })
        };

        // Stimuli keep their own surface: "NoPixel" parts (the ducks' texel density would reveal their true size) and
        // the Lab 04 material samples and mirror, whose smoothness/metallic values are the task cue.
        private static readonly string[] ExcludedNames = { "NoPixel", "Sample", "Reflector", "Mirror" };

        private static readonly Dictionary<Pattern, string[]> PackCandidates = new Dictionary<Pattern, string[]>
        {
            { Pattern.Stone, new[] { "stone", "cobblestone" } },
            { Pattern.Planks, new[] { "planks_oak", "oak_planks" } },
            { Pattern.Bricks, new[] { "brick", "bricks" } },
            { Pattern.Tiles, new[] { "stonebrick", "stone_bricks", "quartz_block_side" } },
            { Pattern.Metal, new[] { "iron_block" } },
            { Pattern.Water, new[] { "water_still" } },
            { Pattern.Gold, new[] { "gold_block" } },
            { Pattern.Wool, new[] { "wool_colored_white", "white_wool" } }
        };

        private static readonly string[] PackSubfolders =
        {
            "", "blocks", "block", "textures/blocks", "textures/block",
            "assets/minecraft/textures/blocks", "assets/minecraft/textures/block"
        };

        private sealed class Pass
        {
            public readonly Dictionary<Pattern, Texture2D> textures = new Dictionary<Pattern, Texture2D>();
            public readonly HashSet<Pattern> packPatterns = new HashSet<Pattern>();
            public readonly Dictionary<Material, Material> flatToPixel = new Dictionary<Material, Material>();
            public readonly Dictionary<Material, Material> pixelToFlat = new Dictionary<Material, Material>();
            public readonly Dictionary<Material, Material> refreshed = new Dictionary<Material, Material>();
            public readonly Dictionary<Material, bool> eligible = new Dictionary<Material, bool>();
            public readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
            public readonly Dictionary<Pattern, float> means = new Dictionary<Pattern, float>();
            public int created, renderers, meshSwaps, orphans;
        }

        [MenuItem(GenerateMenu)]
        private static void GenerateAndApplyMenu()
        {
            GenerateAndApply();
        }

        [MenuItem(RevertMenu)]
        private static void RevertToFlatMenu()
        {
            RevertToFlat();
        }

        [MenuItem(ImportMenu)]
        private static void ImportMinecraftPackMenu()
        {
            string folder = EditorUtility.OpenFolderPanel("Minecraft resource pack textures/blocks folder", "", "");
            if (!string.IsNullOrEmpty(folder)) ImportMinecraftPack(folder);
        }

        [MenuItem(GenerateMenu, true)]
        [MenuItem(RevertMenu, true)]
        [MenuItem(ImportMenu, true)]
        private static bool CanEdit()
        {
            return !Application.isPlaying;
        }

        /// <summary>
        /// Generates or refreshes the pattern textures, pixel material variants and box-UV meshes, swaps flat to
        /// pixel materials on every renderer of the loaded scenes and stores the pairs on each scene's switch.
        /// Idempotent and silent (one log line). Returns the number of renderers whose materials changed.
        /// </summary>
        public static int GenerateAndApply()
        {
            RequireEditMode();
            ImportProjectPack();
            var pass = new Pass();
            foreach (Pattern pattern in Patterns) pass.textures[pattern] = PatternTexture(pattern, pass);
            EnsureFolder(MaterialFolder);
            EnsureFolder(MeshFolder);
            foreach (PixelTextureSwitch textureSwitch in LoadedSwitches())
            {
                if (textureSwitch.pairs == null) continue;
                foreach (PixelTextureSwitch.MaterialPair pair in textureSwitch.pairs)
                {
                    if (pair.flat == null || pair.pixel == null) continue;
                    pass.flatToPixel[pair.flat] = pair.pixel;
                    pass.pixelToFlat[pair.pixel] = pair.flat;
                }
            }
            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            foreach (Scene scene in LoadedScenes())
            {
                var used = new Dictionary<Material, Material>();
                bool dirty = false;
                foreach (Renderer renderer in SceneRenderers(scene))
                    dirty |= ConvertRenderer(renderer, cube, pass, used);
                if (used.Count > 0) dirty |= StorePairs(scene, used);
                if (dirty) EditorSceneManager.MarkSceneDirty(scene);
            }
            AssetDatabase.SaveAssets();
            string pack = pass.packPatterns.Count == 0 ? "" : "; LocalOnly pack art used for " +
                string.Join(", ", pass.packPatterns) + " (git-ignored: delete " + PackFolder +
                " and re-run before committing the generated materials)";
            string orphans = pass.orphans == 0 ? "" : "; " + pass.orphans +
                " pixel material slots have no known flat source and were left unchanged";
            string means = string.Join(", ", Patterns.Where(pattern => !pass.packPatterns.Contains(pattern))
                .Select(pattern => pattern + " " + pass.means[pattern].ToString("0.000", CultureInfo.InvariantCulture)));
            if (means.Length > 0) means = "; tints divided by mean pattern grey (" + means + ")";
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "Pixel textures: {0} materials converted ({1} new variants), {2} renderers changed, " +
                "{3} cube meshes replaced ({4} box sizes){5}{6}{7}.", pass.refreshed.Count, pass.created,
                pass.renderers, pass.meshSwaps, pass.meshes.Count, means, pack, orphans));
            return pass.renderers;
        }

        /// <summary>
        /// Swaps pixel back to flat materials on every renderer of the loaded scenes using the stored pairs. Box-UV
        /// meshes stay (identical to the built-in cube when untextured). Returns the number of renderers changed.
        /// </summary>
        public static int RevertToFlat()
        {
            RequireEditMode();
            var flats = new Dictionary<Material, Material>();
            foreach (PixelTextureSwitch textureSwitch in LoadedSwitches())
            {
                if (textureSwitch.pairs == null) continue;
                foreach (PixelTextureSwitch.MaterialPair pair in textureSwitch.pairs)
                    if (pair.flat != null && pair.pixel != null) flats[pair.pixel] = pair.flat;
            }
            int changed = 0;
            foreach (Scene scene in LoadedScenes())
            {
                bool dirty = false;
                foreach (Renderer renderer in SceneRenderers(scene))
                {
                    Material[] materials = renderer.sharedMaterials;
                    bool swapped = false;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        Material current = materials[i];
                        if (current == null) continue;
                        if (!flats.TryGetValue(current, out Material flat) && IsGenerated(current))
                            flat = RecallSource(current);
                        if (flat == null) continue;
                        materials[i] = flat;
                        swapped = true;
                    }
                    if (!swapped) continue;
                    Undo.RecordObject(renderer, UndoName);
                    renderer.sharedMaterials = materials;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    changed++;
                    dirty = true;
                }
                if (dirty) EditorSceneManager.MarkSceneDirty(scene);
            }
            Debug.Log("Pixel textures reverted to flat on " + changed + " renderers (box-UV meshes kept).");
            return changed;
        }

        /// <summary>
        /// Imports the project's own pack (Texture/minecraft next to Assets) when it exists, so Generate And Apply
        /// uses those Minecraft textures by default. Copies stay in the git-ignored LocalOnly folder.
        /// </summary>
        public static int ImportProjectPack()
        {
            RequireEditMode();
            string root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ProjectPackFolder);
            if (!Directory.Exists(root)) return 0;
            string folder = PackBlocksFolder(root);
            return File.Exists(Path.Combine(folder, "stone.png")) ? ImportMinecraftPack(folder) : 0;
        }

        /// <summary>
        /// Copies the first frame of matching legacy-named blocks (stone.png, planks_oak.png, water_still.png ...)
        /// from a resource pack's textures/blocks folder into the git-ignored LocalOnly folder, point-downsampled to
        /// at most 32x32. Generate And Apply then prefers them over the procedural patterns.
        /// </summary>
        public static int ImportMinecraftPack(string blocksFolder)
        {
            RequireEditMode();
            if (string.IsNullOrEmpty(blocksFolder) || !Directory.Exists(blocksFolder))
                throw new DirectoryNotFoundException("Minecraft textures folder not found: " + blocksFolder);
            string folder = PackBlocksFolder(blocksFolder);
            var imported = new List<string>();
            var missing = new List<string>();
            foreach (Pattern pattern in Patterns)
            {
                string file = PackCandidates[pattern].Select(name => Path.Combine(folder, name + ".png"))
                    .FirstOrDefault(File.Exists);
                if (file != null && ImportPackTexture(file, pattern))
                    imported.Add(pattern + "=" + Path.GetFileName(file));
                else missing.Add(pattern.ToString());
            }
            Debug.Log("Minecraft pack into " + PackFolder + " (git-ignored, never commit): " +
                (imported.Count == 0 ? "nothing imported" : string.Join(", ", imported)) +
                (missing.Count == 0 ? "" : "; procedural fallback for " + string.Join(", ", missing)) +
                ". Run " + GenerateMenu + " to apply.");
            return imported.Count;
        }

        private static bool ConvertRenderer(Renderer renderer, Mesh cube, Pass pass,
            Dictionary<Material, Material> used)
        {
            Material[] materials = renderer.sharedMaterials;
            bool textured = false, swapped = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Material current = materials[i];
                if (current == null) continue;
                Material flat = current;
                if (IsGenerated(current))
                {
                    flat = SourceOf(current, pass);
                    if (flat == null)
                    {
                        pass.orphans++;
                        continue;
                    }
                }
                // A source that became ineligible (renamed NoPixel, made transparent...) goes back to flat.
                Material wanted = IsEligible(flat, pass) ? Variant(flat, pass) : flat;
                if (wanted != flat)
                {
                    used[flat] = wanted;
                    textured = true;
                }
                if (wanted == current) continue;
                materials[i] = wanted;
                swapped = true;
            }
            bool changed = false;
            if (swapped)
            {
                Undo.RecordObject(renderer, UndoName);
                renderer.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                pass.renderers++;
                changed = true;
            }
            if (textured && renderer is MeshRenderer) changed |= ApplyBoxMesh(renderer, cube, pass);
            return changed;
        }

        private static bool ApplyBoxMesh(Renderer renderer, Mesh cube, Pass pass)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return false;
            if (filter.sharedMesh != cube && !IsPixelBox(filter.sharedMesh)) return false;
            Vector3 scale = renderer.transform.lossyScale;
            Mesh box = BoxMesh(PixelMeshUtility.QuantizeSize(
                new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))), pass);
            if (filter.sharedMesh == box) return false;
            Undo.RecordObject(filter, UndoName);
            filter.sharedMesh = box;
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            pass.meshSwaps++;
            return true;
        }

        private static Mesh BoxMesh(Vector3 size, Pass pass)
        {
            string name = PixelMeshUtility.MeshName(size);
            if (pass.meshes.TryGetValue(name, out Mesh ready)) return ready;
            string path = MeshFolder + "/" + name + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = PixelMeshUtility.CreateBoxMesh(size);
                // Lightmap UVs like the built-in cube's, so baked GI never falls back to the tiling UV0.
                Unwrapping.GenerateSecondaryUVSet(mesh);
                AssetDatabase.CreateAsset(mesh, path);
            }
            pass.meshes[name] = mesh;
            return mesh;
        }

        private static Material Variant(Material flat, Pass pass)
        {
            if (pass.refreshed.TryGetValue(flat, out Material ready)) return ready;
            Pattern pattern = PatternFor(flat.name);
            pass.flatToPixel.TryGetValue(flat, out Material variant);
            if (variant != null && !IsGenerated(variant)) variant = null;
            string path = variant != null ? AssetDatabase.GetAssetPath(variant) : VariantPath(flat, pass);
            if (variant == null) variant = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (variant == null)
            {
                variant = new Material(flat) { name = Path.GetFileNameWithoutExtension(path) };
                Configure(variant, flat, pattern, pass);
                AssetDatabase.CreateAsset(variant, path);
                pass.created++;
            }
            else
            {
                if (variant.shader != flat.shader) variant.shader = flat.shader;
                variant.CopyPropertiesFromMaterial(flat);
                Configure(variant, flat, pattern, pass);
                EditorUtility.SetDirty(variant);
            }
            pass.refreshed[flat] = variant;
            pass.flatToPixel[flat] = variant;
            pass.pixelToFlat[variant] = flat;
            return variant;
        }

        private static string VariantPath(Material flat, Pass pass)
        {
            string stem = MaterialFolder + "/" + FileName(flat.name) + " Pixel";
            for (int n = 1; ; n++)
            {
                string path = n == 1 ? stem + ".mat" : stem + " " + n.ToString(CultureInfo.InvariantCulture) + ".mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing == null) return path;
                Material owner = SourceOf(existing, pass);
                if (owner == null || owner == flat) return path;
            }
        }

        private static void Configure(Material variant, Material flat, Pattern pattern, Pass pass)
        {
            Texture2D texture = pass.textures[pattern];
            foreach (string property in new[] { "_BaseMap", "_MainTex" })
            {
                if (!variant.HasProperty(property)) continue;
                variant.SetTexture(property, texture);
                variant.SetTextureScale(property, Vector2.one);
                variant.SetTextureOffset(property, Vector2.zero);
            }
            if (variant.HasProperty("_Smoothness")) variant.SetFloat("_Smoothness", pattern == Pattern.Metal ? .25f : .1f);
            if (pattern != Pattern.Metal && variant.HasProperty("_Metallic"))
                variant.SetFloat("_Metallic", Mathf.Min(flat.GetFloat("_Metallic"), .2f));
            if (variant.HasProperty("_BaseColor"))
            {
                Color source = flat.GetColor("_BaseColor");
                // Pack art is already coloured: keep only a third of the authored tint so both stay readable.
                if (pass.packPatterns.Contains(pattern)) SetTint(variant, Color.Lerp(Color.white, source, .35f));
                else SetTint(variant, MatchedTint(source, pass.means[pattern]));
            }
            // Remembers the flat source so a lost switch can be rebuilt; renderers ignore unknown material tags.
            variant.SetOverrideTag(SourceTag, GlobalObjectId.GetGlobalObjectIdSlow(flat).ToString());
        }

        private static void SetTint(Material variant, Color tint)
        {
            variant.SetColor("_BaseColor", tint);
            if (variant.HasProperty("_Color")) variant.SetColor("_Color", tint);
        }

        private static float Luminance(Color color)
        {
            return .2126f * color.r + .7152f * color.g + .0722f * color.b;
        }

        // Mean-grey division keeps the textured average equal to the (floored) flat tint, so only texture differs.
        private static Color MatchedTint(Color source, float patternMean)
        {
            Color tint = Luminance(source) < MinimumPatternLuminance ? Brightened(source) : source;
            return new Color(Mathf.Min(tint.r / patternMean, 1f), Mathf.Min(tint.g / patternMean, 1f),
                Mathf.Min(tint.b / patternMean, 1f), tint.a);
        }

        // Hue-preserving scale up to the minimum luminance, capped so no channel exceeds an albedo of 1.
        private static Color Brightened(Color color)
        {
            float luminance = Luminance(color);
            if (luminance <= 0f)
                return new Color(MinimumPatternLuminance, MinimumPatternLuminance, MinimumPatternLuminance, color.a);
            float scale = Mathf.Min(MinimumPatternLuminance / luminance, 1f / color.maxColorComponent);
            return new Color(color.r * scale, color.g * scale, color.b * scale, color.a);
        }

        private static Material SourceOf(Material variant, Pass pass)
        {
            if (pass.pixelToFlat.TryGetValue(variant, out Material flat) && flat != null) return flat;
            return RecallSource(variant);
        }

        private static Material RecallSource(Material variant)
        {
            if (!GlobalObjectId.TryParse(variant.GetTag(SourceTag, false, string.Empty), out GlobalObjectId id))
                return null;
            var flat = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Material;
            return flat != null && !IsGenerated(flat) ? flat : null;
        }

        private static bool StorePairs(Scene scene, Dictionary<Material, Material> used)
        {
            PixelTextureSwitch target = null;
            GameObject holder = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (target == null) target = root.GetComponentInChildren<PixelTextureSwitch>(true);
                if (holder == null && root.name == SwitchName) holder = root;
            }
            bool changed = false;
            if (target == null)
            {
                if (holder == null)
                {
                    holder = new GameObject(SwitchName);
                    if (holder.scene != scene) SceneManager.MoveGameObjectToScene(holder, scene);
                    Undo.RegisterCreatedObjectUndo(holder, UndoName);
                }
                target = Undo.AddComponent<PixelTextureSwitch>(holder);
                changed = true;
            }
            Undo.RecordObject(target, UndoName);
            if (target.pairs == null) target.pairs = new List<PixelTextureSwitch.MaterialPair>();
            changed |= target.pairs.RemoveAll(pair => pair.flat == null || pair.pixel == null) > 0;
            foreach (KeyValuePair<Material, Material> pair in used)
            {
                var entry = new PixelTextureSwitch.MaterialPair { flat = pair.Key, pixel = pair.Value };
                int index = target.pairs.FindIndex(existing => existing.flat == pair.Key);
                if (index < 0) target.pairs.Add(entry);
                else if (target.pairs[index].pixel != pair.Value) target.pairs[index] = entry;
                else continue;
                changed = true;
            }
            if (changed)
            {
                EditorUtility.SetDirty(target);
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }
            return changed;
        }

        private static IEnumerable<Scene> LoadedScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isLoaded) yield return scene;
            }
        }

        private static IEnumerable<Renderer> SceneRenderers(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                    if ((renderer.gameObject.hideFlags & (HideFlags.DontSaveInEditor | HideFlags.NotEditable)) == 0)
                        yield return renderer;
        }

        private static List<PixelTextureSwitch> LoadedSwitches()
        {
            var switches = new List<PixelTextureSwitch>();
            foreach (Scene scene in LoadedScenes())
                foreach (GameObject root in scene.GetRootGameObjects())
                    switches.AddRange(root.GetComponentsInChildren<PixelTextureSwitch>(true));
            return switches;
        }

        private static bool IsEligible(Material material, Pass pass)
        {
            if (pass.eligible.TryGetValue(material, out bool cached)) return cached;
            bool eligible = IsEligible(material);
            pass.eligible[material] = eligible;
            return eligible;
        }

        private static bool IsEligible(Material material)
        {
            // The shader whitelist also rules out TextMeshPro, UI, Unlit, particle and holographic effect materials.
            Shader shader = material.shader;
            if (shader == null ||
                (shader.name != "Universal Render Pipeline/Lit" && shader.name != "Universal Render Pipeline/Simple Lit"))
                return false;
            if (material.HasProperty("_Surface") && material.GetFloat("_Surface") > .5f) return false;
            if (material.HasProperty("_AlphaClip") && material.GetFloat("_AlphaClip") > .5f) return false;
            if ((material.hideFlags & HideFlags.DontSaveInEditor) != 0) return false;
            foreach (string excluded in ExcludedNames)
                if (material.name.IndexOf(excluded, StringComparison.OrdinalIgnoreCase) >= 0) return false;
            string path = AssetDatabase.GetAssetPath(material);
            return !path.StartsWith(GeneratedFolder + "/", StringComparison.Ordinal) &&
                !path.StartsWith(NovaFolder, StringComparison.Ordinal);
        }

        private static bool IsGenerated(Material material)
        {
            return AssetDatabase.GetAssetPath(material).StartsWith(MaterialFolder + "/", StringComparison.Ordinal);
        }

        private static bool IsPixelBox(Mesh mesh)
        {
            return AssetDatabase.GetAssetPath(mesh).StartsWith(MeshFolder + "/", StringComparison.Ordinal);
        }

        private static Pattern PatternFor(string materialName)
        {
            foreach ((Pattern pattern, string[] keywords) in Keywords)
                foreach (string keyword in keywords)
                    if (materialName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0) return pattern;
            return Pattern.Stone;
        }

        private static Texture2D PatternTexture(Pattern pattern, Pass pass)
        {
            Color32[] pixels = PatternPixels(pattern);
            float sum = 0f;
            foreach (Color32 pixel in pixels) sum += pixel.r;
            pass.means[pattern] = sum / (255f * pixels.Length);
            Texture2D procedural = WritePixelTexture(TextureFolder, "Pixel " + pattern, pixels, PatternSize);
            string packPath = PackFolder + "/" + pattern + ".png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(packPath) == null) return procedural;
            ConfigureImporter(packPath);
            pass.packPatterns.Add(pattern);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(packPath);
        }

        private static Texture2D WritePixelTexture(string folder, string name, Color32[] pixels, int size)
        {
            EnsureFolder(folder);
            string path = folder + "/" + name + ".png";
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            byte[] png;
            try
            {
                texture.SetPixels32(pixels);
                png = ImageConversion.EncodeToPNG(texture);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
            bool changed = !File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png);
            if (changed) File.WriteAllBytes(path, png);
            if (changed || AssetImporter.GetAtPath(path) == null)
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ConfigureImporter(path);
            Texture2D asset = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (asset == null) throw new InvalidOperationException("Pixel texture could not be imported: " + path);
            return asset;
        }

        private static void ConfigureImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Expected a texture importer at " + path);
            if (importer.textureType == TextureImporterType.Default && importer.filterMode == FilterMode.Point &&
                importer.textureCompression == TextureImporterCompression.Uncompressed && importer.mipmapEnabled &&
                importer.wrapMode == TextureWrapMode.Repeat && importer.sRGBTexture &&
                importer.npotScale == TextureImporterNPOTScale.None && importer.anisoLevel == 1 &&
                importer.maxTextureSize == 64)
                return;
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            // Mipmaps stay on deliberately: with Point filtering they only switch distant or grazing surfaces to a
            // coarser level, which removes the texel shimmer/aliasing Quest shows on 16 px patterns while close-up
            // pixels stay perfectly crisp.
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.sRGBTexture = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.anisoLevel = 1;
            importer.maxTextureSize = 64;
            importer.SaveAndReimport();
        }

        private static string PackBlocksFolder(string root)
        {
            foreach (string subfolder in PackSubfolders)
            {
                string folder = subfolder.Length == 0 ? root : Path.Combine(root, subfolder);
                if (File.Exists(Path.Combine(folder, "stone.png"))) return folder;
            }
            return root;
        }

        private static bool ImportPackTexture(string file, Pattern pattern)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(source, File.ReadAllBytes(file))) return false;
                Color32[] pixels = FirstFrame(source, out int size);
                WritePixelTexture(PackFolder, pattern.ToString(), pixels, size);
                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
        }

        private static Color32[] FirstFrame(Texture2D source, out int size)
        {
            int width = source.width, height = source.height, side = Mathf.Min(width, height);
            Color32[] pixels = source.GetPixels32();
            size = Mathf.Min(side, PackMaxSize);
            var frame = new Color32[size * size];
            // GetPixels32 runs bottom-up, so an animation strip's first frame (its top square) starts at height - side.
            int top = height - side;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color32 pixel = pixels[(top + (2 * y + 1) * side / (2 * size)) * width + (2 * x + 1) * side / (2 * size)];
                    pixel.a = 255; // only opaque surfaces use pack art (water_still is ~30 % alpha)
                    frame[y * size + x] = pixel;
                }
            return frame;
        }

        private static Color32[] PatternPixels(Pattern pattern)
        {
            var pixels = new Color32[PatternSize * PatternSize];
            for (int y = 0; y < PatternSize; y++)
                for (int x = 0; x < PatternSize; x++)
                {
                    byte grey = (byte)Mathf.RoundToInt(Mathf.Clamp(Shade(pattern, x, y), .55f, 1f) * 255f);
                    pixels[y * PatternSize + x] = new Color32(grey, grey, grey, 255);
                }
            return pixels;
        }

        // Greyscale 0.55-1 so the material's _BaseColor tints it; x right, y up (row 0 = v 0, bottom of a wall).
        // Seams sit on the last row/column of each cell so slivers thinner than one texel show surface, not mortar.
        private static float Shade(Pattern pattern, int x, int y)
        {
            int seed = 101 + 31 * (int)pattern;
            float grain = Noise(x, y, seed);
            switch (pattern)
            {
                case Pattern.Planks:
                {
                    int board = y >> 2;
                    if ((y & 3) == 3) return .56f;
                    if (x == ((board * 7 + 3) & 15)) return .64f;
                    return .72f + .16f * Noise(board, 0, seed + 1) + .07f * (Noise(x >> 2, y, seed + 2) - .5f);
                }
                case Pattern.Bricks:
                {
                    int course = y >> 2;
                    int shifted = x + ((course & 1) << 2);
                    if ((y & 3) == 3 || (shifted & 7) == 7) return .96f;
                    return .64f + .12f * Noise((shifted >> 3) & 1, course, seed + 1) + .05f * (grain - .5f);
                }
                case Pattern.Tiles:
                {
                    int tx = x & 7, ty = y & 7;
                    if (tx == 7 || ty == 7) return .58f;
                    float tile = .84f + .08f * Noise(x >> 3, y >> 3, seed + 1) + .03f * (grain - .5f);
                    if (tx == 0 || ty == 6) return tile + .06f;
                    if (tx == 6 || ty == 0) return tile - .08f;
                    return tile;
                }
                case Pattern.Metal:
                {
                    int px = x & 7, py = y & 7;
                    if (px == 7 || py == 7) return .6f;
                    if ((px == 1 || px == 5) && (py == 2 || py == 5)) return .98f;
                    if ((px == 2 || px == 6) && (py == 1 || py == 4)) return .66f;
                    return .78f + .1f * Noise(0, y, seed + 1) + .04f * (grain - .5f);
                }
                case Pattern.Water:
                {
                    int phase = (y + 3 * ((x >> 2) & 1)) & 7;
                    if (phase == 5) return .97f;
                    if (phase == 4) return .66f;
                    return .76f + .08f * Noise(x >> 1, y, seed + 1);
                }
                case Pattern.Gold:
                {
                    if (x == 15 || y == 15) return .68f;
                    if (((x + y) & 7) == 0 && Noise(x >> 1, y >> 1, seed + 1) > .35f) return 1f;
                    return .84f + .1f * Noise(x >> 1, y >> 1, seed + 2);
                }
                case Pattern.Wool:
                {
                    float knit = ((x + 2 * y) & 3) == 0 ? -.1f : 0f;
                    return .84f + .1f * grain + knit + .04f * (Noise(x >> 2, y >> 2, seed + 1) - .5f);
                }
                default:
                {
                    uint speck = Hash(x, y, seed + 1) & 15u;
                    if (speck == 0u) return .6f;
                    if (speck == 1u) return .95f;
                    return .74f + .14f * grain + .06f * (Noise(x >> 2, y >> 2, seed + 2) - .5f);
                }
            }
        }

        private static float Noise(int x, int y, int seed)
        {
            return (Hash(x, y, seed) & 0xFFFFu) / 65535f;
        }

        private static uint Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint hash = (uint)x * 0x8DA6B343u ^ (uint)y * 0xD8163841u ^ (uint)seed * 0xCB1AB31Fu;
                hash ^= hash >> 15;
                hash *= 0x2C1B3C6Du;
                hash ^= hash >> 12;
                hash *= 0x297A2D39u;
                hash ^= hash >> 15;
                return hash;
            }
        }

        private static string FileName(string name)
        {
            var builder = new StringBuilder(name.Length);
            foreach (char c in name) builder.Append(c < ' ' || "\\/:*?\"<>|".IndexOf(c) >= 0 ? '_' : c);
            string result = builder.ToString().Trim().TrimEnd('.');
            return result.Length > 0 ? result : "Material";
        }

        private static void RequireEditMode()
        {
            if (Application.isPlaying)
                throw new InvalidOperationException("Leave Play Mode first; at runtime use PixelTextureSwitch.ApplyAll.");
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
