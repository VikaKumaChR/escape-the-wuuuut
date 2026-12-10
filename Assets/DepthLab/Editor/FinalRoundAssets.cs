using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DepthLab.Absurd;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace DepthLab.Editor
{
    /// <summary>
    /// Everything the final round builds from the GIVEN files only (docs/asset-sources.csv lists them):
    /// the retro console kit cut from the pack's gui/widgets.png, a bitmap font from its font/ascii.png, particle
    /// materials on its particle/particles.png, redstone-lamp materials, and the audio bank over the given sounds.
    /// The 90s console style spec (docs/en/final-round.md) is encoded in <see cref="Style"/>.
    /// </summary>
    internal static class FinalRoundAssets
    {
        public const string Folder = "Assets/DepthLab/Generated/FinalRound";
        public const string PackFinal = "Assets/DepthLab/Minecraft/Final";
        public const string Widgets = PackFinal + "/widgets.png";
        public const string Particles = PackFinal + "/particles.png";
        public const string FontSheet = PackFinal + "/ascii.png";
        public const string LampOnTexture = PackFinal + "/redstone_lamp_on.png";
        public const string LampOffTexture = PackFinal + "/redstone_lamp_off.png";
        public const string SoundsFolder = "Assets/DepthLab/Audio/Sounds";
        public const string MinecraftSounds = "Assets/DepthLab/Audio/Minecraft";
        public const string BankPath = "Assets/DepthLab/Resources/" + AbsurdAudioBank.ResourcePath + ".asset";
        private const string SpriteFolder = Folder + "/Sprites";
        private const string FontPath = Folder + "/Retro Pixel Bitmap.asset";
        private const string CjkFontPath = "Assets/DepthLab/Generated/DepthLab CJK SDF.asset";

        /// <summary>The 90s RTS console style: one place for every colour and size the builders use.</summary>
        public static class Style
        {
            public static readonly Color Panel = new Color(.035f, .045f, .04f, .97f);
            public static readonly Color Phosphor = new Color(.49f, 1f, .42f);       // headers, codes
            public static readonly Color Body = new Color(.82f, .96f, .78f);         // readable body copy
            public static readonly Color Amber = new Color(1f, .69f, .1f);           // titles, warnings
            public static readonly Color Alert = new Color(.88f, .19f, .12f);
            public static readonly Color Disabled = new Color(.36f, .36f, .31f);
            public static readonly Color ButtonNormal = Color.white;
            public static readonly Color ButtonHover = new Color(1f, .93f, .7f);
            public static readonly Color ButtonPressed = new Color(.72f, 1f, .62f);
            public const float HeaderSize = 32f;   // canvas units; bitmap glyph height 8 px -> 4x
            public const float BodySize = 30f;
            public const float ButtonSize = 28f;
        }

        public sealed class Kit
        {
            public Sprite barDark, barNormal, barHover, frame, crt, lampRed, lampGreen, lampGray;
            public TMP_FontAsset pixelFont;
            public Material particles, lampOn, lampOff, vignette;
            public AbsurdAudioBank bank;
            public readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

            public AudioClip Clip(string name) => clips.TryGetValue(name, out AudioClip clip) ? clip : null;
            public AudioClip[] Clips(params string[] names) => names.Select(Clip).Where(c => c != null).ToArray();
        }

        public static Kit Ensure()
        {
            EnsureFolder(Folder);
            var kit = new Kit();
            ConfigureTexture(Widgets, false, false);
            ConfigureTexture(Particles, false, false);
            ConfigureTexture(FontSheet, false, false);
            ConfigureTexture(LampOnTexture, true, true);
            ConfigureTexture(LampOffTexture, true, true);
            BuildSprites(kit);
            kit.pixelFont = BuildPixelFont();
            kit.particles = ParticleMaterial();
            kit.vignette = VignetteMaterial();
            kit.lampOff = LampMaterial("Absurd Lamp Off NoPixel", LampOffTexture, false);
            kit.lampOn = LampMaterial("Absurd Lamp On NoPixel", LampOnTexture, true);
            ConfigureAudio(kit);
            kit.bank = BuildBank(kit);
            AssetDatabase.SaveAssets();
            return kit;
        }

        // ---------------------------------------------------------------- textures and sprites

        internal static void ConfigureTexture(string path, bool mipmaps, bool block)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing given texture: " + path);
            bool ok = importer.textureType == TextureImporterType.Default && importer.filterMode == FilterMode.Point &&
                importer.textureCompression == TextureImporterCompression.Uncompressed &&
                importer.mipmapEnabled == mipmaps && importer.alphaIsTransparency == !block &&
                importer.wrapMode == (block ? TextureWrapMode.Repeat : TextureWrapMode.Clamp);
            if (ok) return;
            importer.textureType = TextureImporterType.Default;
            // Pixel art stays point-sampled and uncompressed, so it never blurs or bands.
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = mipmaps;
            importer.alphaIsTransparency = !block;
            importer.wrapMode = block ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.anisoLevel = 1;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
        }

        private static void BuildSprites(Kit kit)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Widgets);
            // Rects measured in widgets.png (768 px, origin bottom-left): three bevelled bars, the framed square,
            // the green CRT strip and the three round lamps.
            var wanted = new (string name, Rect rect, Vector4 border)[]
            {
                ("Bar Dark", new Rect(0, 570, 600, 60), new Vector4(14, 14, 14, 14)),
                ("Bar Normal", new Rect(0, 510, 600, 60), new Vector4(14, 14, 14, 14)),
                ("Bar Hover", new Rect(0, 450, 600, 60), new Vector4(14, 14, 14, 14)),
                ("Frame", new Rect(0, 631, 73, 72), new Vector4(16, 16, 16, 16)),
                ("CRT Strip", new Rect(0, 705, 546, 60), new Vector4(18, 12, 18, 12)),
                ("Lamp Red", new Rect(576, 720, 45, 45), Vector4.zero),
                ("Lamp Green", new Rect(624, 723, 45, 45), Vector4.zero),
                ("Lamp Gray", new Rect(672, 723, 45, 45), Vector4.zero)
            };
            // One asset per sprite: a main asset is always renamed after its file, so a shared container
            // would lose the names.
            EnsureFolder(SpriteFolder);
            foreach ((string name, Rect rect, Vector4 border) in wanted)
            {
                string path = SpriteFolder + "/" + name + ".asset";
                Sprite ready = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (ready != null && ready.rect == rect && ready.border == border && ready.texture == texture) continue;
                if (ready != null) AssetDatabase.DeleteAsset(path);
                Sprite sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, border);
                sprite.name = name;
                AssetDatabase.CreateAsset(sprite, path);
            }
            Sprite Load(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/" + n + ".asset");
            kit.barDark = Load("Bar Dark");
            kit.barNormal = Load("Bar Normal");
            kit.barHover = Load("Bar Hover");
            kit.frame = Load("Frame");
            kit.crt = Load("CRT Strip");
            kit.lampRed = Load("Lamp Red");
            kit.lampGreen = Load("Lamp Green");
            kit.lampGray = Load("Lamp Gray");
        }

        // ---------------------------------------------------------------- bitmap font

        /// <summary>
        /// A static TextMeshPro bitmap font over font/ascii.png (16×16 cells of 8 px). Glyph widths come from each
        /// cell's last opaque column, like the pack's own renderer; advance = width + 1, space = 4. Characters it does
        /// not have fall back to the project's CJK atlas, and at runtime to Batang/Noto (LocalizedTextApplier).
        /// Returns null if TextMeshPro refuses the asset; builders then use the regular project font.
        /// </summary>
        private static TMP_FontAsset BuildPixelFont()
        {
            try
            {
                Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(FontSheet);
                var reader = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                Color32[] pixels;
                int size;
                try
                {
                    ImageConversion.LoadImage(reader, File.ReadAllBytes(FontSheet));
                    size = reader.width;
                    pixels = reader.GetPixels32();
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(reader);
                }
                int cell = size / 16;
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                if (font == null)
                {
                    font = ScriptableObject.CreateInstance<TMP_FontAsset>();
                    font.name = "Retro Pixel Bitmap";
                    AssetDatabase.CreateAsset(font, FontPath);
                }
                font.faceInfo = new FaceInfo
                {
                    familyName = "Retro Pixel",
                    styleName = "Regular",
                    pointSize = cell,
                    scale = 1f,
                    lineHeight = cell + 2,
                    ascentLine = cell - 1,
                    capLine = cell - 1,
                    meanLine = cell * .6f,
                    baseline = 0f,
                    descentLine = -1f,
                    underlineOffset = -1f,
                    underlineThickness = 1f,
                    strikethroughOffset = cell * .4f,
                    strikethroughThickness = 1f,
                    superscriptOffset = cell - 1,
                    superscriptSize = .5f,
                    subscriptOffset = -1f,
                    subscriptSize = .5f,
                    tabWidth = cell * 3
                };
                font.atlasTextures = new[] { atlas };
                var glyphs = new List<Glyph>();
                var characters = new List<TMP_Character>();
                for (uint code = 32; code < 127; code++)
                {
                    int column = (int)code % 16, row = (int)code / 16;
                    int x0 = column * cell, yTop = row * cell;
                    int width = 0;
                    for (int x = 0; x < cell; x++)
                        for (int y = 0; y < cell; y++)
                        {
                            // GetPixels32 rows run bottom-up.
                            Color32 p = pixels[(size - 1 - (yTop + y)) * size + x0 + x];
                            if (p.a > 16) width = Mathf.Max(width, x + 1);
                        }
                    if (code == 32) width = 0;
                    int advance = code == 32 ? cell / 2 : width + 1;
                    var metrics = new GlyphMetrics(Mathf.Max(width, 1), cell, 0f, cell - 1, advance);
                    var rect = new GlyphRect(x0, size - yTop - cell, Mathf.Max(width, 1), cell);
                    var glyph = new Glyph(code, metrics, rect, 1f, 0);
                    glyphs.Add(glyph);
                    characters.Add(new TMP_Character(code, font, glyph));
                }
                font.glyphTable.Clear();
                font.glyphTable.AddRange(glyphs);
                font.characterTable.Clear();
                font.characterTable.AddRange(characters);
                var serialized = new SerializedObject(font);
                SetInt(serialized, "m_AtlasWidth", size);
                SetInt(serialized, "m_AtlasHeight", size);
                SetInt(serialized, "m_AtlasPadding", 0);
                SetInt(serialized, "m_AtlasRenderMode", (int)GlyphRenderMode.RASTER);
                SetInt(serialized, "m_AtlasPopulationMode", (int)AtlasPopulationMode.Static);
                serialized.ApplyModifiedPropertiesWithoutUndo();

                Material material = AssetDatabase.LoadAllAssetsAtPath(FontPath).OfType<Material>().FirstOrDefault();
                Shader bitmap = Shader.Find("TextMeshPro/Bitmap");
                if (bitmap == null) throw new InvalidOperationException("TextMeshPro/Bitmap shader missing");
                if (material == null)
                {
                    material = new Material(bitmap) { name = "Retro Pixel Bitmap Material" };
                    AssetDatabase.AddObjectToAsset(material, font);
                }
                material.shader = bitmap;
                material.SetTexture("_MainTex", atlas);
                if (material.HasProperty("_TextureWidth")) material.SetFloat("_TextureWidth", size);
                if (material.HasProperty("_TextureHeight")) material.SetFloat("_TextureHeight", size);
                font.material = material;
                TMP_FontAsset cjk = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CjkFontPath);
                if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (cjk != null && !font.fallbackFontAssetTable.Contains(cjk)) font.fallbackFontAssetTable.Add(cjk);
                font.ReadFontAssetDefinition();
                EditorUtility.SetDirty(font);
                EditorUtility.SetDirty(material);
                return font;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Retro bitmap font not built (" + exception.Message + "); the project font is used instead.");
                return null;
            }
        }

        private static void SetInt(SerializedObject serialized, string property, int value)
        {
            SerializedProperty found = serialized.FindProperty(property);
            if (found != null) found.intValue = value;
        }

        // ---------------------------------------------------------------- materials

        /// <summary>Unlit, alpha-blended, vertex-coloured: works for smoke, fire puffs and muzzle flashes in URP.</summary>
        private static Material ParticleMaterial()
        {
            string path = Folder + "/Retro Particles.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Sprites/Default");
            if (material == null)
            {
                material = new Material(shader) { name = "Retro Particles" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Particles);
            EditorUtility.SetDirty(material);
            return material;
        }

        public const string VignetteTexture = PackFinal + "/vignette.png";

        /// <summary>
        /// The comfort vignette's mask from the pack's misc/vignette.png: black, with the pack image's brightness
        /// (x 2.4, clamped) as opacity, so the centre stays clear and the rim goes dark. On Sprites/Default, like the
        /// particles, so it renders in URP and in single-pass stereo without a custom shader.
        /// </summary>
        private static Material VignetteMaterial()
        {
            if (!File.Exists(VignetteTexture)) return null;
            string maskPath = Folder + "/Comfort Vignette Mask.png";
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            byte[] png;
            try
            {
                if (!ImageConversion.LoadImage(source, File.ReadAllBytes(VignetteTexture))) return null;
                Color32[] pixels = source.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    float grey = (.299f * pixels[i].r + .587f * pixels[i].g + .114f * pixels[i].b) / 255f;
                    pixels[i] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(Mathf.Clamp01(grey * 2.4f) * 255f));
                }
                var mask = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                mask.SetPixels32(pixels);
                png = ImageConversion.EncodeToPNG(mask);
                UnityEngine.Object.DestroyImmediate(mask);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
            if (!File.Exists(maskPath) || !File.ReadAllBytes(maskPath).SequenceEqual(png)) File.WriteAllBytes(maskPath, png);
            AssetDatabase.ImportAsset(maskPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(maskPath);
            if (importer.alphaIsTransparency != true || importer.wrapMode != TextureWrapMode.Clamp || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            string path = Folder + "/Comfort Vignette.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Sprites/Default");
            if (material == null)
            {
                material = new Material(shader) { name = "Comfort Vignette" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            material.color = new Color(0f, 0f, 0f, 1f);
            // Drawn after everything else, including world-space UI.
            material.renderQueue = 4000;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LampMaterial(string name, string texturePath, bool lit)
        {
            string path = Folder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", lit ? new Color(.75f, 1f, .7f) : Color.white);
            PixelTextureTools.SetReflectance(material, false, 0);
            if (lit)
            {
                material.EnableKeyword("_EMISSION");
                material.SetTexture("_EmissionMap", texture);
                material.SetColor("_EmissionColor", new Color(.55f, 1.2f, .45f));
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------------------------------------------------------------- audio

        // Round 3: nothing is a looped bed any more; every given clip is a short one-shot, decompressed on load.
        private static readonly string[] Beds = new string[0];

        private static void ConfigureAudio(Kit kit)
        {
            foreach (string folder in new[] { SoundsFolder, MinecraftSounds })
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string name = Path.GetFileNameWithoutExtension(path);
                    var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                    if (importer != null)
                    {
                        bool bed = Beds.Contains(name);
                        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                        AudioClipLoadType load = bed ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                        if (settings.loadType != load || settings.compressionFormat != AudioCompressionFormat.Vorbis)
                        {
                            settings.loadType = load;
                            settings.compressionFormat = AudioCompressionFormat.Vorbis;
                            settings.quality = .7f;
                            importer.defaultSampleSettings = settings;
                            importer.loadInBackground = bed;
                            importer.SaveAndReimport();
                        }
                    }
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip != null) kit.clips[name] = clip;
                }
        }

        private static AbsurdAudioBank BuildBank(Kit kit)
        {
            EnsureFolder(Path.GetDirectoryName(BankPath).Replace('\\', '/'));
            AbsurdAudioBank bank = AssetDatabase.LoadAssetAtPath<AbsurdAudioBank>(BankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<AbsurdAudioBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }
            AbsurdAudioBank.Entry E(SfxKind kind, float volume, params string[] names) =>
                new AbsurdAudioBank.Entry { kind = kind, volume = volume, clips = kit.Clips(names) };
            bank.entries = new[]
            {
                E(SfxKind.Thud, .8f, "damage_fallsmall"),
                E(SfxKind.Click, .8f, "clickbutton"),
                E(SfxKind.Whoosh, .7f, "random_bow"),
                E(SfxKind.Tick, .6f, "random_click"),
                E(SfxKind.Plop, .8f, "liquid_splash"),
                E(SfxKind.Chime, .7f, "random_orb"),
                E(SfxKind.Buzz, .7f, "failed"),
                E(SfxKind.Quack, .8f, "mob_villager_haggle1", "mob_villager_haggle2", "mob_villager_haggle3"),
                E(SfxKind.Explosion, .9f, "vgendiea", "random_explode1", "random_explode2", "random_explode3", "random_explode4"),
                E(SfxKind.Fuse, .8f, "random_fuse"),
                E(SfxKind.Gunshot, .7f, "machinegun", "Machinegun02"),
                E(SfxKind.Hit, .8f, "damage_hit1", "damage_hit2", "damage_hit3"),
                E(SfxKind.Grunt, .7f, "igimob", "igimof"),
                E(SfxKind.Clank, .7f, "random_lever", "damage_fallbig"),
                E(SfxKind.Servo, .5f, "tank_start"),
                E(SfxKind.UiClick, .7f, "clickbutton"),
                E(SfxKind.UiToggle, .7f, "checkbox"),
                E(SfxKind.UiAlert, .6f, "note_pling"),
                E(SfxKind.UiEnter, .8f, "gamecreated"),
                // Round 3 (user's mapping): pick-ups, the Gundam statues blowing apart, clearing, wrong answers,
                // water, the guard's last hit and his fall.
                E(SfxKind.Pickup, .9f, "utext"),
                E(SfxKind.StatueBlast, 1f, "explosion01", "explosion02", "explosion03"),
                E(SfxKind.Success, .9f, "Succession"),
                E(SfxKind.Fail, .8f, "failed"),
                E(SfxKind.Splash, .8f, "liquid_splash", "liquid_splash1", "liquid_splash2"),
                E(SfxKind.Hurt, .9f, "Hurt01"),
                E(SfxKind.Hitdown, .9f, "Hitdown")
            };
            bank.hubBed = kit.Clip("aurb01a");
            bank.labBed = kit.Clip("atra01d");
            bank.annexBed = kit.Clip("gbroamba");
            bank.hubOneShots = kit.Clips("ambient_cave_cave1", "ambient_cave_cave3", "ambient_cave_cave7", "ambient_cave_cave11");
            bank.annexOneShots = kit.Clips("abirj01a", "abirj01b", "abirj01c", "abirm01a");
            EditorUtility.SetDirty(bank);
            return bank;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
