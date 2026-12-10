using UnityEngine;

namespace DistortedSpace.Localization
{
    /// <summary>
    /// Project-wide localization data. The asset lives at Resources/DistortedSpaceLocalization.asset,
    /// so it loads in edit mode, in Play Mode and in player builds without any scene wiring.
    /// </summary>
    [CreateAssetMenu(menuName = "Distorted Space/Localization Settings", fileName = ResourcePath)]
    public sealed class LocalizationSettings : ScriptableObject
    {
        public const string ResourcePath = "DistortedSpaceLocalization";

        [Tooltip("CSV string table with the columns zh, en, ko, context. The Chinese column is the key used in code and scenes.")]
        public TextAsset table;

        [Tooltip("Font with Latin, Hangul and CJK glyphs. A dynamic TextMeshPro fallback is built from it at runtime, " +
                 "because the baked SDF atlases only contain the characters of the original Chinese UI.")]
        public Font fallbackFont;

        [Tooltip("Sampling point size of the runtime fallback atlas.")]
        [Range(32, 128)]
        public int fallbackSamplingPointSize = 72;

        [Tooltip("Installed system font for Korean text, found by family name at runtime, so the font file never " +
                 "ships with the project. While Korean is selected it comes before every other fallback. " +
                 "Leave empty, or run where it is not installed, and Korean uses the fallback font above.")]
        public string koreanFontFamily = "Batang";

        [Tooltip("Style of the Korean system font, for example Regular.")]
        public string koreanFontStyle = "Regular";

        [Tooltip("Font for Chinese text (GNU Unifont, a pixel font, kept in the project under its OFL / GPL licence). " +
                 "While Chinese is selected it comes before every other fallback, so Chinese characters render in it " +
                 "instead of the baked CJK atlas; Latin text keeps its own font. Leave empty to keep the baked atlas.")]
        public Font chineseFont;

        [Tooltip("Sampling point size of the runtime Chinese atlas. Unifont is drawn on a 16-pixel grid, so a multiple " +
                 "of 16 keeps its pixels square and sharp.")]
        [Range(16, 128)]
        public int chineseSamplingPointSize = 64;
    }
}
