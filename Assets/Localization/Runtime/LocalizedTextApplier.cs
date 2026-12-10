using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace DistortedSpace.Localization
{
    /// <summary>
    /// Created automatically when Play Mode or a player build starts. It
    /// <list type="bullet">
    /// <item>re-localizes labels baked into scenes and prefabs (stored as Chinese source text),</item>
    /// <item>adds a dynamic Noto Sans fallback so any glyph missing from the baked atlases renders,</item>
    /// <item>while Korean is selected, puts the installed Batang font first, so Korean renders in Batang,</item>
    /// <item>while Chinese is selected, puts GNU Unifont (in the project) first, so Chinese renders in Unifont,</item>
    /// <item>lets the player press L to cycle English → 한국어 → 中文.</item>
    /// </list>
    /// Gameplay code that writes text at runtime calls <see cref="Loc.T"/> / <see cref="Loc.F"/> itself.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class LocalizedTextApplier : MonoBehaviour
    {
        private const float ScanInterval = 0.5f;
        private const float ToastSeconds = 2.5f;
        private const int ToastFontSize = 22;

        private static LocalizedTextApplier instance;

        private readonly HashSet<TMP_FontAsset> patchedFonts = new HashSet<TMP_FontAsset>();
        private LocalizationSettings settings;
        private TMP_FontAsset dynamicFallback;
        private bool fallbackUnavailable;
        private TMP_FontAsset koreanFont;
        private bool koreanFontUnavailable;
        private Font koreanToastFont;
        private TMP_FontAsset chineseFont;
        private bool chineseFontUnavailable;
        private GameLanguage? fontsArrangedFor;
        private float nextScan;
        private float toastUntil;
        private GUIStyle toastStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null)
                return;
            var host = new GameObject("Localization (runtime)");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<LocalizedTextApplier>();
        }

        private void OnEnable()
        {
            Loc.LanguageChanged += ApplyNow;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyNow();
        }

        private void OnDisable()
        {
            Loc.LanguageChanged -= ApplyNow;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnDestroy()
        {
            RemoveFallbacks();
            if (instance == this)
                instance = null;
        }

        // Fallback lists belong to font assets on disk; never leave a runtime-only font in them.
        private void OnApplicationQuit() => RemoveFallbacks();

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyNow();

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.lKey.wasPressedThisFrame)
            {
                Loc.Cycle();
                toastUntil = Time.unscaledTime + ToastSeconds;
            }
            if (Time.unscaledTime >= nextScan)
                ApplyNow();
        }

        /// <summary>Re-localizes every scene label now. Runs on scene load, on language change and twice a second.</summary>
        public void ApplyNow()
        {
            nextScan = Time.unscaledTime + ScanInterval;
            if (fontsArrangedFor != Loc.Current)
                ArrangeLanguageFonts();

            TMP_Text[] texts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];
                PatchFont(text.font);
                string current = text.text;
                if (Loc.TryRelocalize(current, out string localized) && !string.Equals(localized, current))
                    text.text = localized;
            }

            UnityEngine.UI.Text[] legacyTexts = FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include);
            for (int i = 0; i < legacyTexts.Length; i++)
            {
                UnityEngine.UI.Text text = legacyTexts[i];
                string current = text.text;
                if (Loc.TryRelocalize(current, out string localized) && !string.Equals(localized, current))
                    text.text = localized;
            }
        }

        private void PatchFont(TMP_FontAsset font)
        {
            if (font == null || font == dynamicFallback || font == koreanFont || font == chineseFont ||
                patchedFonts.Contains(font))
                return;
            patchedFonts.Add(font);
            if (font.fallbackFontAssetTable == null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            TMP_FontAsset noto = NotoFallback();
            if (noto != null && !font.fallbackFontAssetTable.Contains(noto))
                font.fallbackFontAssetTable.Add(noto);
            PlaceLanguageFonts(font);
            TMPro_EventManager.ON_FONT_PROPERTY_CHANGED(true, font);
        }

        // Korean looks up Batang before the baked atlases' fallbacks (the CJK atlas holds a few Hangul
        // syllables in Noto Sans) and before the Noto fallback, so every syllable comes from one font.
        // Chinese does the same with Unifont: every scene text's own font (Latin SDF, the pixel bitmap) has no
        // Chinese glyphs, so with Unifont first the characters come from it instead of the baked CJK atlas.
        // When the language changes, the other language's font is taken out again.
        private void ArrangeLanguageFonts()
        {
            fontsArrangedFor = Loc.Current;
            foreach (TMP_FontAsset font in patchedFonts)
            {
                if (font == null)
                    continue;
                PlaceLanguageFonts(font);
                TMPro_EventManager.ON_FONT_PROPERTY_CHANGED(true, font);
            }
        }

        private void PlaceLanguageFonts(TMP_FontAsset font)
        {
            if (koreanFont != null)
                font.fallbackFontAssetTable.Remove(koreanFont);
            if (chineseFont != null)
                font.fallbackFontAssetTable.Remove(chineseFont);
            if (Loc.Current == GameLanguage.Korean && KoreanFont() != null)
                font.fallbackFontAssetTable.Insert(0, koreanFont);
            else if (Loc.Current == GameLanguage.Chinese && ChineseFont() != null)
                font.fallbackFontAssetTable.Insert(0, chineseFont);
        }

        private LocalizationSettings Settings()
        {
            if (settings == null)
                settings = Resources.Load<LocalizationSettings>(LocalizationSettings.ResourcePath);
            return settings;
        }

        private TMP_FontAsset NotoFallback()
        {
            if (dynamicFallback != null || fallbackUnavailable)
                return dynamicFallback;
            LocalizationSettings localization = Settings();
            if (localization == null || localization.fallbackFont == null)
            {
                fallbackUnavailable = true;
                Debug.LogWarning("[Localization] No fallback font is assigned; Korean text may render as boxes.");
                return null;
            }
            dynamicFallback = TMP_FontAsset.CreateFontAsset(localization.fallbackFont, localization.fallbackSamplingPointSize, 6,
                GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (dynamicFallback == null)
            {
                fallbackUnavailable = true;
                Debug.LogWarning("[Localization] Could not build the runtime fallback font; Korean text may render as boxes.");
                return null;
            }
            dynamicFallback.name = "Runtime Noto Sans Fallback";
            return dynamicFallback;
        }

        // Batang is read from the installed system fonts, not from the project: Windows fonts may not be redistributed.
        private TMP_FontAsset KoreanFont()
        {
            if (koreanFont != null || koreanFontUnavailable)
                return koreanFont;
            LocalizationSettings localization = Settings();
            string family = localization != null ? localization.koreanFontFamily : null;
            if (!string.IsNullOrEmpty(family))
                koreanFont = TMP_FontAsset.CreateFontAsset(family, localization.koreanFontStyle,
                    localization.fallbackSamplingPointSize);
            if (koreanFont == null)
            {
                koreanFontUnavailable = true;
                if (!string.IsNullOrEmpty(family))
                    Debug.LogWarning($"[Localization] Korean font \"{family}\" is not installed; Korean text uses the fallback font.");
                return null;
            }
            koreanFont.name = $"Runtime {family} (Korean)";
            return koreanFont;
        }

        // GNU Unifont ships with the project (OFL 1.1 / GPL 2+ with the font embedding exception).
        private TMP_FontAsset ChineseFont()
        {
            if (chineseFont != null || chineseFontUnavailable)
                return chineseFont;
            LocalizationSettings localization = Settings();
            if (localization != null && localization.chineseFont != null)
                chineseFont = TMP_FontAsset.CreateFontAsset(localization.chineseFont, localization.chineseSamplingPointSize,
                    6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            if (chineseFont == null)
            {
                chineseFontUnavailable = true;
                if (localization != null && localization.chineseFont != null)
                    Debug.LogWarning("[Localization] Could not build the Chinese font; Chinese text uses the baked CJK atlas.");
                return null;
            }
            chineseFont.name = $"Runtime {localization.chineseFont.name} (Chinese)";
            return chineseFont;
        }

        private Font KoreanToastFont()
        {
            if (koreanToastFont == null && KoreanFont() != null)
                koreanToastFont = Font.CreateDynamicFontFromOSFont(Settings().koreanFontFamily, ToastFontSize);
            return koreanToastFont;
        }

        private void RemoveFallbacks()
        {
            foreach (TMP_FontAsset font in patchedFonts)
            {
                if (font == null || font.fallbackFontAssetTable == null)
                    continue;
                if (dynamicFallback != null)
                    font.fallbackFontAssetTable.Remove(dynamicFallback);
                if (koreanFont != null)
                    font.fallbackFontAssetTable.Remove(koreanFont);
                if (chineseFont != null)
                    font.fallbackFontAssetTable.Remove(chineseFont);
            }
            patchedFonts.Clear();
            fontsArrangedFor = null;
        }

        private void OnGUI()
        {
            if (Time.unscaledTime > toastUntil)
                return;
            if (toastStyle == null)
            {
                toastStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = ToastFontSize,
                    alignment = TextAnchor.MiddleCenter,
                    padding = new RectOffset(18, 18, 10, 10)
                };
                toastStyle.normal.textColor = Color.white;
            }
            string label;
            switch (Loc.Current)
            {
                case GameLanguage.Korean: label = "언어: 한국어   [L]"; break;
                case GameLanguage.Chinese: label = "语言：中文   [L]"; break;
                default: label = "Language: English   [L]"; break;
            }
            toastStyle.font = Loc.Current == GameLanguage.Korean ? KoreanToastFont()
                : Loc.Current == GameLanguage.Chinese && Settings() != null ? Settings().chineseFont : null;
            Vector2 size = toastStyle.CalcSize(new GUIContent(label));
            GUI.Box(new Rect((Screen.width - size.x) * 0.5f, 24f, size.x, size.y), label, toastStyle);
        }
    }
}
